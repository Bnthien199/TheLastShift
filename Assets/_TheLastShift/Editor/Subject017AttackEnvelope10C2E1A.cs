using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.Navigation;
namespace TheLastShift.EditorTools
{
 public static class Subject017AttackEnvelope10C2E1A
 {
  public static string Build()
  {
   if(EditorApplication.isPlaying)throw new Exception("EditMode only");var scene=EditorSceneManager.NewPreviewScene();GameObject actor=null;Mesh mesh=new Mesh();
   try{
    actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab"),scene);
    var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>(true);var transforms=actor.GetComponentsInChildren<Transform>(true);var attack=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_TheLastShift/Art/Subject017/Animations/Attack.anim");
    Vector3 min=Vector3.one*999,max=Vector3.one*-999;int samples=0;
    Action capture=()=>{skin.BakeMesh(mesh,true);foreach(var v in mesh.vertices){var local=actor.transform.InverseTransformPoint(skin.transform.TransformPoint(v));min=Vector3.Min(min,local);max=Vector3.Max(max,local);}samples++;};
    for(int i=0;i<=240;i++){attack.SampleAnimation(actor,attack.length*i/240);capture();}
    foreach(string name in new[]{"Idle","FastCrawl","FastCrawl_Doorway"}){
     string path="Assets/_TheLastShift/Art/Subject017/"+(name.EndsWith("_Doorway")?"Doorway10C2A/":"Animations/")+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
     for(int phase=0;phase<8;phase++)for(int early=0;early<3;early++){
      clip.SampleAnimation(actor,clip.length*phase/8);var pos=transforms.Select(t=>t.localPosition).ToArray();var rot=transforms.Select(t=>t.localRotation).ToArray();attack.SampleAnimation(actor,.075f*early);var endPos=transforms.Select(t=>t.localPosition).ToArray();var endRot=transforms.Select(t=>t.localRotation).ToArray();
      for(int blend=1;blend<8;blend++){for(int j=0;j<transforms.Length;j++){transforms[j].localPosition=Vector3.Lerp(pos[j],endPos[j],blend/8f);transforms[j].localRotation=Quaternion.Slerp(rot[j],endRot[j],blend/8f);}capture();}
     }
    }
    string output="Assets/_TheLastShift/Resources/Subject017AttackEnvelope.asset";if(AssetDatabase.LoadAssetAtPath<Subject017ClearanceProfile>(output)!=null)throw new Exception("Preserve existing envelope");
    var profile=ScriptableObject.CreateInstance<Subject017ClearanceProfile>();var shape=new Subject017ProxyBox{center=(min+max)*.5f,half=(max-min)*.5f+Vector3.one*.015f};profile.normal=profile.narrow=new[]{shape};profile.sourceMesh=skin.sharedMesh;profile.sampledPoses=samples;profile.padding=.015f;AssetDatabase.CreateAsset(profile,output);AssetDatabase.SaveAssets();
    string message="Sampled original Attack and early joint blends in preview only; samples="+samples+" length="+attack.length+" localMin="+min+" localMax="+max+" margin=0.015m; whole-skin conservative OBB. Runtime does not play Attack.";System.IO.Directory.CreateDirectory("Assets/_TheLastShift/Documentation/Validation/Prompt10C2E1A/");System.IO.File.WriteAllText("Assets/_TheLastShift/Documentation/Validation/Prompt10C2E1A/AttackEnvelope.txt",message);return message;
   }finally{if(actor!=null)UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(mesh);EditorSceneManager.ClosePreviewScene(scene);}
  }
 }
}
