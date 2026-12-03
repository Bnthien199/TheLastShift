using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using TheLastShift.Navigation;

namespace TheLastShift.EditorTools
{
    public static class Subject017NavigationAuthoring10C2B
    {
        public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2B_LITE/";
        public const string Data="Assets/_TheLastShift/Settings/Navigation/Subject017Floor03.asset";
        public const string Owner="Subject017Navigation_Floor03_QA";
        public const string Prefab="Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab";
        public static string InstallInactiveQA()
        {
            var s=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||s.isDirty)throw new Exception("Clean EditMode required");var owner=GameObject.Find(Owner);if(owner==null)throw new Exception("Bake and connectivity gate first");
            var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab"));actor.name="Subject017_Floor3_QA";actor.SetActive(false);
            var agent=actor.AddComponent<NavMeshAgent>();agent.agentTypeID=owner.GetComponent<NavMeshSurface>().agentTypeID;agent.radius=.65f;agent.height=1.55f;agent.baseOffset=0;agent.updateRotation=false;agent.autoTraverseOffMeshLink=false;agent.autoRepath=false;agent.stoppingDistance=.003f;agent.obstacleAvoidanceType=ObstacleAvoidanceType.NoObstacleAvoidance;
            actor.AddComponent<Subject017Floor3Motor>();PrefabUtility.SaveAsPrefabAsset(actor,Prefab);UnityEngine.Object.DestroyImmediate(actor);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab),s);instance.transform.SetParent(owner.transform,false);instance.transform.position=GameObject.Find("Subject017RevealPoint_303").transform.position;instance.transform.rotation=Quaternion.Euler(0,180,0);instance.SetActive(false);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);return "QA prefab variant and inactive scene instance saved; no automatic activation";
        }
        public static string Build()
        {
            var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.isDirty||!scene.path.EndsWith("HospitalLevel.unity"))throw new Exception("Clean HospitalLevel in EditMode required");
            if(GameObject.Find(Owner)!=null)throw new Exception("Existing setup: inspect instead of overwriting");
            Directory.CreateDirectory(E);int id=-1;for(int i=0;i<NavMesh.GetSettingsCount();i++){var s=NavMesh.GetSettingsByIndex(i);if(NavMesh.GetSettingsNameFromID(s.agentTypeID)=="Subject 017 Floor 3")id=s.agentTypeID;}
            if(id==-1){id=NavMesh.CreateSettings().agentTypeID;var settings=new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("NavMeshProjectSettings"));var agents=settings.FindProperty("m_Settings");for(int i=0;i<agents.arraySize;i++){var a=agents.GetArrayElementAtIndex(i);if(a.FindPropertyRelative("agentTypeID").intValue!=id)continue;a.FindPropertyRelative("agentRadius").floatValue=.65f;a.FindPropertyRelative("agentHeight").floatValue=1.55f;a.FindPropertyRelative("agentSlope").floatValue=0;a.FindPropertyRelative("agentClimb").floatValue=.05f;a.FindPropertyRelative("minRegionArea").floatValue=.1f;settings.FindProperty("m_SettingNames").GetArrayElementAtIndex(i).stringValue="Subject 017 Floor 3";}settings.ApplyModifiedPropertiesWithoutUndo();}
            var root=new GameObject(Owner);var surface=root.AddComponent<NavMeshSurface>();surface.agentTypeID=id;surface.collectObjects=CollectObjects.Volume;surface.center=new Vector3(3,8.8f,3);surface.size=new Vector3(24,2.1f,20);surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.03f;surface.overrideTileSize=true;surface.tileSize=256;surface.minRegionArea=.1f;surface.ignoreNavMeshAgent=true;
            var block=new GameObject("Subject017Only_BlockStairDescent");block.transform.SetParent(root.transform,false);var volume=block.AddComponent<NavMeshModifierVolume>();volume.center=new Vector3(3,8,-8.75f);volume.size=new Vector3(8,4,12.5f);volume.area=1;var serialized=new SerializedObject(volume);var affected=serialized.FindProperty("m_AffectedAgents");affected.arraySize=1;affected.GetArrayElementAtIndex(0).intValue=id;serialized.ApplyModifiedPropertiesWithoutUndo();
            surface.BuildNavMesh();if(surface.navMeshData==null)throw new Exception("No NavMeshData generated");AssetDatabase.CreateAsset(surface.navMeshData,Data);surface.AddData();
            var filter=new NavMeshQueryFilter{agentTypeID=id,areaMask=NavMesh.AllAreas};var points=new[]{new Vector3(-6.25f,8,3.8f),new Vector3(2.5f,8,5.5f),new Vector3(10.5f,8,9),new Vector3(-5,8,-4.1f),new Vector3(0,8,-.5f),new Vector3(7,8,-.5f)};var hits=new Vector3[points.Length];var rows=new List<string>();bool pass=true;
            for(int i=0;i<points.Length;i++){NavMeshHit hit;bool ok=NavMesh.SamplePosition(points[i],out hit,.45f,filter)&&Mathf.Abs(hit.position.y-8)<.15f;pass&=ok;hits[i]=hit.position;rows.Add("sample "+i+" "+ok+" "+hit.position);}
            for(int i=0;i<hits.Length;i++)for(int j=0;j<hits.Length;j++)if(i!=j){var path=new NavMeshPath();bool ok=NavMesh.CalculatePath(hits[i],hits[j],filter,path)&&path.status==NavMeshPathStatus.PathComplete;pass&=ok;rows.Add(i+" -> "+j+": "+path.status+" corners="+path.corners.Length);}
            NavMeshHit forbidden;bool lower=NavMesh.SamplePosition(new Vector3(5,4,-3.25f),out forbidden,.4f,filter)||NavMesh.SamplePosition(new Vector3(5,7.2f,-6),out forbidden,.3f,filter);pass&=!lower;
            rows.Add("Floor2/descent sample forbidden="+lower);rows.Add("agentTypeID="+id+" radius=.65 height=1.55 climb=.05 slope=0 voxel=.03; core width=1.202m, not full limb reach");File.WriteAllLines(E+"Connectivity.txt",rows);
            if(!pass){surface.RemoveData();UnityEngine.Object.DestroyImmediate(root);throw new Exception("CONNECTIVITY BLOCKED. Details: "+E+"Connectivity.txt");}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "CONNECTIVITY PASS: 30 complete directed paths, six room/corridor nodes; dedicated type="+id+"; separate data="+Data+"; no descent";
        }
    }
}
