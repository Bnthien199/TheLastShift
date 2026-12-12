"""Build a labeled Scanner dataset with splits fixed before image augmentation."""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np
from PIL import Image, ImageOps

CLASSES = ("battery_aa", "battery_aaa", "cable", "key", "plastic_card", "flashlight", "other")
SPLITS = ("train", "val", "test")
SEED = 204
FIELDS = ("id", "label", "split", "sourceGroup", "sha256", "path", "source", "title",
          "url", "author", "license", "licenseUrl", "kind", "clipId", "timestampSeconds")
RENAME = {"usb_cable": "cable", "unknown": "other"}


def read_rows(path):
    with Path(path).open(encoding="utf-8-sig", newline="") as file:
        return list(csv.DictReader(file))


def write_rows(path, rows):
    with Path(path).open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, FIELDS, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)


def sha256(path):
    with Path(path).open("rb") as file:
        return hashlib.file_digest(file, "sha256").hexdigest()


def canonical_image(path):
    with Image.open(path) as photo:
        return ImageOps.fit(ImageOps.exif_transpose(photo).convert("RGB"), (224, 224),
                            Image.Resampling.BILINEAR)


def fingerprint(path):
    image = canonical_image(path)
    plane = np.asarray(image.convert("L").resize((9, 8), Image.Resampling.BILINEAR))
    bits = (plane[:, 1:] >= plane[:, :-1]).astype(np.uint8)
    dhash = int.from_bytes(np.packbits(bits).tobytes(), "big")
    thumbnail = np.asarray(image.resize((12, 12), Image.Resampling.BILINEAR), dtype=np.int16)
    return dhash, thumbnail


def dataset_rows(args):
    rows = []
    for origin in (args.base, *args.supplement, *args.videos):
        for sample in read_rows(origin):
            sample = dict(sample)
            sample["label"] = sample.get("label") or sample.get("candidateLabel")
            sample["label"] = RENAME.get(sample["label"], sample["label"])
            if sample.get("kind") == "aaa":
                sample["label"] = "battery_aaa"
            if sample["label"] not in CLASSES:
                raise ValueError(f'Unknown label {sample["label"]} in {origin}.')

            source = sample.get("source", "")
            if sample.get("clipId"):
                sample["sourceGroup"] = f'clip:{sample["clipId"]}'
            elif source == "Camo (local)":
                # The local Camo frames all came from one capture session.
                sample["sourceGroup"] = "camo:2026-12-08"
                sample["split"] = "train"
            elif sample["label"] == "battery_aaa" or not sample.get("sourceGroup"):
                author = sample.get("author", "").casefold().strip()
                key = author or sample["id"]
                sample["sourceGroup"] = f'{sample["label"]}:source:{key}'
                sample["split"] = ""
            sample["path"] = str(Path(sample["path"]).expanduser().resolve(strict=True))
            sample["sha256"] = sha256(sample["path"])
            rows.append(sample)
    return rows


def unique_rows(rows):
    output = []
    fingerprints = defaultdict(list)
    exact = {}
    skipped = []
    for row in rows:
        same = exact.get(row["sha256"])
        if same is not None:
            if same != row["label"]:
                raise ValueError(f'Conflicting labels for {row["path"]}.')
            skipped.append(row["id"])
            continue
        signature, thumb = fingerprint(row["path"])
        label = row["label"]
        # Frames from one video are intentional views and stay together in its split.
        peers = fingerprints[label]
        if not row.get("clipId") and any((signature ^ old).bit_count() <= 4 and
                np.abs(thumb - other).mean() <= 11 for old,other in peers):
            skipped.append(row["id"])
            continue
        exact[row["sha256"]] = label
        peers.append((signature, thumb))
        output.append(row)
    return output, skipped


def assign_splits(rows):
    groups = defaultdict(list)
    for row in rows:
        groups[row["sourceGroup"]].append(row)
    unassigned = defaultdict(list)
    group_splits = {}
    for name, members in groups.items():
        existing = {r.get("split") for r in members}.intersection(SPLITS)
        if len(existing) > 1 and name.startswith("clip:"):
            raise ValueError(f"{name} was assigned to multiple partitions.")
        if existing:
            # If legacy metadata disagrees, keep the entire source out of fitting.
            group_splits[name] = max(existing, key=SPLITS.index)
        else:
            label = members[0]["label"]
            unassigned[label].append(name)

    for label,names in unassigned.items():
        names.sort(key=lambda n: hashlib.sha256(f"{SEED}/{n}".encode("utf-8")).digest())
        already = Counter(group_splits[name] for name,members in groups.items() if name in group_splits and
                          any(r["label"] == label for r in members))
        targets = {"test": max(1, round(len(names)*.22)), "val": max(1, round(len(names)*.20))}
        for split in ("test","val"):
            capacity = min(len(names), max(0, targets[split] if len(names)>3 else 1-already[split]))
            # An existing class may use a single new source for training.
            if len(names) == 1 and already["train"] and already[split]:
                capacity = 0
            for _ in range(capacity):
                group_splits[names.pop(0)] = split
        for name in names:
            group_splits[name] = "train"

    for row in rows:
        row["split"] = group_splits[row["sourceGroup"]]
    counts = {s:dict(Counter(r["label"] for r in rows if r["split"] == s)) for s in SPLITS}
    for s in SPLITS:
        missing = set(CLASSES)-counts[s].keys()
        if missing:
            raise RuntimeError(f"{s} lacks an independent source for {sorted(missing)}.")
    return counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", type=Path, required=True)
    parser.add_argument("--supplement", type=Path, action="append", default=[])
    parser.add_argument("--videos", type=Path, action="append", default=[])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    rows, skipped = unique_rows(dataset_rows(args))
    counts = assign_splits(rows)
    write_rows(args.output, rows)
    status = {
        "counts": counts,
        "groups": {s: len({r["sourceGroup"] for r in rows if r["split"] == s}) for s in SPLITS},
        "videoGroups": {s: len({r["clipId"] for r in rows if r["split"] == s and r.get("clipId")}) for s in SPLITS},
        "camoGroups": {s: len({r["sourceGroup"] for r in rows if r["split"] == s and r["source"]=="Camo (local)"}) for s in SPLITS},
        "duplicatesExcluded": len(skipped),
        "seed": SEED
    }
    args.output.with_suffix(".json").write_text(json.dumps(status, indent=2)+"\n", encoding="utf-8")
    print(json.dumps(status), flush=True)


if __name__ == "__main__":
    main()
