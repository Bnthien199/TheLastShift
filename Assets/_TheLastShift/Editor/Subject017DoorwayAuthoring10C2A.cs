using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Presentation;
using Object=UnityEngine.Object;

namespace TheLastShift.EditorTools
{
    public static class Subject017DoorwayAuthoring10C2A
    {
        public const string A="Assets/_TheLastShift/Art/Subject017/Doorway10C2A/";
        public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2A/";
        public const string P="Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab";
        const string Original="Assets/_TheLastShift/Art/Subject017/Animations/";
        static readonly string[] Props={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
        static void Bend(Transform a,Transform b,Transform c,Vector3 pole,Vector3 offset)
        {
            Vector3 start=a.position,mid=b.position,oldEnd=c.position,end=oldEnd+offset;Quaternion ar=a.rotation,br=b.rotation,cr=c.rotation;
            float l1=Vector3.Distance(start,mid),l2=Vector3.Distance(mid,oldEnd),d=Vector3.Distance(start,end);var axis=(end-start).normalized;
            float x=(l1*l1-l2*l2+d*d)/(2*d);var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            var next=start+axis*x+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-x*x));
            a.rotation=Quaternion.FromToRotation(mid-start,next-start)*ar;
            b.SetPositionAndRotation(next,Quaternion.FromToRotation(oldEnd-mid,end-next)*br);
            c.SetPositionAndRotation(end,cr);
        }
        static void Tuck(GameObject actor,float phase,bool fast)
        {
            var bones=actor.GetComponentInChildren<SkinnedMeshRenderer>().bones.ToDictionary(b=>b.name);
            for(int side=0;side<2;side++)
            {
                bool left=side==0;float sign=left?-1:1;
                float duty=fast?.62f:.70f,p=Mathf.Repeat(phase+side*.5f,1),u=Mathf.Clamp01((p-duty)/(1-duty));
                // Adjust only the airborne hand. Original planted contacts and ankle trajectories remain intact.
                var handOffset=Vector3.right*(-sign*.025f*Mathf.Pow(Mathf.Sin(Mathf.PI*u),2));
                Bend(bones[left?"UpperArm.L_24":"UpperArm.R_42"],bones[left?"Elbow.L_23":"Elbow.R_41"],bones[left?"Hand.L_90":"Hand.R_69"],new Vector3(sign*.30f,.15f,-1),handOffset);
                Bend(bones[left?"Thigh.L_9":"Thigh.R_2"],bones[left?"Knee.L_8":"Knee.R_1"],bones[left?"Foot.L_93":"Foot.R_96"],new Vector3(sign*.45f,.16f,.95f),Vector3.zero);
            }
        }
        static AnimationClip Bake(GameObject actor,string sourceName)
        {
            var source=AssetDatabase.LoadAssetAtPath<AnimationClip>(Original+sourceName+".anim");var bones=actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            int uniform=Mathf.CeilToInt(source.length*120);
            var times=Enumerable.Range(0,uniform+1).Select(i=>source.length*i/uniform).Concat(AnimationUtility.GetCurveBindings(source).SelectMany(b=>AnimationUtility.GetEditorCurve(source,b).keys.Select(k=>k.time))).Distinct().OrderBy(t=>t).ToArray();
            int frames=times.Length-1;var values=new float[bones.Length*7,frames+1];
            for(int f=0;f<=frames;f++)
            {
                source.SampleAnimation(actor,times[f]);Tuck(actor,times[f]/source.length,sourceName=="FastCrawl");
                for(int b=0;b<bones.Length;b++)
                {
                    var t=bones[b];var p=t.localPosition;var q=t.localRotation;
                    if(f>0&&values[b*7+3,f-1]*q.x+values[b*7+4,f-1]*q.y+values[b*7+5,f-1]*q.z+values[b*7+6,f-1]*q.w<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    float[] v={p.x,p.y,p.z,q.x,q.y,q.z,q.w};for(int k=0;k<7;k++)values[b*7+k,f]=v[k];
                }
            }
            var clip=new AnimationClip{name=sourceName+"_Doorway",frameRate=120};
            for(int b=0;b<bones.Length;b++)for(int k=0;k<7;k++)
            {
                int row=b*7+k;bool constant=true;for(int f=1;f<=frames;f++)if(Mathf.Abs(values[row,f]-values[row,0])>.000001f){constant=false;break;}
                int count=constant?2:frames+1;var keys=new Keyframe[count];for(int f=0;f<count;f++){int i=constant?f*frames:f;keys[f]=new Keyframe(times[i],values[row,i]);}
                var curve=new AnimationCurve(keys);for(int f=0;f<count;f++){AnimationUtility.SetKeyLeftTangentMode(curve,f,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,f,AnimationUtility.TangentMode.Linear);}
                clip.SetCurve(AnimationUtility.CalculateTransformPath(bones[b],actor.transform),typeof(Transform),Props[k],curve);
            }
            clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path=A+clip.name+".anim";var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(old==null)AssetDatabase.CreateAsset(clip,path);else{EditorUtility.CopySerialized(clip,old);Object.DestroyImmediate(clip);clip=old;EditorUtility.SetDirty(clip);}return clip;
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new Exception("Edit mode required");Directory.CreateDirectory(A);Directory.CreateDirectory(E);AssetDatabase.Refresh();
            var scene=EditorSceneManager.NewPreviewScene();GameObject actor=null;
            try
            {
                actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Subject017Authoring10C1.Prefab),scene);actor.GetComponent<Animator>().enabled=false;
                var clips=new[]{Bake(actor,"Crawl"),Bake(actor,"FastCrawl")};
                string path=A+"Subject017_Doorway.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if(controller==null)
                {
                    controller=AnimatorController.CreateAnimatorControllerAtPath(path);var sm=controller.layers[0].stateMachine;
                    foreach(string name in new[]{"Idle","Crawl","FastCrawl","Investigate","Reveal","Attack"}){var state=sm.AddState(name);state.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(Original+name+".anim");state.writeDefaultValues=false;}
                    foreach(var clip in clips){var state=sm.AddState(clip.name);state.motion=clip;state.writeDefaultValues=false;}sm.defaultState=sm.states.Single(s=>s.state.name=="Idle").state;
                }
                else foreach(var state in controller.layers[0].stateMachine.states.Where(s=>s.state.name.EndsWith("_Doorway")))state.state.motion=clips.Single(c=>c.name==state.state.name);
                AssetDatabase.LoadAssetAtPath<AnimationClip>(Original+"Idle.anim").SampleAnimation(actor,0);
                var animator=actor.GetComponent<Animator>();animator.enabled=true;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                actor.AddComponent<Subject017DoorwayAnimator>();actor.name="Subject017_Doorway";PrefabUtility.SaveAsPrefabAsset(actor,P);AssetDatabase.SaveAssets();
                return "Two separate 120 Hz plus source-knot skeletal clips, phase-preserving selector, independent controller and prefab variant saved";
            }
            finally{if(actor!=null)Object.DestroyImmediate(actor);EditorSceneManager.ClosePreviewScene(scene);}
        }
        public static string ExportSamples()
        {
            var s=EditorSceneManager.NewPreviewScene();try
            {
                var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(P));SceneManager.MoveGameObjectToScene(g,s);g.GetComponent<Animator>().enabled=false;var r=g.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();
                using(var file=new BinaryWriter(File.Create(E+"DoorwaySkinSamples.bin")))foreach(string name in new[]{"Crawl_Doorway","FastCrawl_Doorway"})
                {var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(A+name+".anim");for(int i=0;i<96;i++){clip.SampleAnimation(g,clip.length*i/96f);r.BakeMesh(mesh,true);foreach(var v in mesh.vertices){file.Write(v.x);file.Write(v.y);file.Write(v.z);}}}
                Object.DestroyImmediate(mesh);return "Exported 192 actual skinned poses, original vertex order and geometry";
            }finally{EditorSceneManager.ClosePreviewScene(s);}
        }
    }
}
