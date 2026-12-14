"""Lock the battery update on validation and compare both releases on the same test photos."""
import argparse
import csv
import itertools
import json
import math
import shutil
from pathlib import Path

import numpy as np

import train_export as t
from prepare_battery_refresh import author_group, filter_photos
from select_release import centered, score_views


def count(mask):
    return int(np.count_nonzero(mask))


def load_manifest(folder, name):
    return json.loads((folder / name).read_text(encoding="utf-8"))


def view_scores(folder, items):
    session = t.ort_session(folder / "room204_scanner.onnx")
    return {side: t.run_scores(session, centered(items, side) if side else items) for side in (0, 152, 176, 192)}


def export_shared_model(baseline, chosen, target, weight, parity_items):
    keras = t.keras
    old, new = (keras.saving.load_model(folder / "room204_scanner.keras", compile=False)
                for folder in (baseline, chosen))
    backbone_layer = "mobilenetv2_first_blocks"
    for before, after in zip(old.get_layer(backbone_layer).get_weights(), new.get_layer(backbone_layer).get_weights(), strict=True):
        np.testing.assert_array_equal(before, after)
    old_classifier = old.get_layer("scanner_retrained")
    old_head = keras.Model(old_classifier.input, old_classifier.output, name="scanner_previous_classifier")
    new_head = new.get_layer("scanner_retrained")
    rgb = keras.Input((t.SIDE, t.SIDE, 3), dtype="float32", name="rgb")
    shared = new.get_layer(backbone_layer)(new.get_layer("mobilenet_rgb")(rgb), training=False)
    previous_scores = keras.layers.Rescaling(weight)(old_head(shared, training=False))
    current_scores = keras.layers.Rescaling(1 - weight)(new_head(shared, training=False))
    scores = keras.layers.Add(name="classifier_scores")([previous_scores, current_scores])
    combined = keras.Model(rgb, scores, name="echo_room204_mobilenetv2")
    path = target / "room204_scanner.onnx"
    t.export_onnx(combined, path, 1)
    combined.save(target / "room204_scanner.keras")
    session = t.ort_session(path)
    onnx = t.run_scores(session, parity_items)
    keras_scores = combined(t.to_batch(parity_items), training=False).numpy()
    np.testing.assert_allclose(onnx, keras_scores, atol=.0003)
    return dict(partition="val", samples=len(parity_items), maxAbsoluteScoreDifference=float(np.max(np.abs(onnx - keras_scores))),
                input=session.get_inputs()[0].name, output=session.get_outputs()[0].name)


def select_policy(items, predictions, y, light, false_accept_rate):
    view = np.asarray([mode for _, mode, _ in items])
    tp_aa = y == 0
    tp_aaa = y == 1
    wrong_photos = (y >= 2) & (view == 0)
    wrong_simulated = (y >= 2) & (view > 0)
    budgets = (math.floor(false_accept_rate * count(wrong_photos)),
               math.floor(false_accept_rate * count(wrong_simulated)))
    top = predictions.argmax(axis=1)
    score = predictions[np.arange(len(top)), top]
    battery = predictions[:, :2].sum(axis=1)
    margin = battery - predictions[:, 2:].max(axis=1)
    valid = light & (top < 2)
    options = []
    for score_pct, mass_pct, gap_pct in itertools.product(
            range(32, 81, 3), range(50, 96, 5), (4, 8, 14, 20, 27, 34, 42, 50)):
        rule = (score_pct / 100, gap_pct / 100, mass_pct / 100)
        accepted = valid & (score >= rule[0]) & (battery >= rule[2]) & (margin >= rule[1])
        aa = count(accepted & tp_aa)
        aaa = count(accepted & tp_aaa)
        if not aa or not aaa:
            continue
        fakes = (count(accepted & wrong_photos), count(accepted & wrong_simulated))
        overage = sum(max(0, actual - target) for actual, target in zip(fakes, budgets, strict=True))
        static_recall = (count(accepted & tp_aa & (view == 0)) / count(tp_aa & (view == 0))
                         + count(accepted & tp_aaa & (view == 0)) / count(tp_aaa & (view == 0))) / 2
        mean_recall = (aa / count(tp_aa) + aaa / count(tp_aaa)) / 2
        correct_type = count(accepted & (y == top))
        rank = (-overage, (static_recall + mean_recall) / 2, -sum(fakes), correct_type)
        options.append((rank, rule, fakes, budgets))
    return max(options, key=lambda option: (option[0], sum(option[1]))) if options else None


def validation_candidates(folder, items, y, light, false_accept_rate, baseline_scores):
    current = view_scores(folder, items)
    for weight in (0., .25, .45, .65) if baseline_scores else (0.,):
        for row in score_variant(folder, items, y, light, false_accept_rate, baseline_scores, current, weight):
            yield row


def score_variant(folder, items, y, light, false_accept_rate, baseline_scores, current, weight):
    possible = current
    if weight:
        possible = {side: np.float32(1 - weight) * scores + np.float32(weight) * baseline_scores[side]
                    for side, scores in current.items()}
    full = possible[0]
    views = [(0, 0., full)]
    for side, zoom in possible.items():
        if side:
            for blend in (.25, .5):
                views.append((side, blend, (1 - np.float32(blend)) * full + np.float32(blend) * zoom))
    for crop, blend, scores in views:
        policy = select_policy(items, scores, y, light, false_accept_rate)
        if policy is None:
            continue
        rank, rule, mistakes, budgets = policy
        summary = dict(candidate=folder.name, crop=crop, blend=blend, rule=rule, baselineWeight=weight,
                       falseAccepts=mistakes, falseAcceptBudgets=budgets,
                       meanBatteryRecall=rank[1], metFalseAcceptBudgets=rank[0] == 0)
        yield rank + (crop == 0,), folder, crop, blend, rule, scores, summary


def compare(items, scores, rule):
    result = {}
    groups = dict.fromkeys(row["cohort"] for row, _, _ in items)
    for group in (*groups, "combined"):
        result[group] = {}
        for name, static in (("photos", True), ("simulatedCamera", False)):
            indices = [i for i, (r, view, _) in enumerate(items)
                       if (group == "combined" or r["cohort"] == group) and (view == 0) == static]
            result[group][name] = t.evaluate([items[i] for i in indices], scores[indices], rule)
    return result


def record_predictions(path, items, baseline, updated, old_rule, rule):
    light = t.quality(items)
    old = t.judgement(baseline, light, *old_rule)
    new = t.judgement(updated, light, *rule)
    fields = ("cohort", "id", "view", "label", "kind", "oldLabel", "oldScore", "oldAccepted",
              "newLabel", "newScore", "newAccepted")
    with path.open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(fields)
        for i, (row, view, _) in enumerate(items):
            decisions = [value for pred, scores, passed in (old, new)
                         for value in (t.CLASSES[pred[i]], f"{scores[i]:.7f}", int(passed[i]))]
            writer.writerow((row["cohort"], row["id"], view, row["label"], row["kind"], *decisions))


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--candidate", type=Path, action="append", required=True)
    p.add_argument("--baseline", type=Path, required=True)
    p.add_argument("--baseline-manifest", type=Path, required=True)
    p.add_argument("--manifest", type=Path, required=True)
    p.add_argument("--reserve-manifest", type=Path)
    p.add_argument("--false-accept-rate", type=float, default=.035)
    p.add_argument("--ensemble-baseline", action="store_true")
    p.add_argument("--output", type=Path, required=True)
    args = p.parse_args()
    rows = t.read_rows(args.manifest)
    old_rows = t.read_rows(args.baseline_manifest)
    if [{field: row[field] for field in old_rows[0]} for row in rows if row["cohort"] == "legacy"] != old_rows:
        raise ValueError("The refreshed manifest must preserve the original split and every original row.")
    val = t.samples(rows, "val")
    y, light = t.labels(val), t.quality(val)
    baseline = load_manifest(args.baseline, "room204_model_manifest.json")
    old_file = args.baseline / "room204_scanner.onnx"
    if t.sha256(old_file) != baseline["sha256"] or t.sha256(args.baseline_manifest) != baseline["datasetManifestSha256"]:
        raise ValueError("The original release model or dataset manifest hash differs.")
    legacy_val = view_scores(args.baseline, val) if args.ensemble_baseline else None
    options = [v for candidate in args.candidate for v in validation_candidates(candidate, val, y, light,
                                                                               args.false_accept_rate, legacy_val)]
    if not options:
        raise RuntimeError("No validation option accepted samples from both battery types.")
    _, chosen, crop, blend, rule, val_scores, chosen_summary = max(options, key=lambda v: v[0])

    # No scoring on either holdout before locking the checkpoint, crop, and all gates.
    target = args.output
    target.mkdir(parents=True, exist_ok=True)
    manifest = load_manifest(chosen, "model_manifest.source.json")
    if manifest["datasetManifestSha256"] != t.sha256(args.manifest):
        raise ValueError("The candidate must match the current training dataset manifest.")
    manifest.update(batteryAaMinConfidence=rule[0], minPowerMargin=rule[1], minPowerMass=rule[2],
                    centerCropSize=crop, centerCropBlend=blend,
                    confidenceMeaning="Top-label softmax score, blended with the centered crop when enabled. "
                    "Acceptance checks the top label plus the combined AA and AAA score. Quality rejection emits other with score 0.")
    if crop:
        manifest["centerCropSampling"] = "Nearest, integer pixel centers"
    print("Locked validation choice", chosen_summary, flush=True)
    ensemble_weight = chosen_summary["baselineWeight"]
    parity = None
    if ensemble_weight:
        parity_items = val[::max(1, len(val) // 24)]
        parity = export_shared_model(args.baseline, chosen, target, ensemble_weight, parity_items)
        manifest["sharedBackboneBaselineWeight"] = ensemble_weight
        manifest["input"]["name"] = parity.pop("input")
        manifest["output"]["name"] = parity.pop("output")
        manifest["sha256"] = t.sha256(target / "room204_scanner.onnx")
        actual = score_views(t.ort_session(target / "room204_scanner.onnx"), val, crop, blend)
        np.testing.assert_allclose(actual, val_scores, atol=.0003)
        val_scores = actual
    else:
        for name in ("room204_scanner.onnx", "room204_scanner.keras"):
            shutil.copyfile(chosen / name, target / name)
    assert t.sha256(target / "room204_scanner.onnx") == manifest["sha256"]
    t.write_json(target / "model_manifest.source.json", manifest)
    t.write_json(target / "models.review.json", dict(models=[{k: manifest[k] for k in
                 ("modelVersion", "sha256", "batteryAaMinConfidence")}]))
    old_rule = (baseline["batteryAaMinConfidence"], baseline["minPowerMargin"], baseline.get("minPowerMass", 0.0))
    reserve = []
    if args.reserve_manifest:
        existing_authors = {author_group(row["author"]) for row in rows if row.get("author")}
        reserve = t.read_rows(args.reserve_manifest)
        for row in reserve:
            if (row["split"] != "test" or row["cohort"] != "independent_audit" or
                    not row.get("author") or author_group(row["author"]) in existing_authors):
                raise ValueError(f"Reserve row is not source-independent: {row['id']}")
        reserve, rejected = filter_photos(rows, reserve)
        if rejected:
            raise ValueError(f"Reserve rows duplicate existing samples: {rejected}")
        rows.extend(reserve)
    test = t.samples(rows, "test")
    old_scores = score_views(t.ort_session(old_file), test, baseline.get("centerCropSize", 0), baseline.get("centerCropBlend", 0))
    new_scores = score_views(t.ort_session(target / "room204_scanner.onnx"), test, crop, blend)
    paired = dict(baseline=compare(test, old_scores, old_rule), refreshed=compare(test, new_scores, rule))
    result = load_manifest(chosen, "evaluation.json")
    if parity:
        result["kerasOnnxParity"] = parity
    result.update(baselineModelVersion=baseline["modelVersion"], baselineModelSha256=baseline["sha256"],
                  scoreThreshold=rule[0], powerMargin=rule[1], minimumPowerMass=rule[2], runtimeCrop=crop,
                  runtimeCropBlend=blend, releaseTrainingCandidate=chosen.name,
                  runtimeValidation=t.evaluate(val, val_scores, rule), validationSelection=chosen_summary,
                  validationRuntimeCandidates=[v[-1] for v in options], pairedHoldout=paired,
                  heldOutPhotos=paired["refreshed"]["combined"]["photos"],
                  simulatedCamera=paired["refreshed"]["combined"]["simulatedCamera"],
                  reserveManifestSha256=t.sha256(args.reserve_manifest) if args.reserve_manifest else None,
                  evaluationScope="The original 71 test photos and curated test photos are used for repeat checks. "
                  "The independent audit contains new photos by separate authors when included. Simulated camera views "
                  "are synthetic transforms of test photos. Camo captures from the prior collection remain in train.")
    t.write_json(target / "evaluation.json", result)
    t.golden(target, {"val": val, "test": test}, {"val": val_scores, "test": new_scores}, rule)
    record_predictions(target / "test_predictions.csv", test, old_scores, new_scores, old_rule, rule)
    for version, sets in paired.items():
        for name, views in sets.items():
            for view, metrics in views.items():
                print(version, name, view, *(metrics[k] for k in (
                    "batteriesAccepted", "batteries", "nonBatteriesAccepted", "nonBatteries", "accuracy")), flush=True)


if __name__ == "__main__":
    main()
