using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Navigation;

namespace TheLastShift.EditorTools
{
    public static class Subject017SteeringAuthoring10C2C1
    {
        const string A="Assets/_TheLastShift/Art/Subject017/",E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2C1/";
        sealed class Cell{public Vector3 min=Vector3.one*999,max=Vector3.one*-999;public void Include(Vector3 a,Vector3 b){min=Vector3.Min(min,a);max=Vector3.Max(max,b);}}
        static int poseCount;
        static AnimationClip Clip(string name){return AssetDatabase.LoadAssetAtPath<AnimationClip>(A+(name.EndsWith("_Doorway")?"Doorway10C2A/":"Animations/")+name+".anim");}
        static Subject017ProxyBox[] Shapes(GameObject actor,string[] names,bool blends)
        {
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();var cells=new Dictionary<int,Cell>();var transforms=actor.GetComponentsInChildren<Transform>();
            Action accumulate=()=>{
                skin.BakeMesh(mesh,true);var v=mesh.vertices;var tri=mesh.triangles;poseCount++;
                for(int i=0;i<v.Length;i++)v[i]=actor.transform.InverseTransformPoint(skin.transform.TransformPoint(v[i]));
                for(int t=0;t<tri.Length;t+=3)
                {
                    var lo=Vector3.Min(v[tri[t]],Vector3.Min(v[tri[t+1]],v[tri[t+2]]));var hi=Vector3.Max(v[tri[t]],Vector3.Max(v[tri[t+1]],v[tri[t+2]]));
                    int y0=Mathf.FloorToInt(lo.y/.15f),y1=Mathf.FloorToInt(hi.y/.15f),z0=Mathf.FloorToInt((lo.z+.85f)/.10f),z1=Mathf.FloorToInt((hi.z+.85f)/.10f);
                    for(int y=y0;y<=y1;y++)for(int z=z0;z<=z1;z++){int key=(y+10)*100+z;Cell cell;if(!cells.TryGetValue(key,out cell)){cell=new Cell();cells.Add(key,cell);}cell.Include(new Vector3(lo.x,Mathf.Max(lo.y,y*.15f),Mathf.Max(lo.z,z*.10f-.85f)),new Vector3(hi.x,Mathf.Min(hi.y,(y+1)*.15f),Mathf.Min(hi.z,(z+1)*.10f-.85f)));}
                }
            };
            try
            {
                foreach(string name in names){var clip=Clip(name);for(int frame=0;frame<240;frame++){clip.SampleAnimation(actor,clip.length*frame/240);accumulate();}}
                if(blends)for(int i=0;i<names.Length;i++)for(int j=i+1;j<names.Length;j++)
                {
                    var from=Clip(names[i]);var to=Clip(names[j]);
                    for(int frame=0;frame<96;frame++)
                    {
                        from.SampleAnimation(actor,from.length*frame/96);var positions=transforms.Select(t=>t.localPosition).ToArray();var rotations=transforms.Select(t=>t.localRotation).ToArray();
                        to.SampleAnimation(actor,to.length*frame/96);var endPositions=transforms.Select(t=>t.localPosition).ToArray();var endRotations=transforms.Select(t=>t.localRotation).ToArray();
                        for(int blend=1;blend<8;blend++){float weight=blend/8f;for(int k=0;k<transforms.Length;k++){transforms[k].localPosition=Vector3.Lerp(positions[k],endPositions[k],weight);transforms[k].localRotation=Quaternion.Slerp(rotations[k],endRotations[k],weight);}accumulate();}
                    }
                }
            }finally{UnityEngine.Object.DestroyImmediate(mesh);}
            return cells.OrderBy(k=>k.Key).Select(k=>{var a=k.Value.min-new Vector3(.015f,.005f,.015f);var b=k.Value.max+new Vector3(.015f,.005f,.015f);return new Subject017ProxyBox{center=(a+b)*.5f,half=(b-a)*.5f};}).ToArray();
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("Clean EditMode required");Directory.CreateDirectory(E);Directory.CreateDirectory(A+"Steering10C2C1");AssetDatabase.Refresh();string controllerPath=A+"Steering10C2C1/Subject017_Steering.controller";
            if(AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)==null)AssetDatabase.CopyAsset(A+"Doorway10C2A/Subject017_Doorway.controller",controllerPath);
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);if(!controller.parameters.Any(p=>p.name=="SubjectGaitPhase"))controller.AddParameter("SubjectGaitPhase",AnimatorControllerParameterType.Float);
            foreach(var state in controller.layers[0].stateMachine.states)if(state.state.name.Contains("Crawl")){state.state.timeParameter="SubjectGaitPhase";state.state.timeParameterActive=true;EditorUtility.SetDirty(state.state);}EditorUtility.SetDirty(controller);
            string dataPath="Assets/_TheLastShift/Settings/Navigation/Subject017Clearance10C2C1.asset";var profile=AssetDatabase.LoadAssetAtPath<Subject017ClearanceProfile>(dataPath);if(profile==null){profile=ScriptableObject.CreateInstance<Subject017ClearanceProfile>();AssetDatabase.CreateAsset(profile,dataPath);}
            var scene=EditorSceneManager.NewPreviewScene();try
            {
                var actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab"));SceneManager.MoveGameObjectToScene(actor,scene);actor.GetComponent<Animator>().enabled=false;
                poseCount=0;profile.normal=Shapes(actor,new[]{"Idle","Crawl","FastCrawl","Crawl_Doorway","FastCrawl_Doorway"},true);profile.narrow=Shapes(actor,new[]{"Crawl_Doorway","FastCrawl_Doorway"},true);profile.sourceMesh=actor.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;profile.phaseController=controller;profile.sampledPoses=poseCount;EditorUtility.SetDirty(profile);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
            string prefab="Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab";var contents=PrefabUtility.LoadPrefabContents(prefab);try{contents.GetComponent<Subject017Floor3Motor>().SetProfile(profile);contents.GetComponent<Animator>().runtimeAnimatorController=controller;PrefabUtility.SaveAsPrefabAsset(contents,prefab);}finally{PrefabUtility.UnloadPrefabContents(contents);}
            AssetDatabase.SaveAssets();var result="Profile baked from "+poseCount+" sampled poses including joint-space blends, all triangles covered by Y/Z cells, 15 mm horizontal margin. normal="+profile.normal.Length+" narrow="+profile.narrow.Length+". Shared original clips; signed distance phase supports forward/reverse without negative Animator.speed.";File.WriteAllText(E+"ProfileBuild.txt",result);return result;
        }
    }
}
