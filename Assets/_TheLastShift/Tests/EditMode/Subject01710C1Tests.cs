using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace TheLastShift.Tests
{
    public sealed class Subject01710C1Tests
    {
        const string A = "Assets/_TheLastShift/Art/Subject017/";
        const string P = "Assets/_TheLastShift/Prefabs/Characters/Subject017.prefab";
        Scene preview; GameObject actor; SkinnedMeshRenderer skin;
        [SetUp] public void Open()
        {
            preview = EditorSceneManager.NewPreviewScene(); actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(P)); SceneManager.MoveGameObjectToScene(actor, preview); actor.GetComponent<Animator>().enabled = false; skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
        }
        [TearDown] public void Close() { EditorSceneManager.ClosePreviewScene(preview); }
        AnimationClip Clip(string state) { return AssetDatabase.LoadAssetAtPath<AnimationClip>(A + "Animations/" + state + ".anim"); }
        Transform Bone(string name) { return skin.bones.Single(t => t.name == name); }
        [Test] public void ImportedModelHasRealUvNormalizedWeightsAndCompletePositiveScaleRig()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(A + "Source/LesserCyclops_DM913/scene.gltf"); Assert.That(source, Is.Not.Null);
            var mesh = skin.sharedMesh; Assert.That(mesh.vertexCount, Is.EqualTo(source.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertexCount)); Assert.That(mesh.triangles.Length / 3, Is.EqualTo(18164)); Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.boneWeights.Length, Is.EqualTo(mesh.vertexCount)); Assert.That(mesh.bindposes.Length, Is.EqualTo(skin.bones.Length));
            foreach (var w in mesh.boneWeights) Assert.That(w.weight0 + w.weight1 + w.weight2 + w.weight3, Is.EqualTo(1).Within(.0001));
            foreach (var t in actor.GetComponentsInChildren<Transform>()) Assert.That(t.localScale, Is.EqualTo(Vector3.one), t.name);
            foreach (var name in new[] { "Pelvis_49", "Spine1_20", "Neck1_38", "Head_30", "Shoulder.L_28", "UpperArm.L_24", "Elbow.L_23", "Hand.L_90", "UpperArm.R_42", "Elbow.R_41", "Hand.R_69", "Thigh.L_9", "Knee.L_8", "Foot.L_93", "Thigh.R_2", "Knee.R_1", "Foot.R_96" }) Assert.That(Bone(name), Is.Not.Null);
        }
        [Test] public void PrefabIsIndependentGenericPresentationWithNoGameplayOwners()
        {
            var animator = actor.GetComponent<Animator>(); Assert.That(animator.avatar.isValid && !animator.avatar.isHuman, Is.True); Assert.That(animator.applyRootMotion, Is.False);
            Assert.That(actor.GetComponentsInChildren<Component>().All(c => c is Transform || c is Animator || c is SkinnedMeshRenderer), Is.True);
            Assert.That(skin.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit")); Assert.That(skin.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null); Assert.That(skin.sharedMaterial.GetTexture("_BumpMap"), Is.Not.Null); Assert.That(skin.sharedMaterial.GetTexture("_MetallicGlossMap"), Is.Not.Null);
            Assert.That(AssetImporter.GetAtPath(A + "Source/LesserCyclops_DM913/textures/Cyclops2_Material_normal.png"), Is.TypeOf<TextureImporter>());
            var n = (TextureImporter)AssetImporter.GetAtPath(A + "Source/LesserCyclops_DM913/textures/Cyclops2_Material_normal.png"); Assert.That(n.textureType, Is.EqualTo(TextureImporterType.NormalMap));
        }
        [TestCase("Idle")][TestCase("Crawl")][TestCase("FastCrawl")][TestCase("Investigate")][TestCase("Reveal")][TestCase("Attack")]
        public void EveryStateDeformsFiniteSkinWithoutDetachedSegmentsOrGroundPenetration(string state)
        {
            var clip = Clip(state); Assert.That(clip, Is.Not.Null); Assert.That(AnimationUtility.GetCurveBindings(clip).Length, Is.GreaterThan(100));
            var mesh = new Mesh(); var bounds = new Bounds(); float motion = 0; Vector3 last = Vector3.zero;
            var links = new[] { new[] { "UpperArm.L_24", "Elbow.L_23" }, new[] { "Elbow.L_23", "Hand.L_90" }, new[] { "UpperArm.R_42", "Elbow.R_41" }, new[] { "Elbow.R_41", "Hand.R_69" }, new[] { "Thigh.L_9", "Knee.L_8" }, new[] { "Knee.L_8", "Foot.L_93" }, new[] { "Thigh.R_2", "Knee.R_1" }, new[] { "Knee.R_1", "Foot.R_96" } };
            clip.SampleAnimation(actor, 0); var lengths = links.Select(l => Vector3.Distance(Bone(l[0]).position, Bone(l[1]).position)).ToArray();
            try
            {
                for (int i = 0; i <= 24; i++)
                {
                    clip.SampleAnimation(actor, clip.length * i / 24); skin.BakeMesh(mesh, true); bounds = mesh.bounds;
                    foreach (var p in mesh.vertices) Assert.That(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.sqrMagnitude), Is.False, state);
                    Assert.That(bounds.min.y, Is.GreaterThan(-.025f), state + " penetrates preview ground"); Assert.That(bounds.size.magnitude, Is.LessThan(6), state + " exploded skin");
                    for (int j = 0; j < links.Length; j++) Assert.That(Vector3.Distance(Bone(links[j][0]).position, Bone(links[j][1]).position), Is.EqualTo(lengths[j]).Within(.004), state + " detached segment");
                    var head = Bone("Head_30").position; if (i > 0) motion += Vector3.Distance(last, head); last = head;
                }
                Assert.That(motion, Is.GreaterThan(.015f), "Root-only/static skeletal animation");
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }
        [TestCase("Idle")][TestCase("Crawl")][TestCase("FastCrawl")][TestCase("Investigate")]
        public void LoopBoundariesHaveNoPoseSnap(string state)
        {
            var clip = Clip(state); clip.SampleAnimation(actor, 0); var pos = skin.bones.Select(b => b.position).ToArray(); var rot = skin.bones.Select(b => b.rotation).ToArray();
            clip.SampleAnimation(actor, clip.length); for (int i = 0; i < pos.Length; i++) { Assert.That(Vector3.Distance(skin.bones[i].position, pos[i]), Is.LessThan(.002f), skin.bones[i].name); Assert.That(Quaternion.Angle(skin.bones[i].rotation, rot[i]), Is.LessThan(.2f), skin.bones[i].name); }
        }
        [TestCase("Crawl", .48f)][TestCase("FastCrawl", .72f)]
        public void StanceContactsStayPlantedAtTheDocumentedPreviewTravel(string state, float travel)
        {
            var clip = Clip(state); float speed = travel / clip.length;
            foreach (var name in new[] { "Hand.L_90", "Foot.R_96" })
            {
                Vector3? first = null; for (int i = 1; i <= 5; i++) { float t = clip.length * (.08f + i * .08f); clip.SampleAnimation(actor, t); var point = Bone(name).position + Vector3.forward * speed * t; if (first == null) first = point; else Assert.That(Vector3.Distance(first.Value, point), Is.LessThan(.003), name + " slides during stance"); }
            }
        }
        [Test] public void HospitalContainsOneDormantSubject017AndTheRevealMarkerIsUntouched()
        {
            var s = EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
            try { var all = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray(); Assert.That(all.Single(t => t.name == "Subject017RevealPoint_303").position, Is.EqualTo(new Vector3(10.5f, 8.3f, 9))); Assert.That(all.Single(t => t.name == "Subject017RevealPoint_303").GetComponents<Component>().Length, Is.EqualTo(1)); var encounter = all.SelectMany(t => t.GetComponents<TheLastShift.AI.Subject017Encounter>()).Single();
                var skin = all.SelectMany(t => t.GetComponents<SkinnedMeshRenderer>()).Single();
                Assert.That(encounter.Motor, Is.Not.Null);
                Assert.That(skin.transform.IsChildOf(encounter.Motor.transform), Is.True);
                Assert.That(encounter.Motor.gameObject.activeSelf, Is.False);
                Assert.That(encounter.State, Is.EqualTo(TheLastShift.AI.Subject017State.Dormant)); }
            finally { EditorSceneManager.ClosePreviewScene(s); }
        }
    }
}
