"""Choose a Scanner package with validation only and record the locked test score."""
import argparse
import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image

import train_export as t


def centered(items, side):
    left = (224-side)//2
    axis = left + (2*np.arange(224)+1)*side//448
    return [(row,view,Image.fromarray(np.asarray(image)[axis[:,None],axis[None,:]]))
            for row,view,image in items]


def score_views(session, part, crop, blend, full=None):
    if full is None:
        full=t.run_scores(session,part)
    if not crop:
        return full
    centered_scores=t.run_scores(session,centered(part,crop))
    return (1-np.float32(blend))*full + np.float32(blend)*centered_scores


def evaluate_candidates(directory, validation):
    session=t.ort_session(directory/"room204_scanner.onnx")
    full=t.run_scores(session,validation)
    candidates=[(0,0.,full)]
    for crop in (152,176):
        zoomed=t.run_scores(session,centered(validation,crop))
        for blend in (.35,.5):
            candidates.append((crop,blend,(1-np.float32(blend))*full+np.float32(blend)*zoomed))
    variants=[]
    for crop,blend,predictions in candidates:
        try:
            policy=t.calibrate(validation,predictions)
        except RuntimeError:
            continue
        values=t.evaluate(validation,predictions,policy)
        rank=(-values["nonBatteriesAccepted"],values["batteriesAccepted"],values["macroF1"],-crop)
        variants.append((rank,directory,crop,blend,policy,values,predictions))
    return variants


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--candidate",type=Path,action="append",required=True)
    p.add_argument("--manifest",type=Path,required=True)
    p.add_argument("--output",type=Path,required=True)
    args=p.parse_args()
    rows=t.read_rows(args.manifest)
    val=t.samples(rows,"val")
    all_variants=[entry for candidate in args.candidate for entry in evaluate_candidates(candidate,val)]
    if not all_variants:
        raise RuntimeError("No validation configuration accepted both battery types.")
    _,chosen,crop,blend,rule,metrics,val_scores=max(all_variants,key=lambda v:v[0])
    args.output.mkdir(parents=True,exist_ok=True)
    for name in ("room204_scanner.onnx", "room204_scanner.keras"):
        shutil.copyfile(chosen/name,args.output/name)
    meta=json.loads((chosen/"model_manifest.source.json").read_text(encoding="utf-8"))
    meta.update(batteryAaMinConfidence=rule[0],minPowerMargin=rule[1],centerCropSize=crop,centerCropBlend=blend)
    if crop:
        meta["confidenceMeaning"]="Uncalibrated selected-label score after blending the entire image and centered crop. Quality rejection emits other with score 0."
        meta["centerCropSampling"]="Nearest, integer pixel centers"
    t.write_json(args.output/"model_manifest.source.json",meta)
    t.write_json(args.output/"models.review.json",dict(models=[{key:meta[key] for key in
        ("modelVersion","sha256","batteryAaMinConfidence")}]))
    test=t.samples(rows,"test")
    scores=score_views(t.ort_session(args.output/"room204_scanner.onnx"),test,crop,blend)
    def evaluate_indices(indices):
        return t.evaluate([test[i] for i in indices],scores[indices],rule)
    out=json.loads((chosen/"evaluation.json").read_text(encoding="utf-8"))
    out.update(heldOutPhotos=evaluate_indices([i for i,v in enumerate(test) if v[1]==0]),
               simulatedCamera=evaluate_indices([i for i,v in enumerate(test) if v[1]!=0]),
               scoreThreshold=rule[0],powerMargin=rule[1],runtimeCrop=crop,runtimeCropBlend=blend,
               releaseTrainingCandidate=chosen.name,runtimeValidation=metrics,
               validationRuntimeCandidates=[dict(candidate=d.name,crop=c,blend=b,rule=r,
                   batteriesAccepted=v["batteriesAccepted"],nonBatteriesAccepted=v["nonBatteriesAccepted"],
                   macroF1=v["macroF1"]) for _,d,c,b,r,v,_ in all_variants],
               evaluationScope="Splits preserve source groups. Captures from one Camo session were grouped in train. Model and release policy use validation. Test contains public stills and simulated views.")
    t.write_json(args.output/"evaluation.json",out)
    t.golden(args.output,{"val":val,"test":test},{"val":val_scores,"test":scores},rule)
    print("Release",chosen.name,crop,blend,rule,flush=True)
    for key in ("runtimeValidation","heldOutPhotos","simulatedCamera"):
        m=out[key]
        print(key,{name:m[name] for name in ("count","accuracy","macroF1","batteriesAccepted","batteries",
             "batteryAaaAccepted","batteryTypeCorrectAmongAccepted","nonBatteriesAccepted","nonBatteries")},flush=True)


if __name__=="__main__":
    main()
