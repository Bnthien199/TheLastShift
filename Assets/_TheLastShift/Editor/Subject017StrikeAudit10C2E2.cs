using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace TheLastShift.EditorTools
{
 public static class Subject017StrikeAudit10C2E2
 {
  [Serializable]public sealed class Sample{public float seconds,headZ,handZ,tipZ;public float[] gaps;public int[] nearest;}
  [Serializable]public sealed class Audit{public float radius,height,centerY,feetOffset,clipLength;public float[] distances;public Sample[] samples;public int[] vertices;public float weightError;}
  static float Gap(Vector3 point,float distance){var axis=new Vector3(0,Mathf.Clamp(point.y,.33f,1.53f),distance);return Vector3.Distance(point,axis)-.3f;}
  public static string Run()
  {
   if(EditorApplication.isPlaying)throw new Exception("EditMode only");var scene=EditorSceneManager.NewPreviewScene();GameObject actor=null;var baked=new Mesh();
   try{
    actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab"),scene);var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>(true);var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_TheLastShift/Art/Subject017/Animations/Attack.anim");var weights=skin.sharedMesh.boneWeights;var baseVertices=skin.sharedMesh.vertices;var bind=skin.sharedMesh.bindposes;
    Func<int,bool> relevant=b=>skin.bones[b].name=="Head_30"||skin.bones[b].name=="jaw_29"||skin.bones[b].name.Contains("Finger")||skin.bones[b].name.StartsWith("Hand.");
    var ids=Enumerable.Range(0,weights.Length).Where(i=>(relevant(weights[i].boneIndex0)?weights[i].weight0:0)+(relevant(weights[i].boneIndex1)?weights[i].weight1:0)+(relevant(weights[i].boneIndex2)?weights[i].weight2:0)+(relevant(weights[i].boneIndex3)?weights[i].weight3:0)>.5f).ToArray();
    var rows=new List<Sample>();var selected=new HashSet<int>();float error=0;float[] distances={2.2f,2.4f,2.55f,2.6f,2.8f};
    for(int frame=0;frame<=290;frame++){
     float time=clip.length*frame/290;clip.SampleAnimation(actor,time);skin.BakeMesh(baked,true);var vertices=baked.vertices;var row=new Sample{seconds=time,headZ=actor.transform.InverseTransformPoint(skin.bones.Single(b=>b.name=="Head_30").position).z,handZ=actor.transform.InverseTransformPoint(skin.bones.Single(b=>b.name=="Hand.R_69").position).z,tipZ=-999,gaps=Enumerable.Repeat(999f,distances.Length).ToArray(),nearest=new int[distances.Length]};
     foreach(int i in ids){var world=skin.transform.TransformPoint(vertices[i]);var local=actor.transform.InverseTransformPoint(world);row.tipZ=Mathf.Max(row.tipZ,local.z);for(int k=0;k<distances.Length;k++){float gap=Gap(local,distances[k]);if(gap<row.gaps[k]){row.gaps[k]=gap;row.nearest[k]=i;}}
      if(frame%29==0){var w=weights[i];var v=baseVertices[i];var weighted=skin.bones[w.boneIndex0].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex0].MultiplyPoint3x4(v))*w.weight0+skin.bones[w.boneIndex1].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex1].MultiplyPoint3x4(v))*w.weight1+skin.bones[w.boneIndex2].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex2].MultiplyPoint3x4(v))*w.weight2+skin.bones[w.boneIndex3].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex3].MultiplyPoint3x4(v))*w.weight3;error=Mathf.Max(error,Vector3.Distance(world,weighted));}
     }
     if(time>=.3f&&time<=1.1f)foreach(int id in row.nearest)selected.Add(id);rows.Add(row);
    }
    var audit=new Audit{radius=.3f,height=1.8f,centerY=.9f,feetOffset=.03f,clipLength=clip.length,distances=distances,samples=rows.ToArray(),vertices=selected.OrderBy(i=>i).ToArray(),weightError=error};string e="Assets/_TheLastShift/Documentation/Validation/Prompt10C2E2/";Directory.CreateDirectory(e);File.WriteAllText(e+"StrikeTrajectory.json",JsonUtility.ToJson(audit,true));
    var allTransforms=actor.GetComponentsInChildren<Transform>(true);var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_TheLastShift/Art/Subject017/Animations/Idle.anim");Vector3 envMin=Vector3.one*999,envMax=Vector3.one*-999;int envelopeSamples=0;
    Action captureEnvelope=()=>{skin.BakeMesh(baked,true);foreach(var vertex in baked.vertices){var local=actor.transform.InverseTransformPoint(skin.transform.TransformPoint(vertex));envMin=Vector3.Min(envMin,local);envMax=Vector3.Max(envMax,local);}envelopeSamples++;};
    for(int i=0;i<=90;i++){clip.SampleAnimation(actor,clip.length*i/90);captureEnvelope();var positions=allTransforms.Select(t=>t.localPosition).ToArray();var rotations=allTransforms.Select(t=>t.localRotation).ToArray();idle.SampleAnimation(actor,0);var endPositions=allTransforms.Select(t=>t.localPosition).ToArray();var endRotations=allTransforms.Select(t=>t.localRotation).ToArray();for(int blend=1;blend<8;blend++){for(int k=0;k<allTransforms.Length;k++){allTransforms[k].localPosition=Vector3.Lerp(positions[k],endPositions[k],blend/8f);allTransforms[k].localRotation=Quaternion.Slerp(rotations[k],endRotations[k],blend/8f);}captureEnvelope();}}
    var originalEnvelope=AssetDatabase.LoadAssetAtPath<TheLastShift.Navigation.Subject017ClearanceProfile>("Assets/_TheLastShift/Resources/Subject017AttackEnvelope.asset").normal[0];envMin=Vector3.Min(envMin,originalEnvelope.center-originalEnvelope.half);envMax=Vector3.Max(envMax,originalEnvelope.center+originalEnvelope.half);
    string profilePath="Assets/_TheLastShift/Resources/Subject017StrikeProfile.asset";if(AssetDatabase.LoadAssetAtPath<TheLastShift.AI.Subject017StrikeProfile>(profilePath)!=null)throw new Exception("Preserve existing strike profile");var profile=ScriptableObject.CreateInstance<TheLastShift.AI.Subject017StrikeProfile>();profile.envelope=new TheLastShift.Navigation.Subject017ProxyBox{center=(envMin+envMax)*.5f,half=(envMax-envMin)*.5f+Vector3.one*.015f};profile.sourceMesh=skin.sharedMesh;profile.contactVertices=audit.vertices;AssetDatabase.CreateAsset(profile,profilePath);AssetDatabase.SaveAssets();
    return "Recovery envelope samples="+envelopeSamples+" Attack duration="+clip.length+" relevantVertices="+ids.Length+" selected="+selected.Count+" weightedSkinError="+error+" min gaps (actual mesh surface vs player capsule)="+string.Join(",",distances.Select((d,k)=>d+":"+rows.Min(r=>r.gaps[k])).ToArray());
   }finally{if(actor!=null)UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(baked);EditorSceneManager.ClosePreviewScene(scene);}
  }
 }
}
