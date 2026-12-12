"""Append reviewed photos while preserving the first release's test and validation rows."""
import argparse
import csv
import hashlib
import json
import re
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np
from PIL import Image

from prepare_dataset import CLASSES, FIELDS, SPLITS, fingerprint, read_rows, sha256

COHORT = "battery_refresh"
KEY_LABELS = ("battery_aa", "battery_aaa", "other", "flashlight")
HARD_TYPES = {"9v", "c", "d", "coin", "aaaa", "18650", "a23", "marker", "lighter", "4fm", "cr123a", "fuse", "lipbalm", "battery_pack"}


def author_group(author):
    # Commons can add uploader formatting after a person's name.
    name = re.split(r"\s+[-(]\s*Wikimedia Commons", author or "", maxsplit=1, flags=re.I)[0]
    return re.sub(r"\W+", " ", name.casefold(), flags=re.UNICODE).strip()


def review_photos(candidates, review, output):
    lookup = {int(row["reviewIndex"]): row for row in candidates}
    for number in review["whole"]:
        row = lookup[number]
        label = row["candidateLabel"]
        if label not in CLASSES:
            raise ValueError(f"{row['title']} needs a reviewed crop.")
        yield dict(row, label=label, cohort=COHORT)
    for item in review.get("regions", []):
        row = lookup[item["reviewIndex"]]
        for index, region in enumerate(item["objects"]):
            label, kind, coordinates = region
            if label not in CLASSES or not len(coordinates) == 4 or not all(0 <= c <= 1 for c in coordinates):
                raise ValueError(f"Invalid crop for {row['title']}.")
            name = f"{row['id']}_crop{index+1}"
            with Image.open(row["path"]) as raw:
                width, height = raw.size
                left, top, right, bottom = coordinates
                box = (round(left*width), round(top*height), round(right*width), round(bottom*height))
                if box[2]-box[0] < 26 or box[3]-box[1] < 26:
                    raise ValueError(f"Crop {name} is too small.")
                destination = output / f"{name}.jpg"
                raw.crop(box).save(destination, quality=94)
            yield dict(row, id=name, path=str(destination), label=label, kind=kind, cohort=COHORT, annotation="cropped object", split="train")


def make_group(row):
    if row.get("sourceGroup", "").startswith("roboflow:"):
        return row["sourceGroup"]
    author = author_group(row.get("author"))
    return f"commons:author:{author}" if author else f"commons:photo:{row['id'].split('_crop')[0]}"


def filter_photos(existing, extras):
    names = {r["id"] for r in existing}
    exact = {r["sha256"] for r in existing}
    fingerprints = []
    for row in existing:
        signature, tile = fingerprint(row["path"])
        fingerprints.append((signature, tile))
    rejected = []
    kept = []
    for row in extras:
        path = row["path"]
        digest = sha256(path)
        signature, tile = fingerprint(path)
        duplicate = row["id"] in names or digest in exact or any(
            (signature ^ h).bit_count() <= 4 and np.abs(tile-other).mean() <= 9.5 for h, other in fingerprints)
        if duplicate:
            rejected.append(row["id"])
            continue
        names.add(row["id"])
        exact.add(digest)
        fingerprints.append((signature, tile))
        kept.append(dict(row, sha256=digest, sourceGroup=make_group(row)))
    return kept, rejected


def assign(extra, existing):
    groups = defaultdict(list)
    for row in extra:
        groups[row["sourceGroup"]].append(row)
    known = source_splits(existing)
    fixed = {}
    for group, members in groups.items():
        forced = {r["split"] for r in members if r.get("split") in SPLITS}
        author = author_group(members[0].get("author"))
        if len(forced) > 1:
            raise ValueError(f"Conflicting splits for {group}.")
        if forced:
            fixed[group] = forced.pop()
        elif known[author]:
            fixed[group] = min(known[author], key=SPLITS.index)

    names = list(groups)
    counts = np.array([[sum(r["label"] == label for r in groups[g]) for label in KEY_LABELS] for g in names])
    required = counts.sum(axis=0)
    target = np.outer([.62, .18, .20], required)
    rng = np.random.default_rng(2042026)
    best = None
    for _ in range(4800):
        proposal = rng.choice(3, size=len(names), p=[.62, .18, .20])
        for i, group in enumerate(names):
            if group in fixed:
                proposal[i] = SPLITS.index(fixed[group])
        tallies = np.zeros_like(target)
        np.add.at(tallies, proposal, counts)
        imbalance = float(np.sum(((tallies-target)/np.sqrt(np.maximum(1,target)))**2))
        mins = np.minimum(4, np.maximum(1, np.round(required[:2]*.14)))
        empty_penalty = float(20*np.sum(np.maximum(0, mins-tallies[1:, :2])))
        score = imbalance+empty_penalty
        if best is None or score<best[0]:
            best=(score, proposal.copy())
    if best is None:
        raise ValueError("No usable reviewed battery photos.")
    split_by_group = {name:SPLITS[i] for name,i in zip(names,best[1],strict=True)}
    for row in extra:
        row["split"] = split_by_group[row["sourceGroup"]]


def source_splits(rows):
    seen = defaultdict(set)
    for row in rows:
        if row["source"].startswith("Wikimedia Commons") and row.get("author"):
            seen[author_group(row["author"])].add(row["split"])
    return seen


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--baseline", type=Path, required=True)
    p.add_argument("--candidates", type=Path, required=True)
    p.add_argument("--review", type=Path, required=True)
    p.add_argument("--extra", type=Path, action="append", default=[])
    p.add_argument("--output", type=Path, required=True)
    args = p.parse_args()
    args.output.parent.mkdir(parents=True,exist_ok=True)
    crops = args.output.parent/"reviewed_crops"
    crops.mkdir(exist_ok=True)
    old = [dict(row,cohort="legacy") for row in read_rows(args.baseline)]
    plan = json.loads(args.review.read_text(encoding="utf-8-sig"))
    new = list(review_photos(read_rows(args.candidates),plan,crops))
    for extra in args.extra:
        new.extend(dict(row,cohort=COHORT) for row in read_rows(extra))
    known = source_splits(old)
    overlap_count = 0
    compatible = []
    for row in new:
        old_partitions = known[author_group(row.get("author"))]
        if ("test" in old_partitions and len(old_partitions) > 1) or (
                row.get("annotation") == "cropped object" and old_partitions and "train" not in old_partitions):
            overlap_count += 1
            continue
        compatible.append(row)
    new = compatible
    fresh, rejected = filter_photos(old, new)
    assign(fresh, old)
    rows = old+fresh
    contributor_splits = source_splits(rows)
    for row in rows:
        if row["split"] == "val" and len(contributor_splits[author_group(row.get("author"))]) > 1:
            row["validationEligible"] = "no"
    with args.output.open("w",encoding="utf-8",newline="") as f:
        out=csv.DictWriter(f,(*FIELDS,"cohort","annotation","validationEligible"),extrasaction="ignore")
        out.writeheader()
        out.writerows(rows)
    summary = dict(
        counts={s:dict(Counter(r["label"] for r in rows if r["split"]==s)) for s in SPLITS},
        new={s:dict(Counter(r["label"] for r in fresh if r["split"]==s)) for s in SPLITS},
        newGroups={s:len({r["sourceGroup"] for r in fresh if r["split"]==s}) for s in SPLITS},
        hardNegativeKinds={s:dict(Counter(r["kind"] for r in fresh if r["split"]==s and r["kind"] in HARD_TYPES)) for s in SPLITS},
        duplicateRowsExcluded=len(rejected),
        photosExcludedForContributorOverlap=overlap_count,
        validationPhotosExcludedForContributorOverlap=sum(r.get("validationEligible") == "no" for r in rows),
        legacyManifestSha256=sha256(args.baseline), currentManifestSha256=sha256(args.output),
    )
    args.output.with_suffix(".json").write_text(json.dumps(summary,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(summary),flush=True)


if __name__=="__main__":
    main()
