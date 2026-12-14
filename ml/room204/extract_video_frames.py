"""Export one frame per second from labeled clips, with the split tied to each clip."""
import argparse
import csv
import math
import re
import subprocess
from pathlib import Path

from prepare_dataset import CLASSES, SPLITS, sha256, write_rows


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--clips",type=Path,required=True,help="CSV: clipId,label,split,path")
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--ffmpeg",default="ffmpeg")
    parser.add_argument("--seconds",type=float,default=1.0,help="Seconds between saved frames")
    args=parser.parse_args()
    if not math.isfinite(args.seconds) or args.seconds<=0:
        parser.error("--seconds must be positive")
    with args.clips.open(encoding="utf-8-sig",newline="") as file:
        clips=list(csv.DictReader(file))
    ids, checksums = set(), set()
    jobs = []
    for clip in clips:
        name,label,split=clip["clipId"],clip["label"],clip["split"]
        if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_-]{0,63}",name) or name in ids:
            parser.error(f"Invalid or repeated clipId {name!r}")
        if label not in CLASSES or split not in SPLITS:
            parser.error(f"Invalid label or split for {name}")
        origin=(args.clips.parent/clip["path"]).resolve(strict=True)
        checksum=sha256(origin)
        if checksum in checksums:
            parser.error("The same source clip appeared twice.")
        ids.add(name)
        checksums.add(checksum)
        jobs.append((name,label,split,origin))
    if not jobs:
        parser.error("Provide at least one labeled clip.")
    rows=[]
    for name,label,split,origin in jobs:
        target=args.output/"frames"/name
        target.mkdir(parents=True,exist_ok=False)
        subprocess.run([args.ffmpeg,"-v","error","-n","-i",str(origin),
                        "-vf",f"fps={1/args.seconds:.10g},scale=640:640:force_original_aspect_ratio=decrease",
                        "-q:v","2","-start_number","0",str(target/"%05d.jpg")],check=True)
        frames=sorted(target.glob("*.jpg"))
        if not frames:
            raise RuntimeError(f"{name} has no sampled frames.")
        for index,frame in enumerate(frames):
            rows.append(dict(id=f"{name}_{index:05d}",localVideo="true",clipId=name, label=label,split=split,
                             timestampSeconds=f"{index*args.seconds:.3f}", path=str(frame.resolve()),
                             sha256=sha256(frame),source="Local authorized video",sourceGroup=f"clip:{name}"))
    write_rows(args.output/"video_frames.csv",rows)
    print(f"{len(rows)} frames from {len(ids)} complete clip groups.")


if __name__=="__main__":
    main()
