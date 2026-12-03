using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Presentation;
using Object = UnityEngine.Object;

namespace TheLastShift.EditorTools
{
    public static class Subject017Authoring10C1
    {
        public const string A = "Assets/_TheLastShift/Art/Subject017/";
        public const string E = "Assets/_TheLastShift/Documentation/Validation/Prompt10C1/";
        public const string Source = A + "Source/LesserCyclops_DM913/scene.gltf";
        public const string Prefab = "Assets/_TheLastShift/Prefabs/Characters/Subject017.prefab";
        public const string Preview = "Assets/_TheLastShift/Scenes/Subject017Preview.unity";
        public const float UnitScale = .055f;
        static readonly string[] Names = Subject017PreviewDriver.States;
        static readonly float[] Durations = { 4.8f, 2.6f, 1.35f, 4.8f, 2.8f, 1.45f };
        static readonly string[] Props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
        sealed class Rig
        {
            public GameObject root;
            public Transform[] bones;
            public Vector3[] local, world;
            public Quaternion[] rotation, worldRotation;
            Dictionary<string, int> map;
            public Rig(GameObject g)
            {
                root = g; bones = g.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                local = bones.Select(t => t.localPosition).ToArray(); world = bones.Select(t => t.position).ToArray();
                rotation = bones.Select(t => t.localRotation).ToArray(); worldRotation = bones.Select(t => t.rotation).ToArray();
                map = bones.Select((t, i) => new { t.name, i }).ToDictionary(x => x.name, x => x.i);
            }
            public Transform T(string n) { return bones[map[n]]; }
            public Vector3 P(string n) { return world[map[n]]; }
            public Quaternion Q(string n) { return worldRotation[map[n]]; }
            public void Restore() { for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = local[i]; bones[i].localRotation = rotation[i]; } }
        }
        static void Folders()
        {
            foreach (string p in new[] { A + "Meshes", A + "Materials", A + "Animations", A + "Textures", Path.GetDirectoryName(Prefab), E }) Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
        }
        static T Save<T>(T obj, string path) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(obj, path); return obj; }
            EditorUtility.CopySerialized(obj, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(obj); return old;
        }
        static Material Skin()
        {
            string t = A + "Source/LesserCyclops_DM913/textures/";
            var normal = (TextureImporter)AssetImporter.GetAtPath(t + "Cyclops2_Material_normal.png");
            normal.textureType = TextureImporterType.NormalMap; normal.maxTextureSize = 2048; normal.mipmapEnabled = true; normal.SaveAndReimport();
            string maskPath = A + "Textures/Subject017_MetallicSmoothness.png";
            var mask = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            if (mask == null) throw new Exception("Create non-destructive G=roughness to A=smoothness conversion before Build");
            mask.sRGBTexture = false; mask.maxTextureSize = 2048; mask.mipmapEnabled = true; mask.SaveAndReimport();
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name = "Subject017_PallidSkin";
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "Cyclops2_Material_baseColor.png"));
            m.SetColor("_BaseColor", new Color(.86f, .93f, .90f)); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "Cyclops2_Material_normal.png"));
            m.SetFloat("_BumpScale", .82f); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath)); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .38f); m.SetFloat("_Cull", 2);
            return Save(m, A + "Materials/Subject017_PallidSkin.mat");
        }
        static GameObject CleanModel(Material skin)
        {
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if (original == null) throw new Exception("glTF source did not import");
            var temp = Object.Instantiate(original); temp.transform.localScale = Vector3.one * UnitScale; temp.transform.rotation = Quaternion.Euler(0, 180, 0);
            try
            {
                var src = temp.GetComponentInChildren<SkinnedMeshRenderer>();
                var root = new GameObject("Subject017"); var rigRoot = new GameObject("Rig").transform; rigRoot.SetParent(root.transform, false);
                var remap = new Dictionary<Transform, Transform>();
                foreach (var old in src.bones)
                {
                    var n = new GameObject(old.name).transform;
                    n.SetParent(remap.ContainsKey(old.parent) ? remap[old.parent] : rigRoot, false);
                    n.SetPositionAndRotation(old.position, old.rotation); n.localScale = Vector3.one; remap.Add(old, n);
                }
                // Explicit bind-space skinning avoids BakeMesh's scale ambiguity on the source's reflected armature.
                var mesh = Object.Instantiate(src.sharedMesh); mesh.name = "Subject017_CleanBind";
                var matrices = src.bones.Select((bone, i) => bone.localToWorldMatrix * src.sharedMesh.bindposes[i]).ToArray();
                var vertices = mesh.vertices; var normals = mesh.normals; var tangents = mesh.tangents; var weights = mesh.boneWeights;
                float sign = Mathf.Sign(src.transform.localToWorldMatrix.determinant);
                for (int i = 0; i < vertices.Length; i++)
                {
                    var w = weights[i]; int[] indices = { w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3 }; float[] amounts = { w.weight0, w.weight1, w.weight2, w.weight3 };
                    Vector3 v = Vector3.zero, n = Vector3.zero, t = Vector3.zero;
                    for (int k = 0; k < 4; k++) if (amounts[k] > 0)
                    {
                        var matrix = matrices[indices[k]]; v += matrix.MultiplyPoint3x4(vertices[i]) * amounts[k];
                        n += matrix.MultiplyVector(normals[i]) * amounts[k]; t += matrix.MultiplyVector(new Vector3(tangents[i].x, tangents[i].y, tangents[i].z)) * amounts[k];
                    }
                    vertices[i] = v; normals[i] = n.normalized; t.Normalize(); tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w * sign);
                }
                mesh.vertices = vertices; mesh.normals = normals; mesh.tangents = tangents;
                if (sign < 0) for (int sub = 0; sub < mesh.subMeshCount; sub++) { var indices = mesh.GetTriangles(sub); for (int i = 0; i < indices.Length; i += 3) { int a = indices[i]; indices[i] = indices[i + 1]; indices[i + 1] = a; } mesh.SetTriangles(indices, sub); }
                mesh.boneWeights = src.sharedMesh.boneWeights;
                mesh.bindposes = src.bones.Select(b => remap[b].worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray(); mesh.RecalculateBounds();
                var body = new GameObject("Body"); body.transform.SetParent(root.transform, false); var smr = body.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = Save(mesh, A + "Meshes/Subject017_CleanBind.asset"); smr.bones = src.bones.Select(b => remap[b]).ToArray();
                smr.rootBone = remap[src.bones.First(b => b.name == "RootBone_98")]; smr.sharedMaterial = skin; smr.quality = SkinQuality.Bone4;
                smr.localBounds = new Bounds(new Vector3(0, .95f, .7f), new Vector3(3.5f, 3.2f, 4.5f));
                var avatar = AvatarBuilder.BuildGenericAvatar(root, "RootBone_98"); avatar.name = "Subject017_Generic";
                if (!avatar.isValid || avatar.isHuman) throw new Exception("Generic avatar invalid");
                var animator = root.AddComponent<Animator>(); animator.avatar = Save(avatar, A + "Animations/Subject017_Generic.asset");
                animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                return root;
            }
            finally { Object.DestroyImmediate(temp); }
        }
        static float Ease(float x) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01(x)); }
        static void Limb(Rig r, string upper, string joint, string end, Vector3 target, Vector3 pole, Quaternion handRotation, Quaternion bodyRotation)
        {
            var a = r.T(upper); var b = r.T(joint); var c = r.T(end);
            var pa = a.position; float l1 = Vector3.Distance(r.P(upper), r.P(joint)), l2 = Vector3.Distance(r.P(joint), r.P(end));
            var delta = target - pa; float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(l1 - l2) + .002f, l1 + l2 - .002f); var dir = delta.normalized;
            var bend = Vector3.ProjectOnPlane(pole, dir).normalized; float x = (l1 * l1 - l2 * l2 + d * d) / (2 * d);
            var mid = pa + dir * x + bend * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var endPosition = pa + dir * d;
            var qa = Quaternion.FromToRotation(bodyRotation * (r.P(joint) - r.P(upper)), mid - pa) * bodyRotation * r.Q(upper);
            var qb = Quaternion.FromToRotation(bodyRotation * (r.P(end) - r.P(joint)), endPosition - mid) * bodyRotation * r.Q(joint);
            a.rotation = qa; b.SetPositionAndRotation(mid, qb); c.SetPositionAndRotation(endPosition, handRotation);
        }
        static Quaternion Palm(Rig r, bool left)
        {
            string hand = left ? "Hand.L_90" : "Hand.R_69", index = left ? "IndexFinger1.L_73" : "IndexFinger1.R_52", pinky = left ? "Pinky1.L_85" : "Pinky1.R_64";
            var a = r.P(index) - r.P(hand); var b = r.P(pinky) - r.P(hand); var normal = Vector3.Cross(a, b).normalized; if (normal.y < 0) normal = -normal;
            var forward = Vector3.ProjectOnPlane((a + b).normalized, normal).normalized;
            return Quaternion.LookRotation(Vector3.forward, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(forward, normal)) * r.Q(hand);
        }
        static Vector3 Contact(float phase, float duty, float travel, float lift)
        {
            phase = Mathf.Repeat(phase, 1);
            if (phase < duty) return new Vector3(0, 0, travel * (duty * .5f - phase));
            float u = (phase - duty) / (1 - duty);
            return new Vector3(0, lift * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 2), Mathf.Lerp(-travel * duty * .5f, travel * duty * .5f, Ease(u)));
        }
        static void Pose(Rig r, int state, float seconds)
        {
            r.Restore(); bool moving = state == 1 || state == 2; float duration = Durations[state], u = seconds / duration;
            float breath = Mathf.Sin(u * Mathf.PI * 2);
            float lunge = state == 5 ? Mathf.Sin(Mathf.PI * Ease((u - .08f) / .78f)) : 0;
            float angle = state == 4 ? Mathf.Lerp(42, 28, Ease(u / .68f)) : state == 2 ? 32 : 28;
            angle += (moving ? .65f : .9f) * breath; if (state == 5) angle -= lunge * 8;
            var q = Quaternion.Euler(angle, .7f * breath, -1.8f); var pivot = r.P("Pelvis_49"); var shift = new Vector3(0, .006f * breath, .18f * lunge);
            var pelvis = r.T("Pelvis_49");
            for (int i = 0; i < r.bones.Length; i++) if (r.bones[i] == pelvis || r.bones[i].IsChildOf(pelvis))
                r.bones[i].SetPositionAndRotation(pivot + q * (r.world[i] - pivot) + shift, q * r.worldRotation[i]);
            float yaw = state == 3 ? Mathf.Sin(u * Mathf.PI * 2) * 26 : 3.5f * Mathf.Sin(u * Mathf.PI * 2);
            float raise = state == 3 ? -10 * Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2) : 1.5f * breath;
            var neckPivot = r.T("Neck1_38").position;
            // Preserve the source's segmented bendy-neck rig instead of rotating only the head.
            var neck = r.bones.Where(t => t.name.StartsWith("Neck") || t.name == "Head IK_31" || t.name == "Head_30" || t.name == "jaw_29").ToArray();
            var np = neck.Select(t => t.position).ToArray(); var nq = neck.Select(t => t.rotation).ToArray();
            for (int i = 0; i < neck.Length; i++)
            {
                float fraction = neck[i].name.StartsWith("Neck") ? (neck[i].name[4] - '0') / 4f : 1;
                var turn = Quaternion.Euler(raise * fraction, yaw * fraction, 0);
                neck[i].SetPositionAndRotation(neckPivot + turn * (np[i] - neckPivot), turn * nq[i]);
            }
            float phase = moving ? seconds / duration : 0, duty = state == 2 ? .62f : .70f, travel = state == 2 ? .72f : .48f, lift = state == 2 ? .17f : .11f;
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0; float sign = left ? -1 : 1;
                var h = new Vector3(sign * (left ? .66f : .64f), left ? .20f : .09f, left ? 1.19f : 1.10f);
                var f = new Vector3(sign * .23f, .37f, -.42f);
                if (moving) { h += Contact(phase + side * .5f, duty, travel, lift); f += Contact(phase + (1 - side) * .5f, duty, travel, lift * .7f); }
                if (state == 5 && !left) h += new Vector3(-.12f * lunge, .30f * lunge, .58f * lunge);
                Limb(r, left ? "UpperArm.L_24" : "UpperArm.R_42", left ? "Elbow.L_23" : "Elbow.R_41", left ? "Hand.L_90" : "Hand.R_69", h, new Vector3(sign, .15f, -.6f), Palm(r, left), q);
                Limb(r, left ? "Thigh.L_9" : "Thigh.R_2", left ? "Knee.L_8" : "Knee.R_1", left ? "Foot.L_93" : "Foot.R_96", f, new Vector3(sign * .7f, .16f, .8f), r.Q(left ? "Foot.L_93" : "Foot.R_96"), q);
            }
        }
        static AnimationClip Clip(Rig rig, int state)
        {
            int count = Mathf.CeilToInt(Durations[state] * 30); var samples = new float[rig.bones.Length * 7, count + 1];
            for (int frame = 0; frame <= count; frame++)
            {
                Pose(rig, state, Durations[state] * frame / count);
                for (int bone = 0; bone < rig.bones.Length; bone++)
                {
                    var t = rig.bones[bone]; var p = t.localPosition; var q = t.localRotation;
                    if (frame > 0 && samples[bone * 7 + 3, frame - 1] * q.x + samples[bone * 7 + 4, frame - 1] * q.y + samples[bone * 7 + 5, frame - 1] * q.z + samples[bone * 7 + 6, frame - 1] * q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    float[] values = { p.x, p.y, p.z, q.x, q.y, q.z, q.w }; for (int k = 0; k < 7; k++) samples[bone * 7 + k, frame] = values[k];
                }
            }
            var clip = new AnimationClip { name = Names[state], frameRate = 30 };
            for (int bone = 0; bone < rig.bones.Length; bone++) for (int prop = 0; prop < 7; prop++)
            {
                int row = bone * 7 + prop; bool constant = true;
                for (int f = 1; f <= count; f++) if (Mathf.Abs(samples[row, f] - samples[row, 0]) > .000001f) { constant = false; break; }
                int n = constant ? 2 : count + 1; var keys = new Keyframe[n];
                for (int k = 0; k < n; k++) { int f = constant ? k * count : k; keys[k] = new Keyframe(Durations[state] * f / count, samples[row, f]); }
                var curve = new AnimationCurve(keys); for (int k = 0; k < n; k++) { AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.Linear); }
                clip.SetCurve(AnimationUtility.CalculateTransformPath(rig.bones[bone], rig.root.transform), typeof(Transform), Props[prop], curve);
            }
            clip.EnsureQuaternionContinuity(); var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = state < 4; settings.loopBlend = false; AnimationUtility.SetAnimationClipSettings(clip, settings);
            return Save(clip, A + "Animations/" + Names[state] + ".anim");
        }
        public static string Build()
        {
            if (EditorApplication.isPlaying) throw new Exception("Edit mode only"); Folders();
            var preview = EditorSceneManager.NewPreviewScene(); GameObject root = null;
            try
            {
                root = CleanModel(Skin()); SceneManager.MoveGameObjectToScene(root, preview); var rig = new Rig(root);
                var clips = Enumerable.Range(0, 6).Select(i => Clip(rig, i)).ToArray();
                string path = A + "Animations/Subject017.controller"; var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (controller == null) { controller = AnimatorController.CreateAnimatorControllerAtPath(path); var sm = controller.layers[0].stateMachine; foreach (var clip in clips) { var state = sm.AddState(clip.name); state.motion = clip; state.writeDefaultValues = false; } sm.defaultState = sm.states.Single(s => s.state.name == "Idle").state; }
                else foreach (var state in controller.layers[0].stateMachine.states) state.state.motion = clips.Single(c => c.name == state.state.name);
                root.GetComponent<Animator>().runtimeAnimatorController = controller; rig.Restore(); Pose(rig, 0, 0);
                PrefabUtility.SaveAsPrefabAsset(root, Prefab); AssetDatabase.SaveAssets();
                return "Subject017 prefab, positive-scale Generic rig, URP skin and six baked skeletal clips saved";
            }
            finally { if (root != null) Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(preview); }
        }
        static void Light(Scene s, string name, Color color, float intensity, Vector3 rotation)
        {
            var g = new GameObject(name); SceneManager.MoveGameObjectToScene(g, s); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.color = color; l.intensity = intensity; l.shadows = LightShadows.None; g.transform.eulerAngles = rotation;
        }
        public static void CreatePreview()
        {
            var active = SceneManager.GetActiveScene(); if (active.isDirty) throw new Exception("Preserve unsaved scene before preview");
            if (SceneManager.GetSceneByPath(Preview).isLoaded) throw new Exception("Close Subject017Preview before regenerating it; no scene was overwritten");
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(s);
            try
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.21f, .24f, .27f); RenderSettings.fog = false;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), s);
                Light(s, "Preview_Key", new Color(1, .96f, .90f), 1.9f, new Vector3(38, 195, 0)); Light(s, "Preview_Fill", new Color(.57f, .76f, 1), .95f, new Vector3(25, 65, 0)); Light(s, "Preview_Rim", new Color(.63f, .85f, .8f), 1.2f, new Vector3(30, -45, 0));
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "PreviewGround_Only"; floor.transform.position = new Vector3(0, -.035f, 3); floor.transform.localScale = new Vector3(12, .05f, 16); Object.DestroyImmediate(floor.GetComponent<Collider>());
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.name = "PreviewGround"; mat.SetColor("_BaseColor", new Color(.115f, .14f, .155f)); mat.SetFloat("_Smoothness", .15f); floor.GetComponent<Renderer>().sharedMaterial = Save(mat, A + "Materials/PreviewGround.mat");
                var go = new GameObject("Subject017PreviewCamera"); var camera = go.AddComponent<Camera>(); camera.tag = "MainCamera"; camera.transform.position = new Vector3(-2.8f, 1.4f, 4.4f); camera.transform.LookAt(new Vector3(0, .78f, .65f)); camera.fieldOfView = 42; camera.nearClipPlane = .03f; camera.farClipPlane = 35; camera.backgroundColor = new Color(.045f, .065f, .08f); camera.clearFlags = CameraClearFlags.SolidColor;
                var driver = new GameObject("PreviewControls_NoGameplay").AddComponent<Subject017PreviewDriver>(); driver.actor = model.GetComponent<Animator>(); driver.previewCamera = camera;
                if (!EditorSceneManager.SaveScene(s, Preview)) throw new Exception("Preview scene could not be saved"); AssetDatabase.SaveAssets();
            }
            finally { SceneManager.SetActiveScene(active); EditorSceneManager.CloseScene(s, true); }
        }
        public static void CaptureStills()
        {
            var s = EditorSceneManager.OpenPreviewScene(Preview); var previous = RenderTexture.active;
            try
            {
                var roots = s.GetRootGameObjects(); var model = roots.Single(g => g.name == "Subject017"); var camera = roots.SelectMany(g => g.GetComponentsInChildren<Camera>()).Single(); camera.scene = s;
                var times = new[] { 1.2f, .75f, .40f, 1.2f, 1.4f, .65f };
                for (int i = 0; i < 8; i++)
                {
                    int state = i < 2 ? 0 : i - 2; AssetDatabase.LoadAssetAtPath<AnimationClip>(A + "Animations/" + Names[state] + ".anim").SampleAnimation(model, times[state]);
                    camera.transform.position = i == 0 ? new Vector3(0, 1.0f, 4.9f) : i == 1 ? new Vector3(-4.5f, 1.0f, .8f) : new Vector3(-2.8f, 1.4f, 4.4f); camera.transform.LookAt(new Vector3(0, .73f, .65f));
                    // Preview scenes do not run the PlayerLoop that refreshes GPU skin buffers.
                    // Render Unity's sampled skin result; native SkinnedMeshRenderer playback is validated separately.
                    var smr = model.GetComponentInChildren<SkinnedMeshRenderer>(); var baked = new Mesh(); smr.BakeMesh(baked, true);
                    var pose = new GameObject("SampledSkeletalPose"); SceneManager.MoveGameObjectToScene(pose, s); pose.AddComponent<MeshFilter>().sharedMesh = baked; pose.AddComponent<MeshRenderer>().sharedMaterial = smr.sharedMaterial; smr.enabled = false;
                    try { string name = i == 0 ? "Front" : i == 1 ? "Side" : Names[state]; Capture(camera, E + "Subject017_" + name + ".png", 1920, 1080); }
                    finally { smr.enabled = true; Object.DestroyImmediate(pose); Object.DestroyImmediate(baked); }
                }
            }
            finally { RenderTexture.active = previous; EditorSceneManager.ClosePreviewScene(s); }
        }
        public static void Capture(Camera camera, string path, int w, int h)
        {
            var old = RenderTexture.active; var previousTarget = camera.targetTexture; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try { camera.aspect = (float)w / h; camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG()); }
            finally { camera.targetTexture = previousTarget; RenderTexture.active = old; Object.DestroyImmediate(tex); RenderTexture.ReleaseTemporary(rt); }
        }
    }
}
