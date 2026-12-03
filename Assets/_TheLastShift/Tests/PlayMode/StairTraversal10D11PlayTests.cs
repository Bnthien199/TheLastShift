#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.Environment;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Player;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class StairTraversal10D11PlayTests
    {
        const string Logs="Logs/Prompt10D11/";
        static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
        readonly List<string> rows=new List<string>();
        CharacterController cc;
        FirstPersonController fps;
        Keyboard keys;

        static Vector3 Horizontal(Vector3 v)=>new Vector3(v.x,0,v.z);

        IEnumerator Approach(Vector3 target)
        {
            float deadline=Time.realtimeSinceStartup+18;
            while(Horizontal(target-cc.transform.position).magnitude>.075f&&Time.realtimeSinceStartup<deadline)
            {
                var d=Horizontal(target-cc.transform.position);
                cc.Move(Vector3.ClampMagnitude(d,5f*Time.deltaTime)+Vector3.down*2f*Time.deltaTime);
                yield return null;
            }
            Assert.That(Horizontal(target-cc.transform.position).magnitude,Is.LessThan(.1f),target.ToString());
        }

        IEnumerator Move(Vector3 target,bool sprint,string label)
        {
            var start=cc.transform.position;
            float deadline=Time.realtimeSinceStartup+16,maxSpeed=0,maxAir=0,air=0,maxRise=0;
            int ground=0,steps=0;
            while(Horizontal(target-cc.transform.position).magnitude>.115f&&Time.realtimeSinceStartup<deadline)
            {
                var before=cc.transform.position;
                var direction=Horizontal(target-before);
                cc.transform.rotation=Quaternion.LookRotation(direction);
                InputSystem.QueueStateEvent(keys,sprint?new KeyboardState(Key.W,Key.LeftShift):new KeyboardState(Key.W));
                yield return null;
                var current=cc.transform.position;
                float dt=Mathf.Max(.0001f,Time.deltaTime);
                maxSpeed=Mathf.Max(maxSpeed,Horizontal(current-before).magnitude/dt);
                maxRise=Mathf.Max(maxRise,current.y-before.y);
                steps++;
                if(cc.isGrounded){ground++;air=0;}else{air+=dt;maxAir=Mathf.Max(maxAir,air);}
                Assert.That(current.y,Is.GreaterThan(Mathf.Min(start.y,target.y)-.30f),label+" fall");
                Assert.That(fps.IsCursorCaptured,Is.True,label+" input capture");
            }
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return null;
            var end=cc.transform.position;
            rows.Add(FormattableString.Invariant($"{label},{sprint},{start:F3},{end:F3},{ground},{steps},{maxAir:F4},{maxRise:F4},{maxSpeed:F3}"));
            Assert.That(Horizontal(target-end).magnitude,Is.LessThan(.22f),label+" horizontal arrival");
            Assert.That(Mathf.Abs(end.y-target.y),Is.LessThan(.32f),label+" landing height");
            Assert.That(ground,Is.GreaterThan(0),label+" grounded");
            Assert.That(maxAir,Is.LessThan(.29f),label+" prolonged unsupported motion");
            Assert.That(maxRise,Is.LessThan(.36f),label+" unexpected launch");
            Assert.That(maxSpeed,Is.GreaterThan(sprint?3.8f:2.2f),label+" locomotion speed");
        }

        IEnumerator ProbeInnerRail(float floor)
        {
            cc.transform.rotation=Quaternion.LookRotation(Vector3.right);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));
            yield return new WaitForSeconds(.8f);
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return null;
            var end=cc.transform.position;
            rows.Add($"inner rail y={floor:F1} blocked player at {end:F3}");
            Assert.That(end.x,Is.InRange(1.60f,2.55f),"inner rail physical guard");
            Assert.That(Mathf.Abs(end.y-floor),Is.LessThan(.3f));
            yield return Move(new Vector3(1,floor,-8.15f),false,"rail-return");
        }

        IEnumerator Up(float floor,bool sprint)
        {
            string mode=(floor==0?"12":"23")+" up";
            if(!sprint)
            {
                yield return Move(new Vector3(1,floor+1.2f,-8.15f),false,mode+" lower rail approach");
                yield return ProbeInnerRail(floor+1.2f);
            }
            yield return Move(new Vector3(1,floor+2,-13),sprint,mode+" west");
            yield return Move(new Vector3(5,floor+2,-13),sprint,mode+" intermediate landing");
            yield return Move(new Vector3(5,floor+4,-3.2f),sprint,mode+" east");
        }

        IEnumerator Down(float floor,bool sprint)
        {
            string mode=(floor==0?"12":"23")+" down";
            yield return Move(new Vector3(5,floor+2,-13),sprint,mode+" east");
            yield return Move(new Vector3(1,floor+2,-13),sprint,mode+" intermediate landing");
            yield return Move(new Vector3(1,floor,-3.6f),sprint,mode+" west");
        }

        void CheckPower(string phase,bool powered)
        {
            var lighting=Find<LightingStateController>();
            lighting.RefreshPowerState();
            Assert.That(lighting.IsPowered,Is.EqualTo(powered),phase);
            Assert.That(lighting.CircuitCount,Is.EqualTo(30));
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length,Is.EqualTo(33));
            var circuits=new SerializedObject(lighting).FindProperty("circuits");
            for(int i=0;i<circuits.arraySize;i++)
            {
                var circuit=circuits.GetArrayElementAtIndex(i);
                var light=(Light)circuit.FindPropertyRelative("light").objectReferenceValue;
                float value=circuit.FindPropertyRelative(powered?"poweredIntensity":"emergencyIntensity").floatValue;
                Assert.That(light,Is.Not.Null);
                Assert.That(light.intensity,Is.EqualTo(value).Within(.001f),phase+" "+light.name);
                Assert.That(light.enabled,Is.EqualTo(value>0),phase+" "+light.name);
                rows.Add(FormattableString.Invariant($"{phase},{i},{light.name},{light.intensity:F3},{light.enabled}"));
            }
        }

        void AssertFixtures()
        {
            var lights=Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            var lower=lights.Single(l=>l.name=="Stairwell");
            var shell=lower.transform.parent.Find("LandingFixture_Housing").GetComponent<Renderer>();
            var diffuser=lower.transform.parent.Find("LandingFixture_Diffuser").GetComponent<Renderer>();
            var upperLanding=GameObject.Find("Floor03_MidLanding").GetComponent<BoxCollider>().bounds;
            Assert.That(shell.bounds.max.y,Is.EqualTo(upperLanding.min.y).Within(.003f));
            Assert.That(lower.transform.position.y,Is.LessThan(diffuser.bounds.min.y));
            Assert.That(lower.transform.forward.y,Is.LessThan(-.5f));
            Assert.That(lower.renderingLayerMask,Is.EqualTo(16));
            foreach(string name in new[]{"F3_StairWest_Light","F3_StairEast_Light","F3_StairSoffitWash_Light"})
            {
                var light=lights.Single(l=>l.name==name);
                Assert.That(light.type,Is.EqualTo(LightType.Spot));
                Assert.That(light.transform.localPosition.y,Is.EqualTo(-.103f).Within(.001f));
                Assert.That(light.transform.forward.y,Is.LessThan(-.4f));
                Assert.That(Physics.OverlapSphere(light.transform.position,.01f).Any(c=>!c.isTrigger),Is.False,name+" emitter embedded");
                Assert.That(light.shadows,Is.EqualTo(LightShadows.None));
            }
        }

        static void AssertEnemySurfaces()
        {
            var agents=Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include);
            var watcher=agents.Single(a=>a.name=="TheWatcher");
            var subject=agents.Single(a=>a!=watcher&&a.name.Contains("Subject017"));
            Assert.That(subject.agentTypeID,Is.Not.EqualTo(watcher.agentTypeID));
            var watcherFilter=new NavMeshQueryFilter{agentTypeID=watcher.agentTypeID,areaMask=watcher.areaMask};
            var subjectFilter=new NavMeshQueryFilter{agentTypeID=subject.agentTypeID,areaMask=subject.areaMask};
            var floor2=new Vector3(5,4,0);
            var floor3=new Vector3(5,8,0);
            Assert.That(NavMesh.SamplePosition(floor2,out _,.75f,watcherFilter),Is.True);
            Assert.That(NavMesh.SamplePosition(floor3,out _,.75f,watcherFilter),Is.False);
            Assert.That(NavMesh.SamplePosition(floor3,out _,.75f,subjectFilter),Is.True);
            Assert.That(NavMesh.SamplePosition(floor2,out _,.75f,subjectFilter),Is.False);
        }

        [UnityTest,Timeout(200000)]
        public IEnumerator NativeWalkSprintAllFlightsAndGeneratorRetry()
        {
            Directory.CreateDirectory(Logs);
            bool previousRun=Application.runInBackground;
            var input=InputSystem.settings;
            var background=input.backgroundBehavior;
            var routing=typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode");
            var originalRouting=routing?.GetValue(input);
            try
            {
                Application.runInBackground=true;
                EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
                input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                if(routing!=null)routing.SetValue(input,Enum.Parse(routing.PropertyType,"AllDeviceInputAlwaysGoesToGameView"));
                keys=InputSystem.AddDevice<Keyboard>();
                Time.timeScale=1;
                yield return SceneManager.LoadSceneAsync("HospitalLevel");
                yield return null;
                AssertFixtures();
                AssertEnemySurfaces();
                CheckPower("InitialOFF",false);
                fps=Find<FirstPersonController>();
                cc=fps.GetComponent<CharacterController>();
                var inv=fps.GetComponent<PlayerInventory>();
                var flash=fps.GetComponent<FlashlightController>();
                Assert.That(flash.TryToggle(),Is.False);
                foreach(string name in new[]{"Pickup_FlashlightPickup_101","Pickup_Fuse01_103","Pickup_Fuse02_104"})
                    Assert.That(GameObject.Find(name).GetComponent<PickupItem>().TryInteract(inv),Is.True,name);
                var fuse=Find<FuseBoxController>();
                Assert.That(fuse.TryInstall("fuse_01",inv),Is.True);
                Assert.That(fuse.TryInstall("fuse_02",inv),Is.True);
                Assert.That(Find<GeneratorController>().TryInteract(inv),Is.True);
                CheckPower("GeneratorON",true);
                foreach(string name in new[]{"StairPowerGate_West","StairPowerGate_East"})
                    Assert.That(GameObject.Find(name).GetComponent<DoorController>().TryInteract(inv),Is.True);
                fps.SetGameplayInputEnabled(false);
                yield return Approach(new Vector3(-23,0,0));
                yield return Approach(new Vector3(1,0,0));
                yield return Approach(new Vector3(1,0,-3.6f));
                fps.SetGameplayInputEnabled(true);
                typeof(FirstPersonController).GetMethod("CaptureCursor",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(fps,null);
                yield return null;
                Assert.That(flash.TryToggle(),Is.True);
                Assert.That(flash.IsOn,Is.True);
                foreach(bool sprint in new[]{false,true})
                {
                    yield return Up(0,sprint);
                    yield return Move(new Vector3(1,4,-3.2f),sprint,"floor2 transfer west");
                    yield return Up(4,sprint);
                    yield return Down(4,sprint);
                    yield return Move(new Vector3(5,4,-3.2f),sprint,"floor2 transfer east");
                    yield return Down(0,sprint);
                }
                Assert.That(flash.TryToggle(),Is.True);
                Assert.That(flash.IsOn,Is.False);
                var over=Find<WatcherGameOverView>();
                Assert.That(over.TryPresentCaught(GameOverCause.Watcher),Is.True);
                var handle=SceneManager.GetActiveScene().handle;
                over.RetryFromBeginning();
                float end=Time.realtimeSinceStartup+12;
                while(SceneManager.GetActiveScene().handle==handle&&Time.realtimeSinceStartup<end)yield return null;
                yield return null;
                Assert.That(SceneManager.GetActiveScene().handle,Is.Not.EqualTo(handle));
                CheckPower("RetryOFF",false);
                Assert.That(Find<FlashlightController>().IsOn,Is.False);
            }
            finally
            {
                if(keys!=null)InputSystem.RemoveDevice(keys);
                input.backgroundBehavior=background;
                if(routing!=null)routing.SetValue(input,originalRouting);
                Application.runInBackground=previousRun;
                Time.timeScale=1;
                File.WriteAllLines(Logs+"Traversal.txt",rows);
            }
        }
    }
}
#endif
