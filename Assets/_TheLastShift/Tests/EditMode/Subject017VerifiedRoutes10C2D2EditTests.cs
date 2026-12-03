#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using TheLastShift.Navigation;
namespace TheLastShift.Tests{
public sealed class Subject017VerifiedRoutes10C2D2EditTests{
[Test]public void SavedWaypointsRoundTripAndCertificateMatchesCurrentScene(){
Assert.That(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,Is.False);EditorSceneManager.OpenScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
var text=File.ReadAllText("Assets/_TheLastShift/Resources/Subject017VerifiedRoutes.json");var data=JsonUtility.FromJson<Subject017VerifiedRoutes.Library>(text);var copy=JsonUtility.FromJson<Subject017VerifiedRoutes.Library>(JsonUtility.ToJson(data));
Assert.That(data.entries.Length,Is.EqualTo(11));Assert.That(Subject017VerifiedRoutes.Equal(data.geometry,Subject017VerifiedRoutes.CaptureGeometry()),Is.True);
foreach(var e in copy.entries)Assert.That(e.points,Is.Not.Null.And.Not.Empty);Assert.That(copy.entries.Sum(e=>e.points.Length),Is.EqualTo(data.entries.Sum(e=>e.points.Length)));
}
[Test]public void SavedRoutesAreUnmodifiedOriginalPlannerResults(){
Assert.That(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,Is.False);EditorSceneManager.OpenScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
var actor=Resources.FindObjectsOfTypeAll<Subject017Floor3Motor>().Single(m=>m.gameObject.scene.path=="Assets/_TheLastShift/Scenes/HospitalLevel.unity");var data=JsonUtility.FromJson<Subject017VerifiedRoutes.Library>(File.ReadAllText("Assets/_TheLastShift/Resources/Subject017VerifiedRoutes.json"));
Assert.That(data.profile,Is.EqualTo(Subject017VerifiedRoutes.ProfileToken(actor.ClearanceProfile)));Assert.That(data.agentType,Is.EqualTo(actor.GetComponent<NavMeshAgent>().agentTypeID));var world=new Subject017ProxyWorld(actor.ClearanceProfile);
foreach(var e in data.entries){var planner=new Subject017PosePlanner(world,data.agentType,e.origin,e.yaw,e.goal,e.heading,e.zone,true);for(int i=0;i<100000&&!planner.Finished;i++)planner.Step(1);Assert.That(planner.Failure,Is.Null);Assert.That(planner.Finished,Is.True);Assert.That(planner.Route.Count,Is.EqualTo(e.points.Length));for(int i=0;i<e.points.Length;i++){Assert.That(planner.Route[i].position,Is.EqualTo(e.points[i].position));Assert.That(planner.Route[i].yaw,Is.EqualTo(e.points[i].yaw));}}
}
}}
#endif
