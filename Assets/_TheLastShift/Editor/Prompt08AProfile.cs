using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Unity.Profiling;
using TheLastShift.UI;
using TheLastShift.AI;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.Progression;
namespace TheLastShift.Editor
{
 // Explicit Editor QA only: pose/pickup setup is isolated, not a critical-route claim.
 public static class Prompt08AProfile
 {
  const string R="Assets/_TheLastShift/",D=R+"Documentation/Validation/Prompt08A/";
  static readonly string[] Names={"A_Menu","B_Reception","C_Corridor_Off","C_Corridor_On","D_Engineering_Power","E_Operating_Active","F_Patrol","G_Chase","H_Inventory","H_Inspect","I_Cinematic","I_Credits"};
  static ProfilerRecorder main,render,gc,memory,canvas;
  static int stage,frame,age,chaseWait;static string label;static AsyncOperation load;static bool setup,oldBackground;static byte[] calibration;static long calibrationPeak;
  static GameObject player;static WatcherAI ai;static WatcherContactAnimator contact;static PlayerInventory inventory;static UIStateManager ui;static AudioSource[] sources;
  static List<double> delta,cpus,renders,gcs,poses,draws;static List<string> summary;static System.Text.StringBuilder raw;
  public static bool Running {get;private set;}
  public static string Run(string name)
  {
   if(Running||!EditorApplication.isPlaying)return "BLOCKED: Play Mode required, one probe at a time";
   label=name;Directory.CreateDirectory(D);Running=true;stage=0;age=0;frame=-1;setup=false;load=SceneManager.LoadSceneAsync(R+"Scenes/MainMenu.unity");
   main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);render=ProfilerRecorder.StartNew(ProfilerCategory.Render,"CPU Render Thread Frame Time",1);gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory",1);canvas=ProfilerRecorder.StartNew(new ProfilerCategory("UI Render"),"Canvas.BuildBatch",1);
   oldBackground=Application.runInBackground;Application.runInBackground=true;TheLastShift.Editor.Prompt07B2QA.SetResolution(1920,1080);
   summary=new List<string>();raw=new System.Text.StringBuilder("scenario,frame,wallDeltaMs,mainThreadMs,renderThreadMs,gcBytes,totalUsedBytes,poseCpuMs,draws,playingSources,canvasBuildNs\n");
   summary.Add("Editor1920x1080; scene load/setup and15warmupframes excluded;60samples/scenario. Editor/MCP/SceneView/probe overhead included; not standalone FPS.\nCPU="+SystemInfo.processorType+" GPU="+SystemInfo.graphicsDeviceName+" RAMMB="+SystemInfo.systemMemorySize);
   summary.Add("Recorder validity main="+main.Valid+" render="+render.Valid+" gc="+gc.Valid+" memory="+memory.Valid+" canvas="+canvas.Valid+"; zero render/GPU unavailable, not measured zero workload.");
   EditorApplication.update+=Tick;return "Profiling scheduled:12isolated scenarios";
  }
  static void Place(Vector3 pos){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=pos;cc.enabled=true;var camera=Camera.main;if(camera!=null){camera.transform.localPosition=new Vector3(0,1.7f,0);camera.transform.localRotation=Quaternion.identity;}Physics.SyncTransforms();}
  static void Bind(){player=GameObject.Find("Player");inventory=player.GetComponent<PlayerInventory>();player.GetComponent<TheLastShift.Player.FirstPersonController>().SetGameplayInputEnabled(false);ui=UnityEngine.Object.FindAnyObjectByType<UIStateManager>();ai=UnityEngine.Object.FindAnyObjectByType<WatcherAI>();contact=UnityEngine.Object.FindAnyObjectByType<WatcherContactAnimator>();sources=UnityEngine.Object.FindObjectsByType<AudioSource>();}
  static void Pickup(string name){var p=GameObject.Find(name);if(p!=null)p.GetComponent<PickupItem>().TryInteract(inventory);}
  static void Setup()
  {
   delta=new List<double>();cpus=new List<double>();renders=new List<double>();gcs=new List<double>();poses=new List<double>();draws=new List<double>();
   if(stage==1)Bind();if(stage<2)return;
   if(stage==2){Place(new Vector3(-6,0,0));player.transform.rotation=Quaternion.Euler(0,90,0);}
   if(stage==3){Pickup("Pickup_FlashlightPickup_101");player.GetComponent<TheLastShift.Player.FlashlightController>().TryToggle();}
   if(stage==4){Pickup("Pickup_Fuse01_103");Pickup("Pickup_Fuse02_104");var f=UnityEngine.Object.FindAnyObjectByType<FuseBoxController>();f.TryInstall("fuse_01",inventory);f.TryInstall("fuse_02",inventory);GameObject.Find("Generator_104_Interaction").GetComponent<GeneratorController>().TryInteract(inventory);Place(new Vector3(19,0,6.7f));}
   if(stage==5){ai.TryActivate();var cam=Camera.main;cam.transform.position=new Vector3(-5.5f,5.6f,3);cam.transform.LookAt(new Vector3(-7,5.1f,6));}
   if(stage==6)Place(new Vector3(-23,0,-4));
   if(stage==7){chaseWait=0;var agent=ai.GetComponent<UnityEngine.AI.NavMeshAgent>();agent.Warp(new Vector3(-9,4.013f,0));ai.transform.rotation=Quaternion.Euler(0,90,0);Place(new Vector3(-3,4.03f,0));}
   if(stage==8){Place(new Vector3(-23,0,-4));ui.TryOpenInventory();}
   if(stage==9){ui.CloseOverlay();ui.TryOpenInspect(AssetDatabase.LoadAssetAtPath<TheLastShift.Inspect.DocumentDefinition>(R+"Settings/Documents/patient_echo_017.asset"));}
   if(stage==10){ui.CloseOverlay();Pickup("Pickup_EscapeKey_205");Place(new Vector3(-23.6f,0,-.8f));GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inventory);}
   if(stage==11){var s=UnityEngine.Object.FindAnyObjectByType<LevelCompletionView>().Sequence;s.SkipToCredits();}
  }
  static double Mean(List<double> xs)=>xs.Count==0?0:xs.Average();
  static double P95(List<double> xs){var a=xs.OrderBy(x=>x).ToArray();return a.Length==0?0:a[(int)Math.Ceiling(a.Length*.95)-1];}
  static void Tick()
  {
   EditorApplication.QueuePlayerLoopUpdate();if(frame==Time.frameCount)return;frame=Time.frameCount;
   try
   {
    if(!EditorApplication.isPlaying)throw new Exception("Play stopped");if(load!=null){if(!load.isDone)return;load=null;}
    if(stage==1&&!setup&&SceneManager.GetActiveScene().name!="HospitalLevel"){load=SceneManager.LoadSceneAsync(R+"Scenes/HospitalLevel.unity");return;}
    if(!setup){Setup();setup=true;age=0;return;}
    if(stage==5||stage==6){Camera.main.transform.position=ai.transform.position+new Vector3(3,1.6f,-3);Camera.main.transform.LookAt(ai.transform.position+Vector3.up*1.1f);} if(stage==7&&ai.State!=WatcherState.Caught){Place(ai.transform.position+Vector3.right*5+Vector3.up*.02f);Camera.main.transform.LookAt(ai.transform.position+Vector3.up*1.1f);if(ai.State!=WatcherState.Chase){if(chaseWait++>600)throw new Exception("Chase not reached");age=0;return;}}
    if(stage==10){var v=UnityEngine.Object.FindAnyObjectByType<LevelCompletionView>();if(!v.IsCompleted)return;if(v.Sequence.Elapsed<14)v.Sequence.Advance(14-v.Sequence.Elapsed);}
    age++;if(age==3){calibration=new byte[65536];calibration[0]=1;}if(age>3&&age<9&&gc.Valid)calibrationPeak=Math.Max(calibrationPeak,gc.LastValue);
    if(age<=15)return;double dt=Time.unscaledDeltaTime*1000,m=main.Valid?main.LastValue/1e6:0,r=render.Valid?render.LastValue/1e6:0,g=gc.Valid?gc.LastValue:0,pose=contact!=null&&contact.IsInitialized?contact.LastCpuMilliseconds:0;int active=0;if(sources!=null)foreach(var s in sources)if(s!=null&&s.isPlaying)active++;
    delta.Add(dt);cpus.Add(m);renders.Add(r);gcs.Add(g);poses.Add(pose);draws.Add(UnityStats.drawCalls);
    raw.AppendLine(Names[stage]+","+age+","+dt+","+m+","+r+","+g+","+(memory.Valid?memory.LastValue:0)+","+pose+","+UnityStats.drawCalls+","+active+","+(canvas.Valid?canvas.LastValue:0));
    if(age<75)return;summary.Add(Names[stage]+" n="+delta.Count+" meanFrameMs="+Mean(delta)+" p95FrameMs="+P95(delta)+" meanMainMs="+Mean(cpus)+" meanRenderMs="+Mean(renders)+" meanGCBytes="+Mean(gcs)+" meanPoseMs="+Mean(poses)+" meanDrawCalls="+Mean(draws)+" AI="+(ai!=null?ai.State.ToString():"NA"));
    stage++;setup=false;if(stage==Names.Length){summary.Add("GC recorder known64KiB warmup allocation peak="+calibrationPeak+" calibrationPassed="+(calibrationPeak>=65536)+" (Editor-wide, probe allocations included)");Finish();}
   }catch(Exception e){summary.Add("FAIL "+e);Finish();}
  }
  static void Finish(){EditorApplication.update-=Tick;main.Dispose();render.Dispose();gc.Dispose();memory.Dispose();canvas.Dispose();calibration=null;Application.runInBackground=oldBackground;File.WriteAllText(D+label+"_Samples.csv",raw.ToString());File.WriteAllLines(D+label+"_Summary.txt",summary.ToArray());Running=false;}
 }
}


