using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.AI;
using TheLastShift.Player;
using TheLastShift.Progression;
using TheLastShift.UI;

namespace TheLastShift.Tests
{
    public sealed class StealthPlayTests
    {
        [TearDown] public void Restore() { HospitalNoiseDirector.Enabled = false; Time.timeScale = 1; }

        [UnityTest] public IEnumerator WatcherHearsReadingOnItsFloorAndGoesToLook()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel"); yield return null;
            HospitalNoiseDirector.Enabled = true;
            var core = Object.FindFirstObjectByType<GameProgressionManager>();
            var watcher = Object.FindFirstObjectByType<WatcherAI>();
            Assert.That(core.Noise, Is.Not.Null);
            Assert.That(watcher.State, Is.EqualTo(WatcherState.Dormant));

            // Chưa có điện: tiếng động không đánh thức Watcher.
            var near = watcher.transform.position + watcher.transform.right * 1.5f;
            HospitalNoise.Emit(near, NoiseKind.Document);
            Assert.That(watcher.State, Is.EqualTo(WatcherState.Dormant));

            Assert.That(core.SetFlag(GameProgressionManager.PowerRestored), Is.True);
            // Tiếng ở tầng khác không lọt tai.
            HospitalNoise.Emit(near + Vector3.down * 4f, NoiseKind.Document);
            Assert.That(watcher.State, Is.EqualTo(WatcherState.Dormant));

            HospitalNoise.Emit(near, NoiseKind.Document);
            Assert.That(watcher.State, Is.EqualTo(WatcherState.Search));
            Assert.That(watcher.HeardNoises, Is.GreaterThanOrEqualTo(1));
            Assert.That(core.Noise.WatcherResponses, Is.GreaterThanOrEqualTo(1));
            Assert.That(Vector3.Distance(watcher.InvestigationPoint, near), Is.LessThan(2.6f));

            // Watcher thực sự đi tới nguồn tiếng.
            float start = Vector3.Distance(watcher.transform.position, watcher.InvestigationPoint);
            double until = Time.realtimeSinceStartupAsDouble + 4;
            while (watcher.Investigating && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.That(Vector3.Distance(watcher.transform.position, watcher.InvestigationPoint), Is.LessThanOrEqualTo(Mathf.Max(1.7f, start)));
        }

        [UnityTest] public IEnumerator CrouchLowersPlayerAndShowsOnHud()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel"); yield return null;
            var player = Object.FindFirstObjectByType<FirstPersonController>();
            var body = player.GetComponent<CharacterController>();
            var hud = Object.FindFirstObjectByType<GameplayHUD>();
            float standing = body.height;
            Assert.That(hud.StanceText, Does.Contain("NGỒI TRỐN"));

            Assert.That(player.SetCrouching(true), Is.True);
            double until = Time.realtimeSinceStartupAsDouble + 2;
            while (player.CrouchAmount < 1 && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.That(player.IsCrouching, Is.True);
            Assert.That(body.height, Is.LessThan(standing - .5f));
            Assert.That(hud.StanceText, Does.Contain("ĐANG NGỒI"));
            Assert.That(HospitalNoise.FootstepFor(1.3f, player.IsCrouching), Is.Null);

            Assert.That(player.SetCrouching(false), Is.True, "đứng giữa sảnh trống thì luôn đứng dậy được");
            until = Time.realtimeSinceStartupAsDouble + 2;
            while (player.CrouchAmount > 0 && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.That(body.height, Is.EqualTo(standing).Within(.01f));
        }

        [UnityTest] public IEnumerator GreyboxBlocksAreReplacedByMountedFixtures()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel"); yield return null;
            foreach (var name in PuzzleFixtures.GreyboxRenderers)
            {
                var go = GameObject.Find(name);
                Assert.That(go, Is.Not.Null, name);
                Assert.That(go.GetComponent<MeshRenderer>().enabled, Is.False, name + " vẫn hiện khối thô");
                if (name.EndsWith("_Interaction")) Assert.That(go.GetComponent<Collider>().enabled, Is.True, name + " phải giữ collider tương tác");
            }
            foreach (var fixture in new[] { "FuseCabinet_104", "GeneratorPanel_104", "Keypad_203", "EchoScannerDevice_204" })
                Assert.That(GameObject.Find("PuzzleFixtures/" + fixture), Is.Not.Null, fixture);
            // Tủ cầu chì bám tường đông (x = 22.75), mặt cánh ở x = 22.45 và bao trọn tờ phiếu bảo trì (z 4.72–5.28).
            var cabinet = GameObject.Find("PuzzleFixtures/FuseCabinet_104/Body").GetComponent<Renderer>().bounds;
            Assert.That(cabinet.max.x, Is.EqualTo(22.75f).Within(.01f));
            Assert.That(cabinet.min.x, Is.EqualTo(22.45f).Within(.01f));
            Assert.That(cabinet.min.z, Is.LessThan(4.72f));
            Assert.That(cabinet.max.z, Is.GreaterThan(5.28f));
            Assert.That(GameObject.Find("PuzzleFixtures/ConduitSupports_104/FloorJunction"), Is.Not.Null, "ba ống đứng phải có điểm tựa");
            // Thiết bị ECHO đặt trên mặt bàn 204 (y = 4.95), không lơ lửng.
            var echo = GameObject.Find("PuzzleFixtures/EchoScannerDevice_204/Bumper").GetComponent<Renderer>().bounds;
            Assert.That(echo.min.y, Is.EqualTo(4.95f).Within(.01f));
        }
    }
}
