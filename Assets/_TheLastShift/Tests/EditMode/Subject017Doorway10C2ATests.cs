using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Presentation;

namespace TheLastShift.Tests
{
    public sealed class Subject017Doorway10C2ATests
    {
        const string A="Assets/_TheLastShift/Art/Subject017/";
        Scene scene; GameObject actor; SkinnedMeshRenderer skin;
        [SetUp] public void Open(){scene=EditorSceneManager.NewPreviewScene();actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab"));SceneManager.MoveGameObjectToScene(actor,scene);actor.GetComponent<Animator>().enabled=false;skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();}
        [TearDown] public void Close(){EditorSceneManager.ClosePreviewScene(scene);}
        Transform Bone(string n){return skin.bones.Single(b=>b.name==n);}
        AnimationClip Clip(string n,bool doorway){return AssetDatabase.LoadAssetAtPath<AnimationClip>(A+(doorway?"Doorway10C2A/":"Animations/")+n+(doorway?"_Doorway":"")+".anim");}
        [Test] public void VariantSharesOriginalSkinMaterialsAvatarAndUnitScaleWithoutGameplayOwners()
        {
            var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017.prefab");
            Assert.That(PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab")),Is.EqualTo(PrefabAssetType.Variant));
            Assert.That(skin.sharedMesh,Is.SameAs(original.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh));Assert.That(skin.sharedMaterials,Is.EqualTo(original.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials));
            Assert.That(actor.GetComponent<Animator>().avatar,Is.SameAs(original.GetComponent<Animator>().avatar));Assert.That(actor.GetComponent<Animator>().applyRootMotion,Is.False);
            foreach(var t in actor.GetComponentsInChildren<Transform>())Assert.That(t.localScale,Is.EqualTo(Vector3.one),t.name);
            Assert.That(actor.GetComponentsInChildren<Component>().All(c=>c is Transform||c is Animator||c is SkinnedMeshRenderer||c is Subject017DoorwayAnimator),Is.True);
        }
        [TestCase("Crawl")][TestCase("FastCrawl")]
        public void CorrectedClipsPreservePlantedContactsSegmentLengthsAndLoopWithoutFreezing(string name)
        {
            var source=Clip(name,false);var target=Clip(name,true);Assert.That(target,Is.Not.SameAs(source));Assert.That(target.length,Is.EqualTo(source.length).Within(.00001));Assert.That(AnimationUtility.GetAnimationClipSettings(target).loopTime,Is.True);
            string[] contacts={"Hand.L_90","Hand.R_69","Foot.L_93","Foot.R_96"};
            string[][] links={new[]{"UpperArm.L_24","Elbow.L_23"},new[]{"Elbow.L_23","Hand.L_90"},new[]{"UpperArm.R_42","Elbow.R_41"},new[]{"Elbow.R_41","Hand.R_69"},new[]{"Thigh.L_9","Knee.L_8"},new[]{"Knee.L_8","Foot.L_93"},new[]{"Thigh.R_2","Knee.R_1"},new[]{"Knee.R_1","Foot.R_96"}};
            Vector3 last=Vector3.zero;float elbowTravel=0;
            for(int i=0;i<=156;i++)
            {
                float time=source.length*i/156;source.SampleAnimation(actor,time);var points=contacts.Select(n=>Bone(n).position).ToArray();var rotations=contacts.Select(n=>Bone(n).rotation).ToArray();var lengths=links.Select(l=>Vector3.Distance(Bone(l[0]).position,Bone(l[1]).position)).ToArray();
                target.SampleAnimation(actor,time);
                for(int j=0;j<contacts.Length;j++){float duty=name=="FastCrawl"?.62f:.7f,p=Mathf.Repeat(time/source.length+j*.5f,1),u=Mathf.Clamp01((p-duty)/(1-duty));var expected=points[j]+(j<2?Vector3.right*((j==0?1:-1)*.025f*Mathf.Pow(Mathf.Sin(Mathf.PI*u),2)):Vector3.zero);Assert.That(Vector3.Distance(expected,Bone(contacts[j]).position),Is.LessThan(.0015),contacts[j]);Assert.That(Quaternion.Angle(rotations[j],Bone(contacts[j]).rotation),Is.LessThan(.2f),contacts[j]);}
                for(int j=0;j<links.Length;j++)Assert.That(Vector3.Distance(Bone(links[j][0]).position,Bone(links[j][1]).position),Is.EqualTo(lengths[j]).Within(.002),links[j][0]);
                var elbow=Bone("Elbow.L_23").position;if(i>0)elbowTravel+=Vector3.Distance(last,elbow);last=elbow;
            }
            Assert.That(elbowTravel,Is.GreaterThan(.25),"Elbow animation was frozen");
            target.SampleAnimation(actor,0);var positions=skin.bones.Select(b=>b.position).ToArray();target.SampleAnimation(actor,target.length);for(int i=0;i<positions.Length;i++)Assert.That(Vector3.Distance(positions[i],skin.bones[i].position),Is.LessThan(.002));
        }
        [TestCase("Crawl",.48f)][TestCase("FastCrawl",.72f)]
        public void DenseSkinnedEnvelopeHasPositiveClearanceAtFiveDegreeYawAndPlantedStance(string name,float travel)
        {
            var clip=Clip(name,true);var mesh=new Mesh();float minX=float.PositiveInfinity,maxX=float.NegativeInfinity;
            try
            {
                for(int i=0;i<240;i++)
                {
                    clip.SampleAnimation(actor,clip.length*i/240);skin.BakeMesh(mesh,true);
                    foreach(var v in mesh.vertices)
                    {
                        Assert.That(float.IsNaN(v.sqrMagnitude)||float.IsInfinity(v.sqrMagnitude),Is.False);Assert.That(v.y,Is.GreaterThan(-.005f));
                        minX=Mathf.Min(minX,v.x);maxX=Mathf.Max(maxX,v.x);
                        foreach(float yaw in new[]{-5f,5f}){float x=v.x*Mathf.Cos(yaw*Mathf.Deg2Rad)+v.z*Mathf.Sin(yaw*Mathf.Deg2Rad);Assert.That(Mathf.Abs(x),Is.LessThan(1.07f),"Swept yaw envelope lacks 30 mm reserve");}
                    }
                }
                Assert.That(maxX-minX,Is.LessThan(2.1f));
                foreach(string n in new[]{"Hand.L_90","Foot.R_96"}){Vector3? first=null;for(int i=1;i<=5;i++){float t=clip.length*(.08f+i*.08f);clip.SampleAnimation(actor,t);var p=Bone(n).position+Vector3.forward*travel/clip.length*t;if(first==null)first=p;else Assert.That(Vector3.Distance(first.Value,p),Is.LessThan(.003),n+" stance slides");}}
            }finally{UnityEngine.Object.DestroyImmediate(mesh);}
        }
        [Test] public void SelectorRejectsLateRegistrationAndNeverMovesTheRoot()
        {
            var control=actor.GetComponent<Subject017DoorwayAnimator>();actor.transform.position=new Vector3(0,0,-2);var pos=actor.transform.position;
            Assert.That(control.TryPrepareDoorway(Vector3.zero,Vector3.forward),Is.False);Assert.That(control.TryPrepareDoorway(Vector3.zero,Vector3.zero),Is.False);
            actor.transform.position=new Vector3(0,0,-2.75f);Assert.That(control.TryPrepareDoorway(Vector3.zero,Vector3.forward),Is.True);Assert.That(actor.transform.position,Is.EqualTo(new Vector3(0,0,-2.75f)));control.ResetPresentation();Assert.That(control.HasDoorwayContext,Is.False);
        }
    }
}
