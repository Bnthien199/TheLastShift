using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.AI;
namespace TheLastShift.Tests
{
 public sealed class WatcherPresentation07ATests
 {
  Scene scene;Transform[] all;WatcherVisualAnimator visual;WatcherAI actor;MeshFilter body;
  const string Source="Assets/_TheLastShift/Art/Prompt06B/Meshes/WatcherPresentation.asset";
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();visual=all.SelectMany(t=>t.GetComponents<WatcherVisualAnimator>()).Single();actor=all.SelectMany(t=>t.GetComponents<WatcherAI>()).Single();body=actor.transform.Find("VisualRoot/Body").GetComponent<MeshFilter>();Assert.That(visual.Initialize(),Is.True);}
  [TearDown]public void Close(){EditorSceneManager.ClosePreviewScene(scene);}
  void Tick(WatcherState s,float speed,int frames=30){for(int i=0;i<frames;i++)visual.TickPresentation(1f/30f,s,speed);}
  [Test]public void InitializesOneCachedRuntimeMeshWithoutChangingTheAuthoredAsset()
  {Assert.That(body.sharedMesh.vertexCount,Is.EqualTo(12097));Assert.That(body.sharedMesh,Is.Not.SameAs(AssetDatabase.LoadAssetAtPath<Mesh>(Source)));Assert.That(File.ReadAllBytes(Source),Is.EqualTo(File.ReadAllBytes("Assets/_TheLastShift/Documentation/Validation/Prompt07A/Backup/WatcherPresentation.asset.txt")));Assert.That(visual.Initialize(),Is.True);}
  [TestCase(WatcherState.Dormant)][TestCase(WatcherState.Patrol)][TestCase(WatcherState.Alert)][TestCase(WatcherState.Chase)][TestCase(WatcherState.Search)][TestCase(WatcherState.Caught)]
  public void StateMappingDoesNotMutateAuthoritativeAI(WatcherState state)
  {visual.ApplyState(state);Assert.That(visual.CurrentState,Is.EqualTo(state));Assert.That(actor.State,Is.EqualTo(WatcherState.Dormant));}
  [Test]public void RootAgentAndDetectionOriginNeverFollowVisualDeformation()
  {var root=actor.transform;var p=root.position;var q=root.rotation;var agent=root.GetComponent<NavMeshAgent>();float speed=agent.speed,radius=agent.radius;var origin=root.Find("DetectionOrigin");var op=origin.localPosition;var oq=origin.localRotation;Tick(WatcherState.Chase,3.8f);Assert.That(root.position,Is.EqualTo(p));Assert.That(root.rotation,Is.EqualTo(q));Assert.That(origin.localPosition,Is.EqualTo(op));Assert.That(origin.localRotation,Is.EqualTo(oq));Assert.That(agent.speed,Is.EqualTo(speed));Assert.That(agent.radius,Is.EqualTo(radius));Assert.That(root.GetComponentsInChildren<Collider>(true),Is.Empty);}
  [Test]public void DormantHasNoWalkCycleEvenWithAStaleVelocity()
  {var before=body.sharedMesh.vertices[11000];Tick(WatcherState.Dormant,3.8f);Assert.That(visual.CyclePhase,Is.Zero);Assert.That(visual.FootfallCount,Is.Zero);Assert.That(Vector3.Distance(before,body.sharedMesh.vertices[11000]),Is.LessThan(.0001f));}
  [Test]public void PatrolActuallyChangesBothArmAndLegVertices()
  {var before=body.sharedMesh.vertices;Tick(WatcherState.Patrol,1.4f);var after=body.sharedMesh.vertices;Assert.That(Vector3.Distance(before[6500],after[6500]),Is.GreaterThan(.02f));Assert.That(Vector3.Distance(before[11000],after[11000]),Is.GreaterThan(.02f));Assert.That(visual.FootfallCount,Is.GreaterThan(0));}
  [Test]public void ChaseCadenceIsFasterThanPatrolAtActualSpeeds()
  {Tick(WatcherState.Patrol,1.4f,60);int patrol=visual.FootfallCount;visual.ResetMotion();Tick(WatcherState.Chase,3.8f,60);Assert.That(visual.FootfallCount,Is.GreaterThan(patrol*1.5f));}
  [Test]public void ChaseToSearchDoesNotSnapTheLimbPose()
  {Tick(WatcherState.Chase,3.8f,28);var before=body.sharedMesh.vertices[6500];visual.TickPresentation(.001f,WatcherState.Search,1.6f);Assert.That(Vector3.Distance(before,body.sharedMesh.vertices[6500]),Is.LessThan(.025f));}
  [Test]public void StationaryWatcherNeverEmitsFootsteps()
  {Tick(WatcherState.Patrol,0);Tick(WatcherState.Chase,0);Assert.That(visual.FootfallCount,Is.Zero);Assert.That(visual.CyclePhase,Is.Zero);}
  [Test]public void AlertReactionAndSearchScanAreDistinctWithoutWalking()
  {visual.TickPresentation(.05f,WatcherState.Alert,0,25);var alert=body.sharedMesh.vertices[4000];Tick(WatcherState.Search,0,45);var search=body.sharedMesh.vertices[4000];Assert.That(Vector3.Distance(alert,search),Is.GreaterThan(.01f));Assert.That(visual.FootfallCount,Is.Zero);Assert.That(visual.CurrentState,Is.EqualTo(WatcherState.Search));}
  [Test]public void CaughtReachesVisuallyWithoutMovingRootOrEmittingSteps()
  {var before=body.sharedMesh.vertices[6500];var root=actor.transform.position;Tick(WatcherState.Caught,3.8f,15);Assert.That(Vector3.Distance(before,body.sharedMesh.vertices[6500]),Is.GreaterThan(.2f));Assert.That(actor.transform.position,Is.EqualTo(root));Assert.That(visual.FootfallCount,Is.Zero);Assert.That(actor.State,Is.EqualTo(WatcherState.Dormant));}
  [Test]public void FeetRemainAboveTheBindFloorThroughAllGaitPhases()
  {for(int i=0;i<40;i++){visual.TickPresentation(.05f,WatcherState.Chase,3.8f);Assert.That(body.sharedMesh.vertices.Skip(10233).Min(v=>v.y),Is.GreaterThanOrEqualTo(.014f));}}
  [Test]public void ResetRestoresBindPoseAndSessionCounters()
  {Tick(WatcherState.Chase,3.8f);visual.ResetMotion();Assert.That(visual.PoseFrames,Is.Zero);Assert.That(visual.FootfallCount,Is.Zero);Assert.That(visual.CyclePhase,Is.Zero);Assert.That(body.sharedMesh.vertices,Is.EqualTo(AssetDatabase.LoadAssetAtPath<Mesh>(Source).vertices));}
  [Test]public void OptionalMovementAudioIsNullSafeAndHasOneOwner()
  {var audio=all.SelectMany(t=>t.GetComponents<WatcherAudioController>()).Single();Assert.That(audio.TryPlayFootstep(10),Is.False);foreach(WatcherState state in System.Enum.GetValues(typeof(WatcherState)))Assert.DoesNotThrow(()=>audio.ApplyVisualState(state));Assert.That(audio.PlayedFootsteps,Is.Zero);Assert.That(all.SelectMany(t=>t.GetComponents<AudioListener>()).Count(),Is.EqualTo(1));Assert.That(all.SelectMany(t=>t.GetComponents<AudioSource>()).Count(),Is.EqualTo(16));}
 }
}
