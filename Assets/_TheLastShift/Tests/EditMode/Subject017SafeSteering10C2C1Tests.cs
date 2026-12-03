using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.Navigation;

namespace TheLastShift.Tests
{
    public sealed class Subject017SafeSteering10C2C1Tests
    {
        [Test] public void SweptProxyRejectsTheRecordedHeadWallCollisionPose()
        {
            EditorSceneManager.OpenScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity",OpenSceneMode.Single);
            var profile=AssetDatabase.LoadAssetAtPath<Subject017ClearanceProfile>("Assets/_TheLastShift/Settings/Navigation/Subject017Clearance10C2C1.asset");
            Assert.That(profile,Is.Not.Null);
            var world=new Subject017ProxyWorld(profile);
            Assert.That(world.Clear(new Vector3(2.8093646f,8.0050001f,-1.2497282f),260.770111f,true),Is.False,
                "The proven Head_30 / vertex5032 collision must be rejected before moving or rotating into it.");
        }
    }
}
