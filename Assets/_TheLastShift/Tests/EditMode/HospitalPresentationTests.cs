using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Environment;
using TheLastShift.Progression;
using TheLastShift.AI;
namespace TheLastShift.Tests
{
 public sealed class HospitalPresentationTests
 {
  Scene scene,baseline;Transform[] all,prior;
  const string V="Assets/_TheLastShift/Documentation/Validation/Prompt06B/";
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");baseline=EditorSceneManager.OpenPreviewScene(V+"Backup/HospitalLevel_Pre06B.unity");all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();prior=baseline.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();}
  [TearDown]public void Close(){EditorSceneManager.ClosePreviewScene(scene);EditorSceneManager.ClosePreviewScene(baseline);}
  T[] Find<T>()where T:Component=>all.SelectMany(t=>t.GetComponents<T>()).ToArray();
  HospitalHorrorEvents Events=>Find<HospitalHorrorEvents>().Single();
  static string Path(Transform t)=>t.parent==null?t.name+"["+t.GetSiblingIndex()+"]":Path(t.parent)+"/"+t.name+"["+t.GetSiblingIndex()+"]";
  static void Reveal(HospitalHorrorEvents events)=>typeof(HospitalHorrorEvents).GetMethod("OnWatcher",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(events,new object[]{WatcherState.Patrol});
  [Test]public void ExistingSourcesAndTestsAreUnchanged()
  {foreach(var p in Directory.GetFiles("Assets/_TheLastShift","*.cs",SearchOption.AllDirectories).Where(p=>!p.Contains("Documentation"))){var b=V+"Backup/"+p.Replace('/','_').Replace('\\','_')+".txt";if(p.Replace('\\','/').EndsWith("/Scripts/UI/UIStateManager.cs"))b="Assets/_TheLastShift/Documentation/Validation/Prompt07B1/Approved/UIStateManager.cs.txt";if(new[]{"UIStateManager.cs","HospitalHorrorEvents.cs","EnvironmentAudioController.cs","WatcherAudioController.cs"}.Contains(System.IO.Path.GetFileName(p)))b="Assets/_TheLastShift/Documentation/Validation/Prompt08C1/AcceptedRuntime/"+System.IO.Path.GetFileName(p)+".txt";if(File.Exists(b))Assert.That(File.ReadAllBytes(p),Is.EqualTo(File.ReadAllBytes(b)),p);}}
  static string ColliderKey(Collider collider)
  {
   var type = collider.GetType();
   int index = Array.IndexOf(collider.GetComponents(type), collider);
   return Path(collider.transform) + "/" + type.FullName + "[" + index + "]";
  }
  [Test]public void EveryPreviousColliderKeepsPoseSizeAndActivation()
  {
   var before=prior.SelectMany(t=>t.GetComponents<Collider>()).ToDictionary(ColliderKey);
   var after=Find<Collider>().ToDictionary(ColliderKey);
   Assert.That(after.Keys,Is.EquivalentTo(before.Keys));
   foreach(var key in before.Keys){var a=after[key];var b=before[key];Assert.That(a.enabled,Is.EqualTo(b.enabled),key);Assert.That(Vector3.Distance(a.transform.position,b.transform.position),Is.LessThan(.0001f),key);Assert.That(Quaternion.Angle(a.transform.rotation,b.transform.rotation),Is.LessThan(.001f),key);Assert.That(a.transform.lossyScale,Is.EqualTo(b.transform.lossyScale),key);if(a is BoxCollider ab&&b is BoxCollider bb){Assert.That(ab.size,Is.EqualTo(bb.size),key);Assert.That(ab.center,Is.EqualTo(bb.center),key);}}
  }
  [Test]public void InteractionTransformsAndBoundsArePreserved()
  {
   foreach(var t in prior.Where(t=>t.GetComponents<MonoBehaviour>().Any(b=>b is TheLastShift.Interaction.IInteractable)))
   {var match=all.Single(x=>Path(x)==Path(t));Assert.That(match.position,Is.EqualTo(t.position),t.name);Assert.That(match.rotation,Is.EqualTo(t.rotation),t.name);Assert.That(match.GetComponents<Collider>().Length,Is.EqualTo(t.GetComponents<Collider>().Length));}
  }
  [Test]public void ArtHasNoCollidersRigidbodiesOrAdditionalRendererBudget()
  {
   var art=all.Single(t=>t.name=="EnvironmentArt_06B");Assert.That(art.GetComponentsInChildren<Collider>(),Is.Empty);Assert.That(art.GetComponentsInChildren<Rigidbody>(),Is.Empty);
   Assert.That(Find<Renderer>().Length,Is.EqualTo(705));Assert.That(all.Length,Is.LessThan(1000));Assert.That(art.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.GreaterThan(1000));Assert.That(art.GetComponent<Renderer>().sharedMaterials.Length,Is.EqualTo(7));
  }
  [Test]public void NavMeshAssetIsByteIdenticalAndPatrolRemainsComplete()
  {
   string nav="Assets/_TheLastShift/Settings/Navigation/WatcherFloor02.asset";
   Assert.That(File.ReadAllBytes(nav),Is.EqualTo(File.ReadAllBytes(V+"Backup/"+nav.Replace('/','_')+".txt")));
   var registration=UnityEngine.AI.NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(nav));try {var ai=Find<WatcherAI>().Single();var path=new UnityEngine.AI.NavMeshPath();
   var filter=new UnityEngine.AI.NavMeshQueryFilter{agentTypeID=ai.GetComponent<UnityEngine.AI.NavMeshAgent>().agentTypeID,areaMask=UnityEngine.AI.NavMesh.AllAreas};
   for(int i=0;i<6;i++){Vector3 point;Assert.That(ai.TryGetWaypoint(i,out point),Is.True);Assert.That(UnityEngine.AI.NavMesh.CalculatePath(new Vector3(-7.5f,4.01f,7),point,filter,path),Is.True);Assert.That(path.status,Is.EqualTo(UnityEngine.AI.NavMeshPathStatus.PathComplete));}}finally{registration.Remove();}
  }
  [Test]public void WatcherRootPerceptionAndBodyCollisionRemainSeparate()
  {
   var ai=Find<WatcherAI>().Single();Assert.That(ai.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(ai.transform.Find("DetectionOrigin").localPosition,Is.EqualTo(new Vector3(0,2.02f,.13f)));
   var body=ai.transform.Find("VisualRoot/Body");Assert.That(body.GetComponent<MeshFilter>().sharedMesh.name,Is.EqualTo("WatcherPresentation"));Assert.That(body.GetComponent<Renderer>().sharedMaterial.name,Is.EqualTo("D8_Watcher_AgedFabric"));Assert.That(body.GetComponent<MeshFilter>().sharedMesh.bounds.max.y,Is.InRange(2.1f,2.3f));
  }
  [Test]public void DormantAndLockedAreasDoNotFireEvents()
  {Events.EvaluatePosition(new Vector3(4,5.1f,5));Events.EvaluatePosition(new Vector3(25.5f,5.1f,5));for(int i=0;i<3;i++)Assert.That(Events.HasFired(i),Is.False);}
  [Test]public void RevealRequiresPowerAndRemainsOneShot()
  {Reveal(Events);Assert.That(Events.HasFired(0),Is.False);Find<GameProgressionManager>().Single().SetFlag(GameProgressionManager.PowerRestored);Reveal(Events);Reveal(Events);Assert.That(Events.FireCount(0),Is.EqualTo(1));}
  [Test]public void LabRequiresRevealAndFiresExactlyOnce()
  {Events.EvaluatePosition(new Vector3(4,5.1f,5));Assert.That(Events.HasFired(1),Is.False);Assert.That(Find<GameProgressionManager>().Single().SetFlag(GameProgressionManager.PowerRestored),Is.True);Reveal(Events);Events.EvaluatePosition(new Vector3(4,5.1f,5));Events.EvaluatePosition(new Vector3(4,5.1f,5));Assert.That(Events.FireCount(1),Is.EqualTo(1));}
  [Test]public void IsolationRequiresFlagAndFiresExactlyOnce()
  {var p=new Vector3(25.5f,5.1f,5);Events.EvaluatePosition(p);Assert.That(Events.HasFired(2),Is.False);var manager=Find<GameProgressionManager>().Single();
   ProgressionPuzzleTests.PrepareInvestigation(manager);
   Assert.That(Find<KeypadController>().Single().TrySubmit("1408"),Is.True);
   ProgressionPuzzleTests.PrepareIsolation(manager);
   Assert.That(manager.SetFlag(GameProgressionManager.IsolationUnlocked),Is.True);
   Events.EvaluatePosition(p);Events.EvaluatePosition(p);Assert.That(Events.FireCount(2),Is.EqualTo(1));}
  [Test]public void EventsNeverSetProgressionFlagsOrOpenOverlays()
  {var manager=Find<GameProgressionManager>().Single();Reveal(Events);Events.EvaluatePosition(new Vector3(4,5.1f,5));Assert.That(manager.IsFlagSet(GameProgressionManager.PowerRestored),Is.False);Assert.That(manager.IsFlagSet(GameProgressionManager.KeypadSolved),Is.False);Assert.That(manager.IsFlagSet(GameProgressionManager.IsolationUnlocked),Is.False);Assert.That(Find<TheLastShift.UI.UIStateManager>().Single().State,Is.EqualTo(TheLastShift.UI.UIState.Gameplay));}
  [Test]public void SceneReloadHasNoFiredEvents()
  {Reveal(Events);Events.EvaluatePosition(new Vector3(4,5.1f,5));EditorSceneManager.ClosePreviewScene(scene);scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();for(int i=0;i<3;i++)Assert.That(Events.FireCount(i),Is.Zero);}
  [Test]public void PresentationRestoresTheAuthoritativePoweredLight()
  {var manager=Find<GameProgressionManager>().Single();manager.SetFlag(GameProgressionManager.PowerRestored);Reveal(Events);Events.TickPresentation(.8f);Assert.That(Events.IsCueActive(0),Is.True);Events.TickPresentation(3);Assert.That(Events.IsCueActive(0),Is.False);var c=Find<LightingStateController>().Single();Assert.That(c.IsPowered,Is.True);Assert.That(all.Single(t=>t.name=="FixtureRoom_202_Diffuser").GetComponent<Light>().intensity,Is.EqualTo(5f).Within(.001f));}
  [Test]public void OptionalAudioRemainsNullSafeAndSingleOwnersRemain()
  {Assert.That(Find<AudioListener>().Length,Is.EqualTo(1));Assert.That(Find<UnityEngine.EventSystems.EventSystem>().Length,Is.EqualTo(1));Assert.That(Find<Canvas>().Length,Is.EqualTo(2));Assert.That(Find<EnvironmentAudioController>().Length,Is.EqualTo(1));Assert.That(Find<EnvironmentAudioController>().Single().PlayOptional(null,null),Is.False);Assert.That(Find<Light>().Length,Is.EqualTo(33));}
  [Test]public void SerializedEventReferencesAndSceneScriptsAreValid()
  {Assert.That(all.SelectMany(t=>t.GetComponents<Component>()).Any(c=>c==null),Is.False);var it=new SerializedObject(Events).GetIterator();while(it.Next(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&!it.propertyPath.StartsWith("m_"))Assert.That(it.objectReferenceValue,Is.Not.Null,it.propertyPath);}
 }
}