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
using TheLastShift.Presentation;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public sealed class Subject017DoorwayVideo10C2APlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2A/";
        const string Frames="C:/Users/Admin/Documents/Codex/Subject017Doorway10C2AFrames/";
        GameObject actor,photo;Material fontMaterial;int oldRate;bool oldBackground;RenderTexture rt;Texture2D tex;
        readonly List<string> rows=new List<string>();
        [UnityTearDown] public IEnumerator Close()
        {
            Time.timeScale=1;Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;if(actor!=null)UnityEngine.Object.Destroy(actor);if(photo!=null)UnityEngine.Object.Destroy(photo);if(rt!=null){rt.Release();UnityEngine.Object.Destroy(rt);}if(tex!=null)UnityEngine.Object.Destroy(tex);yield return null;
        }
        [UnityTest,Timeout(360000)] public IEnumerator NativeDoor302CrawlAndFastCrawlVideoAndFourDoorPhotos()
        {
            oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=24;Time.timeScale=1;Application.runInBackground=true;Directory.CreateDirectory(E);Directory.CreateDirectory(Frames);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;UnityEngine.Object.FindAnyObjectByType<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);yield return null;
            photo=new GameObject("10C2A_TemporaryDiagnosticCamera");var camera=photo.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;camera.nearClipPlane=.03f;camera.fieldOfView=55;camera.aspect=16f/9;
            // Temporary, explicitly labelled fill reveals deformation; never saved to the hospital.
            var lamp=new GameObject("TemporaryDiagnosticFill_NOT_Gameplay");lamp.transform.SetParent(photo.transform,false);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.intensity=2.3f;light.range=9;light.shadows=LightShadows.None;light.color=new Color(.88f,.94f,1);
            actor=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab"));actor.name="10C2A_NativeCaptureProbe_NOT_AI";var a=actor.GetComponent<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;actor.GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen=true;var select=actor.GetComponent<Subject017DoorwayAnimator>();
            rt=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);rt.Create();tex=new Texture2D(960,540,TextureFormat.RGB24,false);camera.targetTexture=rt;
            rows.Add("VideoFrame,NativeFrame,NativeTime,Gait,SelectedState,RootX,RootY,RootZ,NormalizedPhase,LeftWristY,RightWristY");int frame=0;
            foreach(bool fast in new[]{false,true})
            {
                select.ResetPresentation();actor.transform.SetPositionAndRotation(new Vector3(2.5f,8.01f,-1.25f),Quaternion.identity);select.SetLocomotion(fast);a.Play(fast?"FastCrawl":"Crawl",0,.625f);a.Update(0);
                camera.transform.position=new Vector3(4.65f,10.05f,4.6f);camera.transform.LookAt(new Vector3(2.45f,8.75f,1.4f));yield return null;Assert.That(select.TryPrepareDoorway(new Vector3(2.5f,8.01f,1.5f),Vector3.forward),Is.True);
                float speed=fast?.72f/1.35f:.48f/2.6f;float moved=0;bool photographed=false;
                while(moved<4.25f)
                {
                    float delta=Mathf.Min(speed*Time.deltaTime,4.25f-moved);moved+=delta;actor.transform.position+=Vector3.forward*delta;yield return null;
                    Capture(camera,Path.Combine(Frames,frame.ToString("D4")+".png"),false);
                    var bones=actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;rows.Add(frame+","+Time.frameCount+","+Time.time+","+(fast?"FastCrawl":"Crawl")+","+select.SelectedState+","+actor.transform.position.x+","+actor.transform.position.y+","+actor.transform.position.z+","+a.GetCurrentAnimatorStateInfo(0).normalizedTime+","+bones.Single(b=>b.name=="Hand.L_90").position.y+","+bones.Single(b=>b.name=="Hand.R_69").position.y);frame++;
                    if(!photographed&&moved>2.25f){Capture(camera,E+(fast?"FastCrawl":"Crawl")+"_Door302_Native.png",true);photographed=true;}
                    if(frame%24==0)File.WriteAllText(E+"VideoCaptureProgress.txt",frame+" actual native frames; "+select.SelectedState+"; root z="+actor.transform.position.z);
                }
                Assert.That(select.HasDoorwayContext,Is.False);Assert.That(select.SelectedState,Is.EqualTo(fast?"FastCrawl":"Crawl"));
            }
            // Native animated poses at each ORIGINAL frame, not photos used as motion proof.
            foreach(int door in new[]{301,302,303,304})
            {
                float x=door==301?-4.5f:door==302?2.5f:door==303?10.5f:-5;float z=door==304?-2.5f:1.5f;
                select.ResetPresentation();actor.transform.SetPositionAndRotation(new Vector3(x,8.01f,z-.5f),Quaternion.identity);a.Play("FastCrawl_Doorway",0,.625f);yield return null;yield return null;
                camera.transform.position=new Vector3(x+1.9f,10.05f,z+3.1f);camera.transform.LookAt(new Vector3(x,8.75f,z));Capture(camera,E+"Door"+door+"_Native.png",true);
            }
            File.WriteAllLines(E+"NativeVideoFrames.csv",rows);File.WriteAllText(E+"NativeVideoCapture.txt","COMPLETE; "+frame+" native PlayerLoop frames; 960x540, 24 fps, no audio. Door302: original Crawl -> Crawl_Doorway -> original Crawl, then FastCrawl equivalents. Temporary diagnostic fill only; original scene/colliders/assets; scale1. No AI/NavMeshAgent. Captured at fixed simulation delta; NOT realtime FPS measurement. Raw frames: "+Frames);Assert.That(frame,Is.GreaterThan(700));
        }
        void Capture(Camera camera,string path,bool full)
        {
            var previous=RenderTexture.active;
            if(!full){camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());RenderTexture.active=previous;return;}
            var target=RenderTexture.GetTemporary(1920,1080,24);var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}finally{camera.targetTexture=rt;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);}
        }
    }
}
#endif
