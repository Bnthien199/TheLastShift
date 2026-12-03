#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Presentation;

namespace TheLastShift.Tests
{
    public sealed class Subject01710C1PlayTests
    {
        Subject017PreviewDriver driver; Animator animator; SkinnedMeshRenderer skin; int oldRate; bool oldBackground;
        const string E = "Assets/_TheLastShift/Documentation/Validation/Prompt10C1/";
        [UnitySetUp] public IEnumerator Open()
        {
            oldRate = Time.captureFramerate; oldBackground = Application.runInBackground; Time.timeScale = 1; Time.captureFramerate = 60; Application.runInBackground = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_TheLastShift/Scenes/Subject017Preview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            driver = UnityEngine.Object.FindAnyObjectByType<Subject017PreviewDriver>(); driver.autoCycle = false; animator = driver.actor; skin = animator.GetComponentInChildren<SkinnedMeshRenderer>(); yield return null;
        }
        [TearDown] public void Close() { Time.captureFramerate = oldRate; Application.runInBackground = oldBackground; Time.timeScale = 1; }
        [UnityTest] public IEnumerator ActualAnimatorPlaysAllSixStatesAndCrossfadesWithoutSnapping()
        {
            float maxDelta = 0; var points = new[] { "Head_30", "Hand.L_90", "Hand.R_69", "Foot.L_93", "Foot.R_96" }.Select(n => skin.bones.Single(t => t.name == n)).ToArray();
            var rows = new System.Collections.Generic.List<string> { "State,NormalizedTime,MaxJointStepMetres" };
            foreach (string state in Subject017PreviewDriver.States)
            {
                driver.SetState(state); var last = points.Select(t => t.position).ToArray();
                for (int i = 0; i < 65; i++) { yield return null; for (int k = 0; k < points.Length; k++) { float step = Vector3.Distance(last[k], points[k].position); maxDelta = Mathf.Max(maxDelta, step); Assert.That(step, Is.LessThan(.18f), state + " frame snap"); last[k] = points[k].position; } }
                var info = animator.GetCurrentAnimatorStateInfo(0); Assert.That(info.shortNameHash, Is.EqualTo(Animator.StringToHash(state))); Assert.That(info.normalizedTime, Is.GreaterThan(.1f)); rows.Add(state + "," + info.normalizedTime.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," + maxDelta.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            }
            File.WriteAllLines(E + "NativeTransitions.csv", rows); Assert.That(driver.StateChanges, Is.GreaterThanOrEqualTo(6));
        }
        [UnityTest] public IEnumerator NativeCrawlMovesAlternatingLimbsAndKeepsThePrefabFreeOfGameplayComponents()
        {
            driver.SetState("Crawl", true); yield return null; var left = skin.bones.Single(t => t.name == "Hand.L_90"); var right = skin.bones.Single(t => t.name == "Hand.R_69"); var lp = left.localPosition; var rp = right.localPosition; var root = animator.transform.position;
            for (int i = 0; i < 105; i++) yield return null;
            Assert.That(Vector3.Distance(lp, left.localPosition), Is.GreaterThan(.03f)); Assert.That(Vector3.Distance(rp, right.localPosition), Is.GreaterThan(.03f)); Assert.That(animator.transform.position.z - root.z, Is.GreaterThan(.15f));
            Assert.That(animator.GetComponentsInChildren<MonoBehaviour>(), Is.Empty); Assert.That(animator.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(), Is.Empty); Assert.That(animator.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, Is.EqualTo(1)); Assert.That(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None), Is.Empty);
        }
        [UnityTest] public IEnumerator MeasureIsolatedAnimatorUpdateCostWithoutClaimingStandaloneFps()
        {
            driver.SetState("FastCrawl", true); yield return null; driver.enabled = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (int i = 0; i < 60; i++) animator.Update(1f / 60);
            var watch = Stopwatch.StartNew(); for (int i = 0; i < 600; i++) animator.Update(1f / 60); watch.Stop();
            double ms = watch.Elapsed.TotalMilliseconds / 600;
            File.WriteAllText(E + "AnimatorCost.txt", "Editor native PlayMode; 60 warm-up + 600 explicit Animator.Update calls on one Generic creature; mean=" + ms.ToString("F6", System.Globalization.CultureInfo.InvariantCulture) + " ms/call. CPU microbenchmark includes call overhead, excludes rendering/GPU skinning. Not standalone frame-time or FPS certification.");
            Assert.That(ms, Is.GreaterThan(0)); Assert.That(skin.sharedMesh.vertexCount, Is.GreaterThan(1000));
        }
    }
}
#endif
