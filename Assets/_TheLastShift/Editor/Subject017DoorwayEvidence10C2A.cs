using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace TheLastShift.EditorTools
{
    public static class Subject017DoorwayEvidence10C2A
    {
        public static string Poses()
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/Subject017Preview.unity");
            try
            {
                var roots=scene.GetRootGameObjects();foreach(var sk in roots.SelectMany(r=>r.GetComponentsInChildren<SkinnedMeshRenderer>()))sk.enabled=false;
                var cam=roots.SelectMany(r=>r.GetComponentsInChildren<Camera>()).First();cam.scene=scene;cam.enabled=false;cam.transform.SetPositionAndRotation(new Vector3(0,2.35f,5.0f),Quaternion.LookRotation(new Vector3(0,.65f,.55f)-new Vector3(0,2.35f,5.0f)));cam.fieldOfView=43;
                var actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Subject017DoorwayAuthoring10C2A.P));SceneManager.MoveGameObjectToScene(actor,scene);actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);actor.GetComponent<Animator>().enabled=false;
                foreach(string name in new[]{"Crawl","FastCrawl"})foreach(bool doorway in new[]{false,true})
                {
                    string path="Assets/_TheLastShift/Art/Subject017/"+(doorway?"Doorway10C2A/":"Animations/")+name+(doorway?"_Doorway":"")+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);clip.SampleAnimation(actor,clip.length*.625f);
                    var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();skin.BakeMesh(mesh,true);var pose=new GameObject("SampledPose_NotMotionEvidence");SceneManager.MoveGameObjectToScene(pose,scene);pose.AddComponent<MeshFilter>().sharedMesh=mesh;pose.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;skin.enabled=false;
                    try{Subject017Authoring10C1.Capture(cam,Subject017DoorwayAuthoring10C2A.E+name+(doorway?"_Doorway":"_Original")+"_Pose.png",1920,1080);}finally{skin.enabled=true;UnityEngine.Object.DestroyImmediate(pose);UnityEngine.Object.DestroyImmediate(mesh);}
                }
                return "Four matched native Unity renders in unchanged isolated preview lighting; phase .625; original skin/materials";
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
