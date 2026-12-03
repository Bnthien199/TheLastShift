#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    // Deliberately a clearance diagnostic, not a gameplay enemy or a navigation PASS test.
    public sealed class Subject017Clearance10C2PlayTests
    {
        const string E = "Assets/_TheLastShift/Documentation/Validation/Prompt10C2/";
        GameObject probe, photo; Mesh skin; int oldRate; bool oldBackground;
        [Serializable] sealed class Evidence
        {
            public string result, clip, movementAuthority, collider, primaryBone, originalScale;
            public float startPhase, lateralBias, normalizedTime, movedMetres, penetrationMetres;
            public int frame, vertex, verticesInside;
            public float[] root, point;
            public bool navPass;
        }
        [UnitySetUp] public IEnumerator Open()
        {
            oldRate = Time.captureFramerate; oldBackground = Application.runInBackground;
            Time.timeScale = 1; Time.captureFramerate = 60; Application.runInBackground = true;
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity"); yield return null;
            Directory.CreateDirectory(E); UnityEngine.Object.FindAnyObjectByType<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored); yield return null;
            probe = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017.prefab")); probe.name = "10C2_ClearanceProbe_NOT_Gameplay";
            skin = new Mesh();
        }
        [UnityTearDown] public IEnumerator Close()
        {
            if (photo != null) UnityEngine.Object.Destroy(photo); if (probe != null) UnityEngine.Object.Destroy(probe); if (skin != null) UnityEngine.Object.Destroy(skin);
            Time.captureFramerate = oldRate; Application.runInBackground = oldBackground; Time.timeScale = 1; yield return null;
        }
        [UnityTest] public IEnumerator CenteredCrawlReproducesDoor302SkinCollision() { yield return MoveProbe("Crawl", 0, 0); }
        [UnityTest] public IEnumerator BiasedFastCrawlStillCollidesAtDoor302() { yield return MoveProbe("FastCrawl", .09f, .625f); }
        IEnumerator MoveProbe(string clip, float bias, float phase)
        {
            var animator = probe.GetComponent<Animator>(); var renderer = probe.GetComponentInChildren<SkinnedMeshRenderer>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; renderer.updateWhenOffscreen = true; animator.applyRootMotion = false;
            var colliders = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger && (c.name.StartsWith("Doorway302_Jamb") || c.name.StartsWith("Wall03_302_Front"))).ToArray();
            Assert.That(colliders.Length, Is.GreaterThanOrEqualTo(5)); probe.transform.position = new Vector3(2.5f + bias, 8.01f, -1.5f); probe.transform.rotation = Quaternion.identity;
            animator.Play(clip, 0, phase); animator.Update(0); yield return null;
            var first = probe.transform.position; float speed = clip == "Crawl" ? .48f / 2.6f : .72f / 1.35f;
            var rows = new List<string> { "Frame,NormalizedTime,RootX,RootY,RootZ" }; bool blocked = false; Evidence evidence = null;
            var weights = renderer.sharedMesh.boneWeights; var culture = System.Globalization.CultureInfo.InvariantCulture;
            for (int step = 0; step < 2400 && probe.transform.position.z < 4.5f; step++)
            {
                probe.transform.position += Vector3.forward * speed * Time.deltaTime; yield return null;
                if (step % 3 != 0) continue;
                renderer.BakeMesh(skin, true); var vertices = skin.vertices; var info = animator.GetCurrentAnimatorStateInfo(0);
                rows.Add(Time.frameCount + "," + info.normalizedTime.ToString("R", culture) + "," + probe.transform.position.x.ToString("R", culture) + "," + probe.transform.position.y.ToString("R", culture) + "," + probe.transform.position.z.ToString("R", culture));
                foreach (var collider in colliders)
                {
                    var half = collider.size * .5f; var scale = collider.transform.lossyScale; int hit = -1; float deepest = 0; int count = 0;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var point = renderer.transform.TransformPoint(vertices[i]); var local = collider.transform.InverseTransformPoint(point) - collider.center;
                        var depth = new Vector3((half.x - Mathf.Abs(local.x)) * Mathf.Abs(scale.x), (half.y - Mathf.Abs(local.y)) * Mathf.Abs(scale.y), (half.z - Mathf.Abs(local.z)) * Mathf.Abs(scale.z));
                        float d = Mathf.Min(depth.x, Mathf.Min(depth.y, depth.z)); if (d <= .002f) continue; count++; if (d > deepest) { deepest = d; hit = i; }
                    }
                    if (hit < 0) continue;
                    blocked = true; var world = renderer.transform.TransformPoint(vertices[hit]);
                    evidence = new Evidence { result = "BLOCKED: native moving skin penetrates actual doorway collider", clip = clip, startPhase = phase, lateralBias = bias, movementAuthority = "Temporary kinematic clearance probe, NOT a NavMeshAgent or AI", frame = Time.frameCount, normalizedTime = info.normalizedTime, movedMetres = Vector3.Distance(first, probe.transform.position), root = new[] { probe.transform.position.x, probe.transform.position.y, probe.transform.position.z }, collider = collider.name, primaryBone = renderer.bones[weights[hit].boneIndex0].name, vertex = hit, point = new[] { world.x, world.y, world.z }, penetrationMetres = deepest, verticesInside = count, originalScale = probe.transform.localScale.ToString(), navPass = false };
                    Capture(clip, world); break;
                }
                if (blocked) break;
            }
            File.WriteAllLines(E + "NativeClearance_" + clip + ".csv", rows);
            File.WriteAllText(E + "NativeClearance_" + clip + ".json", JsonUtility.ToJson(evidence, true));
            Assert.That(Vector3.Distance(first, probe.transform.position), Is.GreaterThan(.2f), "Actual native movement required");
            Assert.That(blocked, Is.True, "This regression test reproduces a blocker; passing does NOT mean navigation passed.");
        }
        void Capture(string clip, Vector3 contact)
        {
            photo = new GameObject("10C2_DiagnosticCamera_NOT_Gameplay"); var cam = photo.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false;
            cam.transform.position = new Vector3(4.8f, 10.15f, 3.9f); cam.transform.LookAt(new Vector3(2.3f, 8.8f, 1.35f)); cam.fieldOfView = 50; cam.aspect = 16f / 9; cam.nearClipPlane = .03f;
            var mark = GameObject.CreatePrimitive(PrimitiveType.Sphere); mark.name = "DiagnosticContactPoint"; mark.transform.SetParent(photo.transform, true); mark.transform.position = contact; mark.transform.localScale = Vector3.one * .045f; UnityEngine.Object.Destroy(mark.GetComponent<Collider>());
            var color = new Material(Shader.Find("Universal Render Pipeline/Unlit")); color.SetColor("_BaseColor", Color.red); mark.GetComponent<Renderer>().sharedMaterial = color;
            var label = new GameObject("DiagnosticLabel"); label.transform.SetParent(cam.transform, false); label.transform.localPosition = new Vector3(-.76f, .39f, 1);
            var text = label.AddComponent<TextMesh>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 42; text.characterSize = .004f; text.anchor = TextAnchor.UpperLeft; text.color = Color.yellow;
            text.text = "10C.2 / " + clip + " / DOOR 302\nNATIVE CLEARANCE PROBE — BLOCKED\nNOT GAMEPLAY / NOT A CHASE / RED = SKIN INSIDE FRAME"; text.font.RequestCharactersInTexture(text.text,42); label.GetComponent<Renderer>().sharedMaterial = text.font.material;
            var old = RenderTexture.active; var rt = RenderTexture.GetTemporary(1920,1080,24); var tex = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try { cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0,0,1920,1080),0,0); tex.Apply(); File.WriteAllBytes(E + "NativeClearance_" + clip + ".png",tex.EncodeToPNG()); }
            finally { cam.targetTexture = null; RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(tex); UnityEngine.Object.Destroy(color); }
        }
    }
}
#endif
