using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheLastShift.AI;
using TheLastShift.Navigation;
using TheLastShift.UI;

namespace TheLastShift.EditorTools
{
    public static class Subject017EncounterAuthoring10C2D
    {
        public static string Install()
        {
            var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.isDirty||scene.path!="Assets/_TheLastShift/Scenes/HospitalLevel.unity")throw new Exception("Clean HospitalLevel EditMode required");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var motor=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(m=>m!=null);
            if(motor.gameObject.activeSelf)throw new Exception("Saved QA actor must remain inactive until gameplay reveal");
            var marker=all.Single(t=>t.name=="Subject017RevealPoint_303");var player=UnityEngine.Object.FindAnyObjectByType<TheLastShift.Player.FirstPersonController>().GetComponent<CharacterController>();var ui=UnityEngine.Object.FindAnyObjectByType<UIStateManager>();
            var root=scene.GetRootGameObjects().SingleOrDefault(g=>g.name=="Subject017Encounter_Floor03");if(root==null)root=new GameObject("Subject017Encounter_Floor03");root.transform.position=new Vector3(10.5f,8.9f,4.2f);
            var area=root.GetComponent<BoxCollider>();if(area==null)area=root.AddComponent<BoxCollider>();area.isTrigger=true;area.size=new Vector3(3,2.4f,2.4f);area.center=Vector3.zero;
            var noise=root.GetComponent<Subject017PlayerNoise>();if(noise==null)noise=root.AddComponent<Subject017PlayerNoise>();noise.Configure(player,ui);
            var encounter=root.GetComponent<Subject017Encounter>();if(encounter==null)encounter=root.AddComponent<Subject017Encounter>();encounter.Configure(motor,noise,area,marker,ui);EditorUtility.SetDirty(noise);EditorUtility.SetDirty(encounter);
            foreach(float scale in new[]{1.5f,2f})
            {
                string name=scale==1.5f?"Subject017_SpeedQA_1_5":"Subject017_SpeedQA_2_0";string path="Assets/_TheLastShift/Prefabs/Characters/"+name+".prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path)!=null)continue;
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab"));instance.name=name;instance.GetComponent<Subject017Floor3Motor>().ConfigureQASpeedScale(scale);PrefabUtility.SaveAsPrefabAsset(instance,path);UnityEngine.Object.DestroyImmediate(instance);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return "Encounter added; original QA actor/marker preserved. Trigger center=(10.5,8.9,4.2), size=(3,2.4,2.4). Speed QA variants saved separately; production scale stays 1.";
        }
    }
}
