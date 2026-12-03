#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TheLastShift.AI;
using TheLastShift.Environment;
using TheLastShift.Player;
using TheLastShift.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace TheLastShift.Tests
{
    public sealed partial class Subject017Critical10C2E2PlayTests
    {
        [UnityTest,Timeout(420000)]
        public IEnumerator D1PlayableThreeFloorReviewAndEnding()
        {
            yield return OptionalWingRoundTripAndCurrentCriticalPath();
        }

        sealed class D1Review
        {
            public const string Evidence="Assets/_TheLastShift/Documentation/Validation/Prompt10D1/";
            public readonly string Frames=Path.GetFullPath("Temp/Prompt10D1Frames");
            readonly Camera cam;
            readonly CharacterController cc;
            readonly UIStateManager ui;
            readonly WatcherAI watcher;
            readonly Subject017Encounter subject;
            readonly LightingStateController lighting;
            readonly FlashlightController flash;
            readonly List<string> shots=new List<string>{"Name,Frame,PositionX,PositionY,PositionZ,Powered,Flashlight,Watcher,Subject"};
            readonly List<string> samples=new List<string>{"Frame,Floor,Ms,GC,Watcher,Subject"};
            int previousGc=GC.CollectionCount(0),lastShot=-20;
            bool recordedWatcherReveal;

            public D1Review(Camera camera,CharacterController player,UIStateManager manager,WatcherAI enemy)
            {
                cam=camera;cc=player;ui=manager;watcher=enemy;
                subject=UnityEngine.Object.FindAnyObjectByType<Subject017Encounter>();
                lighting=UnityEngine.Object.FindAnyObjectByType<LightingStateController>();
                flash=player.GetComponent<FlashlightController>();
                Directory.CreateDirectory(Frames);
                Directory.CreateDirectory(Evidence);
            }

            public void Save()
            {
                File.WriteAllLines(Evidence+"CaptureManifest.csv",shots);
                File.WriteAllLines(Evidence+"EditorFrameBaseline.csv",samples);
            }

            public void Shot(string id)
            {
                var p=cc.transform.position;
                Canvas.ForceUpdateCanvases();
                ScreenCapture.CaptureScreenshot(Path.Combine(Frames,id+".png"));
                lastShot=Time.frameCount;
                shots.Add(FormattableString.Invariant($"{id},{Time.frameCount},{p.x:F3},{p.y:F3},{p.z:F3},{lighting.IsPowered},{flash.IsOn},{watcher.State},{subject.State}"));
            }

            public void WatcherReveal(WatcherState state)
            {
                if(recordedWatcherReveal||state!=WatcherState.Patrol)return;
                recordedWatcherReveal=true;
                cam.transform.rotation=Quaternion.LookRotation(watcher.transform.position+Vector3.up*1.45f-cam.transform.position);
                Shot("15_WatcherReveal");
            }

            public void AddView(Action<string,Func<bool>> add,string id,Vector3 focus,bool? flashlight=null)
            {
                int begin=-1;
                bool priorFlash=false;
                Quaternion priorRotation=default;
                add("D1 view "+id,()=>
                {
                    if(begin<0)
                    {
                        priorRotation=cam.transform.rotation;priorFlash=flash.IsOn;
                        if(flashlight.HasValue&&priorFlash!=flashlight.Value&&!flash.TryToggle())
                            throw new InvalidOperationException("Cannot set requested flashlight state for "+id);
                        cam.transform.rotation=Quaternion.LookRotation(focus-cam.transform.position);
                        begin=Time.frameCount;
                        return false;
                    }
                    if(Time.frameCount==begin+1){Shot(id);return false;}
                    if(Time.frameCount<=begin+2)return false;
                    cam.transform.rotation=priorRotation;
                    if(flash.IsOn!=priorFlash)flash.TryToggle();
                    return true;
                });
            }

            public void Record(string step)
            {
                int gc=GC.CollectionCount(0);
                int count=gc-previousGc;
                previousGc=gc;
                if(ui.State!=UIState.Gameplay||!step.StartsWith("CC ",StringComparison.Ordinal)||Time.frameCount-lastShot<5)return;
                float y=cc.transform.position.y;
                int floor=Mathf.Abs(y)<.36f?1:Mathf.Abs(y-4)<.36f?2:Mathf.Abs(y-8)<.36f?3:0;
                if(floor==0)return;
                samples.Add(FormattableString.Invariant($"{Time.frameCount},{floor},{Time.unscaledDeltaTime*1000f:F4},{count},{watcher.State},{subject.State}"));
            }

            public static void AddFurnitureProbe(Action<string,Func<bool>> add,Action<bool,string> check,CharacterController probe,string name,float y,Vector3 motion)
            {
                var col=GameObject.Find(name).GetComponent<BoxCollider>();
                var bounds=col.bounds;
                float zFace=motion.z>0?bounds.min.z:bounds.max.z;
                var start=new Vector3(bounds.center.x,y+.03f,zFace)-motion*.95f;
                float began=-1;
                add("D1 collision "+name,()=>
                {
                    if(began<0)
                    {
                        probe.enabled=false;probe.transform.position=start;probe.enabled=true;
                        Physics.SyncTransforms();began=Time.realtimeSinceStartup;
                    }
                    probe.Move((motion*2+Vector3.down*2)*Time.deltaTime);
                    if(Time.realtimeSinceStartup-began<1.05f)return false;
                    var stop=probe.transform.position;
                    float gap=(zFace-stop.z)*motion.z;
                    check(gap>=.07f&&gap<.55f&&Vector3.Dot(stop-start,motion)>.25f,
                        name+" collision from original collider face; start="+start+" stop="+stop+" gap="+gap.ToString("F3")+" m");
                    return true;
                });
            }
        }
    }
}
#endif
