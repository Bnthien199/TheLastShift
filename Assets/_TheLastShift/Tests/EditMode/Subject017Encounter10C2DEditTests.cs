using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TheLastShift.AI;
using TheLastShift.Navigation;

namespace TheLastShift.Tests
{
    public sealed class Subject017Encounter10C2DEditTests
    {
        [Test]public void SavedEncounterUsesExistingDormantActorAndSupportedCombatStates()
        {
            EditorSceneManager.OpenScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity",OpenSceneMode.Single);var ai=UnityEngine.Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(ai,Is.Not.Null);Assert.That(ai.GetComponent<BoxCollider>().isTrigger,Is.True);Assert.That(ai.Motor.gameObject.activeSelf,Is.False);Assert.That(ai.Motor.SpeedScale,Is.EqualTo(1));
            Assert.That(Enum.GetNames(typeof(Subject017State)),Is.EqualTo(new[]{"Dormant","Reveal","Patrol","Investigate","Search","Return","Chase","Attack","Recovery","Caught"}));
            var so=new SerializedObject(ai);Assert.That(so.FindProperty("spawnMarker").objectReferenceValue.name,Is.EqualTo("Subject017RevealPoint_303"));Assert.That(so.FindProperty("walkingRadius").floatValue,Is.LessThan(so.FindProperty("sprintingRadius").floatValue));
        }
        [TestCase("Subject017_SpeedQA_1_5",1.5f)][TestCase("Subject017_SpeedQA_2_0",2f)]public void SpeedExperimentIsSeparateVariantWithoutModelAgentOrSourceClipChanges(string name,float scale)
        {
            var p=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/"+name+".prefab");var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab");Assert.That(PrefabUtility.GetPrefabAssetType(p),Is.EqualTo(PrefabAssetType.Variant));Assert.That(p.GetComponent<Subject017Floor3Motor>().SpeedScale,Is.EqualTo(scale));Assert.That(source.GetComponent<Subject017Floor3Motor>().SpeedScale,Is.EqualTo(1));
            Assert.That(p.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh,Is.SameAs(source.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh));foreach(var t in p.GetComponentsInChildren<Transform>(true))Assert.That(t.localScale,Is.EqualTo(Vector3.one));var agent=p.GetComponent<UnityEngine.AI.NavMeshAgent>();Assert.That(agent.radius,Is.EqualTo(.65f));Assert.That(agent.height,Is.EqualTo(1.55f));Assert.That(p.GetComponent<Animator>().runtimeAnimatorController,Is.SameAs(source.GetComponent<Animator>().runtimeAnimatorController));
        }
    }
}
