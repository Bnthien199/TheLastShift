"""Fine-tune the seven-label ECHO Scanner model and export ONNX with audited tests."""
import argparse
import csv
import itertools
import json
import math
import time
import importlib.metadata
from collections import Counter
from pathlib import Path

import keras
import numpy as np
import onnx
import onnxruntime as ort
import tensorflow as tf
import tf2onnx
from PIL import Image, ImageEnhance, ImageFilter, ImageOps

from prepare_dataset import CLASSES, SEED, SPLITS, canonical_image, read_rows, sha256

SIDE = 224
OTHER = CLASSES.index("other")
VERSION = "echo-room204-mnv2-1.0.0"
LUMA = np.array([.2126, .7152, .0722], dtype=np.float32)
MIN_LUMA, MIN_CONTRAST = 18.0, 4.0
BILINEAR = Image.Resampling.BILINEAR


def write_json(file, value):
    file.write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def variation(image, index, seed):
    if index == 0:
        return image
    rng = np.random.default_rng(seed + index)
    constraints = ((.83,1.0,12,.72,1.15,11), (.60,.88,34,.75,1.05,19), (.72,.95,27,.43,.70,17))
    lower,upper,rotation,low_light,high_light,shift = constraints[index-1]
    side = int(round(SIDE*rng.uniform(lower,upper)))
    rgb = np.asarray(image)
    border = np.concatenate([rgb[0], rgb[-1], rgb[:,0], rgb[:,-1]])
    neutral = tuple(np.uint8(np.median(border,axis=0)))
    angle = rng.uniform(-rotation,rotation)
    patch = image.resize((side,side),BILINEAR).rotate(angle,BILINEAR,fillcolor=neutral)
    mask = Image.new("L", (side,side))
    mask.paste(255,(5,5,side-5,side-5))
    mask = mask.filter(ImageFilter.GaussianBlur(4)).rotate(angle,BILINEAR)
    result = Image.new("RGB",(SIDE,SIDE),neutral)
    dx,dy = rng.integers(-shift,shift+1,2)
    result.paste(patch,((SIDE-side)//2+int(dx),(SIDE-side)//2+int(dy)),mask)
    result = ImageEnhance.Brightness(result).enhance(float(rng.uniform(low_light,high_light)))
    if index == 3:
        result = result.resize((160,160),BILINEAR).resize((SIDE,SIDE),BILINEAR)
    return result


def padded_body(path):
    with Image.open(path) as original:
        photo=ImageOps.exif_transpose(original).convert("RGB")
        pixels=np.asarray(photo)
        outline=np.concatenate((pixels[0],pixels[-1],pixels[:,0],pixels[:,-1]))
        color=tuple(np.uint8(np.median(outline,axis=0)))
        thumbnail=ImageOps.contain(photo,(188,188),BILINEAR)
        canvas=Image.new("RGB",(SIDE,SIDE),color)
        canvas.paste(thumbnail,((SIDE-thumbnail.width)//2,(SIDE-thumbnail.height)//2))
        return canvas


def close_camera_view(image, seed):
    rng = np.random.default_rng(seed)
    side = round(SIDE * rng.uniform(.73, .95))
    offset = (SIDE - side) // 2
    x, y = rng.integers(-offset // 2, offset // 2 + 1, size=2) + offset
    enlarged = image.crop((x, y, x + side, y + side)).resize((SIDE, SIDE), BILINEAR)
    turned = variation(enlarged, 1, seed + 204)
    turned = ImageEnhance.Contrast(turned).enhance(float(rng.uniform(.70, 1.15)))
    return turned.filter(ImageFilter.GaussianBlur(float(rng.uniform(.30, 1.30))))


def samples(rows, split, battery_framing=False, close_camera=False):
    result = []
    for row in rows:
        if row["split"] != split:
            continue
        if split == "val" and row.get("validationEligible") == "no":
            continue
        source = canonical_image(row["path"])
        seed = int(row["sha256"][:8], 16)
        for view in range(4):
            result.append((row,view,variation(source,view,seed)))
        if split=="train" and battery_framing and (row["label"] in CLASSES[:2] or row.get("kind") not in ("", None)):
            preserved=padded_body(row["path"])
            result.append((row,4,preserved))
            wide=preserved.transpose(Image.Transpose.ROTATE_90 if seed % 2 else Image.Transpose.ROTATE_270)
            result.append((row,5,variation(wide,2,seed+400)))
        if split == "train" and close_camera:
            result.append((row, 6, close_camera_view(source, seed)))
    return result


def to_batch(items):
    return np.asarray([np.asarray(photo) for _,_,photo in items],dtype=np.float32)


def build_backbone(weights):
    net = keras.applications.MobileNetV2(input_shape=(SIDE,SIDE,3), include_top=False,
                                         weights=str(weights) if weights else "imagenet")
    boundary = net.get_layer("block_15_add").output
    rgb = keras.Input((SIDE,SIDE,3), dtype="float32", name="rgb")
    scale = keras.layers.Rescaling(1/127.5, offset=-1, name="mobilenet_rgb")(rgb)
    prefix = keras.Model(net.input,boundary,name="mobilenetv2_first_blocks")
    prefix.trainable = False
    encoder = keras.Model(rgb,prefix(scale,training=False),name="rgb_to_features")
    tail = keras.Model(boundary,net.output,name="mobilenetv2_last_block")
    return encoder,tail


def export_onnx(model, path, batch):
    signature = (tf.TensorSpec([batch,SIDE,SIDE,3],tf.float32,name="rgb"),)

    @tf.function(input_signature=signature)
    def infer(rgb):
        return {"scores":model(rgb,training=False)}

    tf2onnx.convert.from_function(infer,input_signature=signature,opset=15,output_path=str(path))
    onnx.checker.check_model(str(path))


def ort_session(path, directml=False, profile=False):
    options=ort.SessionOptions()
    options.intra_op_num_threads=4
    options.inter_op_num_threads=1
    options.execution_mode=ort.ExecutionMode.ORT_SEQUENTIAL
    options.enable_mem_pattern=not directml
    options.enable_profiling=profile
    if profile:
        options.profile_file_prefix=str(path.parent/"directml_profile")
    providers=["DmlExecutionProvider","CPUExecutionProvider"] if directml else ["CPUExecutionProvider"]
    return ort.InferenceSession(str(path),sess_options=options,providers=providers)


def extract(encoder, grouped_data, output, use_directml):
    batch_size=12
    session=None
    milliseconds=0.
    providers=[]
    gpu_nodes=0
    if use_directml and "DmlExecutionProvider" in ort.get_available_providers():
        frozen_path=output/"feature_extractor.onnx"
        try:
            export_onnx(encoder,frozen_path,batch_size)
            warmup=ort_session(frozen_path,True,profile=True)
            fixture=to_batch(grouped_data["train"][:batch_size])
            provider_scores=warmup.run(None,{warmup.get_inputs()[0].name:fixture})[0]
            reference=encoder(fixture,training=False).numpy()
            np.testing.assert_allclose(provider_scores, reference, atol=.003, rtol=.003)
            with Path(warmup.end_profiling()).open(encoding="utf-8") as profile:
                gpu_nodes=sum(e.get("args",{}).get("provider")=="DmlExecutionProvider" for e in json.load(profile))
            if gpu_nodes>0:
                session=ort_session(frozen_path,True)
                providers=session.get_providers()
        except (RuntimeError,ValueError,AssertionError) as error:
            print(f"DirectML probe unavailable. Using CPU. {type(error).__name__}: {error}", flush=True)
    if session is None:
        providers=["TensorFlow CPU"]
    groups={}
    for split, data in grouped_data.items():
        start=time.perf_counter()
        batches=[]
        for offset in range(0,len(data),batch_size):
            images=to_batch(data[offset:offset+batch_size])
            if session is None:
                cached=encoder(images,training=False).numpy()
            else:
                count=len(images)
                if count<batch_size:
                    images=np.concatenate((images,np.repeat(images[-1:],batch_size-count,axis=0)))
                cached=session.run(None,{session.get_inputs()[0].name:images})[0][:count]
            batches.append(cached)
        groups[split]=np.concatenate(batches)
        elapsed=(time.perf_counter()-start)*1000
        milliseconds+=elapsed
        print(f"{split}: {len(data)} views encoded in {elapsed/1000:.1f}s via {providers}",flush=True)
    return groups,dict(providers=providers,directMLProfileNodes=gpu_nodes,elapsedMs=round(milliseconds,1))


def labels(items):
    return np.asarray([CLASSES.index(row["label"]) for row,_,_ in items],dtype=np.int32)


def train_weights(items, y, hard_negative_weight, aaa_weight):
    frequencies=np.bincount(y,minlength=len(CLASSES))
    weights=np.sqrt(len(y)/(len(CLASSES)*frequencies[y]))
    capture=np.array([row.get("source")=="Camo (local)" for row,_,_ in items])
    weights[capture]*=1.65
    hard = np.asarray([row.get("kind") and row["label"]=="other" for row,_,_ in items], dtype=bool)
    weights[hard] *= hard_negative_weight
    weights[y==1] *= aaa_weight
    return np.clip(weights,.52,3.8).astype(np.float32)


def quality(items):
    results=[]
    for _,_,photo in items:
        luminance=np.asarray(photo,dtype=np.float32) @ LUMA
        results.append(luminance.mean()>=MIN_LUMA and luminance.std()>=MIN_CONTRAST)
    return np.asarray(results,dtype=bool)


def judgement(scores, valid_quality, cutoff, gap, minimum_power_mass=0.0):
    top=scores.argmax(axis=1)
    class_score=scores[np.arange(len(scores)),top]
    battery_score = scores[:,:2].sum(axis=1) if minimum_power_mass>0 else class_score
    power_margin=battery_score-scores[:,2:].max(axis=1)
    confidence=np.where(valid_quality,class_score,0)
    top=np.where(valid_quality,top,OTHER)
    accepted=(top<2)&(confidence>=cutoff)&(battery_score>=minimum_power_mass)&(power_margin>=gap)
    return top,confidence,accepted


def evaluate(items, scores, threshold):
    y=labels(items)
    pred,confidence,accepted=judgement(scores,quality(items),*threshold)
    confusion=np.zeros((len(CLASSES),len(CLASSES)),dtype=np.int32)
    np.add.at(confusion,(y,pred),1)
    counts=[]
    for i,name in enumerate(CLASSES):
        count=int(confusion[i].sum())
        guessed=int(confusion[:,i].sum())
        tp=int(confusion[i,i])
        precision=tp/max(1,guessed)
        recall=tp/max(1,count)
        f1=2*precision*recall/max(1e-12,precision+recall)
        counts.append(dict(label=name,count=count,correct=tp,precision=precision,recall=recall,f1=f1))
    return dict(count=len(y),accuracy=float(np.mean(y==pred)),macroF1=float(np.mean([x["f1"] for x in counts])),
                confusionMatrix=confusion.tolist(),perClass=counts,
                batteries=int((y<2).sum()),batteriesAccepted=int((accepted&(y<2)).sum()),
                batteryAaAccepted=int((accepted&(y==0)).sum()),batteryAaaAccepted=int((accepted&(y==1)).sum()),
                batteryTypeCorrectAmongAccepted=int((accepted&(y<2)&(y==pred)).sum()),
                nonBatteries=int((y>=2).sum()),nonBatteriesAccepted=int((accepted&(y>=2)).sum()),
                wrongBatteryKinds=dict(Counter(row["kind"] for row,_,_ in items
                    if row.get("kind") and row["label"]=="other")),
                incorrectlyAcceptedIds=sorted({row["id"] for (row,_,_), passed, target in
                    zip(items,accepted,y,strict=True) if passed and target>=2}))


def calibrate(items, scores):
    y=labels(items)
    light=quality(items)
    choices=[]
    for score,gap in itertools.product(range(34,96,2),range(6,37,5)):
        pair=(score/100,gap/100)
        _,_,accept=judgement(scores,light,*pair)
        aa=int((accept&(y==0)).sum()); aaa=int((accept&(y==1)).sum())
        false=int((accept&(y>=2)).sum())
        if aa and aaa:
            ratio=(aa/max(1,int((y==0).sum()))+aaa/max(1,int((y==1).sum())))/2
            choices.append(((-false,ratio,aa+aaa,-pair[0],-pair[1]),pair))
    if not choices:
        raise RuntimeError("Validation never recognized both allowed battery types.")
    return max(choices)[1]


@keras.saving.register_keras_serializable(package="echo")
class PowerGroupingLoss(keras.losses.Loss):
    def __init__(self, power_cost, **kwargs):
        super().__init__(**kwargs)
        self.power_cost = power_cost

    def call(self, y_true, scores):
        labels = tf.cast(tf.reshape(y_true, (-1,)), tf.int32)
        grouped = tf.clip_by_value(tf.reduce_sum(scores[:, :2], axis=1), 1e-6, 1.-1e-6)
        target = tf.cast(labels < 2, scores.dtype)
        power_error = -(target*tf.math.log(grouped) + (1.-target)*tf.math.log1p(-grouped))
        class_error = keras.losses.sparse_categorical_crossentropy(labels, scores)
        return class_error + self.power_cost * power_error

    def get_config(self):
        return dict(super().get_config(), power_cost=self.power_cost)


def build_head(shape, grouped):
    embedding = keras.Input(shape, name="embedding")
    if not grouped:
        dropped = keras.layers.Dropout(.18)(embedding)
        scores = keras.layers.Dense(len(CLASSES), activation="softmax", name="classifier_scores")(dropped)
    else:
        hidden = keras.layers.Dense(160, activation="relu", kernel_regularizer=keras.regularizers.L2(.0004))(embedding)
        hidden = keras.layers.Dropout(.28)(hidden)
        battery = keras.layers.Dense(1, activation="sigmoid", name="battery_group")(hidden)
        other = keras.layers.Rescaling(-1., offset=1., name="outside_group")(battery)
        size = keras.layers.Dense(2, activation="softmax", name="battery_subtype")(hidden)
        classes = keras.layers.Dense(len(CLASSES)-2, activation="softmax", name="outside_subtype")(hidden)
        scores = keras.layers.Concatenate(name="classifier_scores")([
            keras.layers.Multiply()([battery, size]), keras.layers.Multiply()([other, classes]),
        ])
    return keras.Model(embedding, scores, name="scanner_head")


def train(encoder,tail,features,examples,power_cost,hard_negative_weight,aaa_weight,grouped_head=False):
    y={split:labels(part) for split,part in examples.items()}
    weight=train_weights(examples["train"],y["train"],hard_negative_weight,aaa_weight)
    loss=PowerGroupingLoss(power_cost) if power_cost else "sparse_categorical_crossentropy"
    tail.trainable=False
    join_inputs=keras.Input(tuple(features["train"].shape[1:]))
    endpoint=tail(join_inputs,training=False)
    descriptor=keras.layers.GlobalAveragePooling2D(name="spatial_average")(endpoint)
    if grouped_head:
        descriptor=keras.layers.Concatenate(name="battery_features")([
            descriptor, keras.layers.GlobalMaxPooling2D()(endpoint),
            keras.layers.GlobalAveragePooling2D()(join_inputs), keras.layers.GlobalMaxPooling2D()(join_inputs),
        ])
    head=build_head(tuple(descriptor.shape[1:]), grouped_head)
    embed=keras.Model(join_inputs,descriptor,name="scanner_embedding")
    join=keras.Model(join_inputs,head(descriptor),name="scanner_retrained")
    vector={key:np.concatenate([embed(value[i:i+32],training=False).numpy()
             for i in range(0,len(value),32)]) for key,value in features.items() if key!="test"}
    head.compile(keras.optimizers.Adam(.0012),loss=loss,jit_compile=False)
    frozen=head.fit(vector["train"],y["train"],sample_weight=weight,validation_data=(vector["val"],y["val"]),
                    epochs=46,batch_size=48,verbose=2,callbacks=[
                    keras.callbacks.EarlyStopping(monitor="val_loss",patience=7,restore_best_weights=True)])
    old_weights=join.get_weights()
    before=join.predict(features["val"],batch_size=32,verbose=0)
    trial_scores={"head":before}
    histories={"head":frozen.history}
    tail.trainable=True
    for layer in tail.layers:
        layer.trainable=isinstance(layer,(keras.layers.Conv2D,keras.layers.DepthwiseConv2D))
    tail_parameters=sum(int(np.prod(w.shape)) for w in tail.trainable_weights)
    join.compile(keras.optimizers.Adam(.00012),loss=loss,jit_compile=False)
    tuned=join.fit(features["train"],y["train"],sample_weight=weight,validation_data=(features["val"],y["val"]),
                   epochs=7,batch_size=24,verbose=2,callbacks=[
                   keras.callbacks.EarlyStopping(monitor="val_loss",patience=3,restore_best_weights=True)])
    trial_scores["fine-tuned"]=join.predict(features["val"],batch_size=32,verbose=0)
    histories["fine-tuned"]=tuned.history
    selections={}
    for trial,scores in trial_scores.items():
        try:
            thresholds=calibrate(examples["val"],scores)
        except RuntimeError:
            continue
        summary=evaluate(examples["val"],scores,thresholds)
        selections[trial]=dict(thresholds=thresholds,metrics=summary)
        print(trial,thresholds,{k:summary[k] for k in ("accuracy","batteriesAccepted","batteries","nonBatteriesAccepted")},flush=True)
    if not selections:
        raise RuntimeError("Neither checkpoint accepted both power types on validation.")
    picked=max(selections,key=lambda k:(-selections[k]["metrics"]["nonBatteriesAccepted"],
        selections[k]["metrics"]["batteriesAccepted"],selections[k]["metrics"]["macroF1"]))
    if picked=="head":
        join.set_weights(old_weights)
    return (keras.Model(encoder.input,join(encoder.output,training=False),name="echo_room204_mobilenetv2"),
            selections[picked]["thresholds"],histories,selections,picked,tail_parameters)


def run_scores(session, examples):
    name=session.get_inputs()[0].name
    results=[session.run(None,{name:to_batch([one])})[0][0] for one in examples]
    return np.asarray(results,dtype=np.float32)


def golden(output, grouped_data, all_scores, thresholds):
    folder=output/"golden"
    folder.mkdir(exist_ok=True)
    entries=[]
    needed=list(CLASSES)+["wrong_battery"]
    for need in needed:
        options=[]
        for split in ("test","val"):
            group=grouped_data[split]
            preds,confs,accepted=judgement(all_scores[split],quality(group),*thresholds)
            for (row,view,photo),pred,score,passed in zip(group,preds,confs,accepted,strict=True):
                expected=row["label"]
                relevant=(expected==need) or (need=="wrong_battery" and expected=="other" and row.get("kind"))
                if not relevant or (expected in CLASSES[:2]) != bool(passed):
                    continue
                rank=(CLASSES[pred]==expected,view==0,split=="test")
                options.append((rank,row,view,photo,pred,score,passed,split))
        if not options:
            raise RuntimeError(f"No golden fixture for {need}.")
        _,row,view,photo,pred,conf,passed,split=max(options,key=lambda v:v[0])
        path=f"{len(entries)+1:02d}_{need}.png"
        photo.save(folder/path)
        reason = "" if passed else "CONFIDENCE_LOW" if pred<2 or pred==OTHER else "WRONG_OBJECT"
        entries.append(dict(file=path,expectedLabel=row["label"],predictedClassId=CLASSES[pred],confidence=float(conf),
                            acceptedByModel=bool(passed),reasonCode=reason,partition=split,view=view,
                            **{k:row.get(k,"") for k in ("id","title","url","author","source","license","licenseUrl","kind")}))
    for name,luma in (("blank",105),("dark",5)):
        path=f"{len(entries)+1:02d}_{name}.png"
        Image.new("RGB",(SIDE,SIDE),(luma,)*3).save(folder/path)
        entries.append(dict(file=path,expectedLabel="other",predictedClassId="other",confidence=0,
                            acceptedByModel=False,reasonCode="CONFIDENCE_LOW",partition="quality_fixture"))
    write_json(folder/"results.json",dict(cases=entries))
    with (folder/"photo_credits.csv").open("w",encoding="utf-8",newline="") as file:
        fields=("file","title","author","source","url","license","licenseUrl","partition","view")
        writer=csv.DictWriter(file,fields,extrasaction="ignore")
        writer.writeheader()
        writer.writerows(entries)


def save_inference_checkpoint(model, destination):
    """Save a Keras model whose inference loader needs only standard layers."""
    def clear_training_config(value):
        if isinstance(value, dict):
            return {k: None if k == "compile_config" else clear_training_config(v) for k, v in value.items()}
        if isinstance(value, (tuple, list)):
            return [clear_training_config(v) for v in value]
        return value

    config = clear_training_config(keras.saving.serialize_keras_object(model))
    plain = keras.saving.deserialize_keras_object(config)
    plain.set_weights(model.get_weights())
    plain.save(destination)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--imagenet-weights",type=Path)
    parser.add_argument("--directml",action="store_true")
    parser.add_argument("--power-cost",type=float,default=0.0)
    parser.add_argument("--hard-negative-weight",type=float,default=1.0)
    parser.add_argument("--aaa-weight",type=float,default=1.0)
    parser.add_argument("--model-version",default=VERSION)
    parser.add_argument("--battery-framing",action="store_true")
    parser.add_argument("--close-camera",action="store_true")
    parser.add_argument("--grouped-head",action="store_true")
    parser.add_argument("--candidate-only",action="store_true")
    args=parser.parse_args()
    out=args.output.resolve()
    out.mkdir(parents=True,exist_ok=True)
    tf.config.threading.set_intra_op_parallelism_threads(6)
    tf.config.threading.set_inter_op_parallelism_threads(2)
    keras.utils.set_random_seed(SEED)
    rows=read_rows(args.manifest)
    examples={s:samples(rows,s,args.battery_framing,args.close_camera) for s in ("train","val")}
    encoder,tail=build_backbone(args.imagenet_weights)
    # The test images are held until checkpoint and thresholds have been locked.
    features,backend=extract(encoder,{s:examples[s] for s in ("train","val")},out,args.directml)
    model,rule,history,validation,selected,parameters=train(encoder,tail,features,{s:examples[s] for s in ("train","val")},
                args.power_cost,args.hard_negative_weight,args.aaa_weight,args.grouped_head)
    print("Selected",selected,rule,flush=True)
    file=out/"room204_scanner.onnx"
    export_onnx(model,file,1)
    save_inference_checkpoint(model,out/"room204_scanner.keras")
    session=ort_session(file)
    parity_partition = "val" if args.candidate_only else "test"
    if not args.candidate_only:
        examples["test"]=samples(rows,"test")
    measured={s:run_scores(session,examples[s]) for s in examples if s!="train"}
    parity_set=examples[parity_partition]
    parity_indices=list(range(0,len(parity_set),max(1,len(parity_set)//24)))
    test_golden=[parity_set[i] for i in parity_indices]
    reference=np.concatenate([model(to_batch(test_golden[i:i+12]),training=False).numpy()
                                for i in range(0,len(test_golden),12)])
    converted=measured[parity_partition][parity_indices]
    np.testing.assert_allclose(reference,converted,atol=.0003)
    digest=sha256(file)
    meta=dict(modelVersion=args.model_version,sha256=digest,runtimeSha256="__RUNTIME_SHA256__",classIndexOrder=CLASSES,
              batteryAaMinConfidence=rule[0],minPowerMargin=rule[1],minMeanLuma=MIN_LUMA,minLumaContrast=MIN_CONTRAST,
              datasetManifestSha256=sha256(args.manifest),opset=15,
              confidenceMeaning="Uncalibrated top-label softmax score. Quality rejection emits other with score 0.",
              input=dict(name=session.get_inputs()[0].name,shape=[1,SIDE,SIDE,3],dtype="float32",layout="NHWC",
                         channelOrder="RGB",range=[0,255],normalization="pixels / 127.5 - 1 inside ONNX"),
              output=dict(name=session.get_outputs()[0].name,shape=[1,len(CLASSES)],dtype="float32"))
    write_json(out/"model_manifest.source.json",meta)
    write_json(out/"models.review.json",dict(models=[{key:meta[key] for key in
              ("modelVersion","sha256","batteryAaMinConfidence")}]))
    def subset(indices):
        return evaluate([examples["test"][i] for i in indices],measured["test"][indices],rule)
    versions={package:importlib.metadata.version(package) for package in
              ("tensorflow","keras","tf2onnx","onnx","numpy","Pillow")}
    versions["onnxruntime"]=ort.__version__
    stats=dict(seed=SEED,modelVersion=args.model_version,selected=selected,featureExtraction=backend,
               candidateTailTrainableParameters=parameters,
               trainingPolicy=dict(powerCost=args.power_cost,hardNegativeWeight=args.hard_negative_weight,aaaWeight=args.aaa_weight,
                                   batteryFraming=args.battery_framing,closeCamera=args.close_camera,groupedHead=args.grouped_head),
               selectedTailTrainableParameters=parameters if selected=="fine-tuned" else 0,
               validationCandidates=validation,history=history,scoreThreshold=rule[0],powerMargin=rule[1],
               labels=CLASSES,counts={s:dict(Counter(r["label"] for r in rows if r["split"]==s)) for s in SPLITS},
               kerasOnnxParity=dict(partition=parity_partition,samples=len(reference),maxAbsoluteScoreDifference=float(np.max(np.abs(reference-converted)))),
               prerequisites=versions,androidLive="NotRun")
    if not args.candidate_only:
        stats["heldOutPhotos"]=subset([i for i,entry in enumerate(examples["test"]) if entry[1]==0])
        stats["simulatedCamera"]=subset([i for i,entry in enumerate(examples["test"]) if entry[1]!=0])
        golden(out,examples,measured,rule)
    write_json(out/"evaluation.json",stats)
    keep=("heldOutPhotos","simulatedCamera","kerasOnnxParity")
    print(json.dumps({k:stats[k] for k in keep if k in stats}),flush=True)


if __name__=="__main__":
    main()
