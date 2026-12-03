using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Navigation;

namespace TheLastShift.Tests
{
    public sealed class Subject017Navigation10C2BTests
    {
        Scene scene;Transform[] all;
        // Query one authoritative saved scene. An overlapping preview duplicates NavMeshData and makes path queries ambiguous.
        [SetUp]public void Open(){scene=EditorSceneManager.OpenScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity",OpenSceneMode.Single);all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();}
        [TearDown]public void Close(){}
        [Test]public void SeparateAgentAndDataHaveFloor3OnlyCompleteRoomAndCorridorPaths()
        {
            var owner=all.Single(t=>t.name=="Subject017Navigation_Floor03_QA");var surface=owner.GetComponents<Component>().Single(c=>c.GetType().Name=="NavMeshSurface");var so=new SerializedObject(surface);int id=so.FindProperty("m_AgentTypeID").intValue;var data=so.FindProperty("m_NavMeshData").objectReferenceValue;Assert.That(AssetDatabase.GetAssetPath(data),Is.EqualTo("Assets/_TheLastShift/Settings/Navigation/Subject017Floor03.asset"));Assert.That(id,Is.Not.EqualTo(-1372625422));var settings=NavMesh.GetSettingsByID(id);Assert.That(settings.agentRadius,Is.EqualTo(.65f));Assert.That(settings.agentHeight,Is.EqualTo(1.55f));
            var filter=new NavMeshQueryFilter{agentTypeID=id,areaMask=NavMesh.AllAreas};var points=new[]{new Vector3(-6.25f,8,3.8f),new Vector3(2.5f,8,5.5f),new Vector3(10.5f,8,9),new Vector3(-5,8,-4.1f),new Vector3(0,8,-.5f),new Vector3(7,8,-.5f)};
            foreach(var a in points)foreach(var b in points){if(a==b)continue;NavMeshHit x,y;Assert.That(NavMesh.SamplePosition(a,out x,.45f,filter),Is.True,"start "+a);Assert.That(NavMesh.SamplePosition(b,out y,.45f,filter),Is.True,"end "+b);var p=new NavMeshPath();Assert.That(NavMesh.CalculatePath(x.position,y.position,filter,p)&&p.status==NavMeshPathStatus.PathComplete,Is.True,a+" -> "+b+" "+p.status);}
            foreach(var p in new[]{new Vector3(5,4,-3),new Vector3(5,7.2f,-6),new Vector3(5,8,-3.5f)}){NavMeshHit h;Assert.That(NavMesh.SamplePosition(p,out h,.25f,filter),Is.False,"Floor2/stairs must not be owned by this data");}
        }
        [Test]public void SavedQAVariantIsInactiveAndKeepsOriginalCharacterAndGameplayOwners()
        {
            var motor=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(x=>x!=null);Assert.That(motor.gameObject.activeSelf,Is.False,"QA actor must stay inactive");Assert.That(motor.transform.position,Is.EqualTo(new Vector3(10.5f,8.3f,9)));var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab");Assert.That(motor.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh,Is.SameAs(original.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh));foreach(var t in motor.GetComponentsInChildren<Transform>(true))Assert.That(t.localScale,Is.EqualTo(Vector3.one));Assert.That(motor.GetComponent<Animator>().applyRootMotion,Is.False);Assert.That(motor.Agent.autoTraverseOffMeshLink,Is.False);
            var watcher=all.Single(t=>t.name=="TheWatcher").GetComponent<NavMeshAgent>();Assert.That(watcher.agentTypeID,Is.EqualTo(-1372625422));Assert.That(watcher.radius,Is.EqualTo(.32f));Assert.That(watcher.height,Is.EqualTo(2.1f));var watchSurface=all.Single(t=>t.name=="WatcherNavigation_Floor02").GetComponents<Component>().Single(c=>c.GetType().Name=="NavMeshSurface");Assert.That(AssetDatabase.GetAssetPath(new SerializedObject(watchSurface).FindProperty("m_NavMeshData").objectReferenceValue),Is.EqualTo("Assets/_TheLastShift/Settings/Navigation/WatcherFloor02.asset"));
            Assert.That(all.Single(t=>t.name=="Subject017RevealPoint_303").GetComponents<Component>().Length,Is.EqualTo(1));Assert.That(all.SelectMany(t=>t.GetComponents<AudioListener>()).Count(),Is.EqualTo(1));Assert.That(all.SelectMany(t=>t.GetComponents<Light>()).Count(),Is.EqualTo(33));Assert.That(all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)),Is.Zero);
        }
    }
}
