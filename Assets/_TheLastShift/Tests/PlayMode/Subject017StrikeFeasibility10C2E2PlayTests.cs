#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.AI;
using TheLastShift.Navigation;
using Object=UnityEngine.Object;
namespace TheLastShift.Tests
{
 public sealed class Subject017StrikeFeasibility10C2E2PlayTests
 {
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2E2/";
  [Serializable]sealed class AuditIds{public int[] vertices;}
  [UnityTest,Timeout(180000)]public IEnumerator Controlled303OriginalAttackActuallyTouchesPlayerCapsule()
  {
   int old=Time.captureFramerate;bool oldBackground=Application.runInBackground;Time.captureFramerate=60;Application.runInBackground=true;Time.timeScale=1;Mesh mesh=new Mesh();RenderTexture rt=null;Camera camera=null;RenderTexture oldTarget=null;
   try{
    Directory.CreateDirectory(E);yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
    var cc=Object.FindAnyObjectByType<TheLastShift.Player.FirstPersonController>().GetComponent<CharacterController>();cc.GetComponent<TheLastShift.Player.FirstPersonController>().SetGameplayInputEnabled(false);
    // Explicit controlled combat staging, not a full-route gameplay result.
    cc.enabled=false;cc.transform.position=new Vector3(10.5f,8.03f,3.2f);cc.enabled=true;yield return null;
    var actor=Object.FindAnyObjectByType<Subject017Encounter>().Motor;Assert.That(actor.SpawnForQA(new Vector3(10.5f,8.005f,5.6f),Quaternion.Euler(0,171,0)*Vector3.forward),Is.True);var origin=actor.transform.position;
    Assert.That(Subject017Approach.AttackSpace(origin,171,actor.transform,cc.transform),Is.True,"Unapproved geometry: do not play Attack");
    var animator=actor.GetComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();skin.updateWhenOffscreen=true;animator.applyRootMotion=false;
    camera=Camera.main;oldTarget=camera.targetTexture;rt=new RenderTexture(320,180,24);camera.targetTexture=rt;
    var boxes=Object.FindObjectsByType<BoxCollider>().Where(b=>b.enabled&&!b.isTrigger&&b.bounds.max.y>8.005f&&b.bounds.min.y<10).ToArray();var ids=JsonUtility.FromJson<AuditIds>(File.ReadAllText(E+"StrikeTrajectory.json")).vertices;var weights=skin.sharedMesh.boneWeights;var bind=skin.sharedMesh.bindposes;var original=skin.sharedMesh.vertices;
    int contacts=0;float first=-1,last=-1,error=0;var rows=new List<string>{"seconds,closestSurfaceGap,contactVertex"};animator.Play("Attack",0,0);yield return null;
    for(int frame=0;frame<95;frame++){
     yield return null;Physics.SyncTransforms();Assert.That(Vector3.Distance(origin,actor.transform.position),Is.LessThan(.00001f));skin.BakeMesh(mesh,true);var vertices=mesh.vertices;var matrix=skin.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;
     for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);min=Vector3.Min(min,vertices[i]);max=Vector3.Max(max,vertices[i]);}var bounds=new Bounds((min+max)*.5f,max-min);
     foreach(var box in boxes){if(!bounds.Intersects(box.bounds))continue;var inv=box.transform.worldToLocalMatrix;var half=box.size*.5f;var scale=box.transform.lossyScale;for(int i=0;i<vertices.Length;i++){var v=inv.MultiplyPoint3x4(vertices[i])-box.center;float depth=Mathf.Min((half.x-Mathf.Abs(v.x))*Mathf.Abs(scale.x),Mathf.Min((half.y-Mathf.Abs(v.y))*Mathf.Abs(scale.y),(half.z-Mathf.Abs(v.z))*Mathf.Abs(scale.z)));Assert.That(depth,Is.LessThanOrEqualTo(.00001f),"STOP Attack environment penetration "+box.name+" vertex="+i);}}
     float time=animator.GetCurrentAnimatorStateInfo(0).normalizedTime*1.45f,minGap=999;int contact=-1;
     foreach(int id in ids){var w=weights[id];var v=original[id];var point=skin.bones[w.boneIndex0].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex0].MultiplyPoint3x4(v))*w.weight0+skin.bones[w.boneIndex1].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex1].MultiplyPoint3x4(v))*w.weight1+skin.bones[w.boneIndex2].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex2].MultiplyPoint3x4(v))*w.weight2+skin.bones[w.boneIndex3].localToWorldMatrix.MultiplyPoint3x4(bind[w.boneIndex3].MultiplyPoint3x4(v))*w.weight3;error=Mathf.Max(error,Vector3.Distance(point,vertices[id]));float gap=Vector3.Distance(point,cc.ClosestPoint(point));minGap=Mathf.Min(minGap,gap);if(gap<=.00001f&&time>=.3f&&time<=1.1f){contact=id;contacts++;if(first<0)first=time;last=time;}}
     rows.Add(time.ToString("F6")+","+minGap+","+contact);
    }
    File.WriteAllLines(E+"Controlled303SurfaceContact.csv",rows);File.WriteAllText(E+"Controlled303Feasibility.txt","CONTROLLED COMBAT: player and actor initialized once, original native Attack 1.45s; CC radius=.3 height=1.8; root distance=2.4 aim correction=-9deg; contacts="+contacts+" first="+first+" last="+last+" weightedSkinMaxError="+error+". No catch/GameOver invoked; no enlarged hit volume.");
    Assert.That(error,Is.LessThan(.00001f));Assert.That(contacts,Is.GreaterThan(0),"STOP no physical player collider hit from actual skin surface");
   }finally{if(camera!=null)camera.targetTexture=oldTarget;if(rt!=null){rt.Release();Object.Destroy(rt);}Object.Destroy(mesh);Time.captureFramerate=old;Application.runInBackground=oldBackground;Time.timeScale=1;}
  }
 }
}
#endif
