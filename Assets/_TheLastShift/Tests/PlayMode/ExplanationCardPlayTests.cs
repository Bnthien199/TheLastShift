using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.AI;
using TheLastShift.Progression;
using TheLastShift.UI;

// Không namespace: áp dụng cho mọi test PlayMode trong assembly. Kịch bản test cũ chơi rất nhanh
// (giải câu đố rồi thao tác ngay) theo luồng bàn PC, nên giữ hành vi cũ: tắt thẻ giải thích tự bật,
// chạy bàn PC thay vì AR và không cho tiếng động đánh thức quái vật. Test của từng tính năng tự bật lại.
[SetUpFixture]
public sealed class PlayModeExplanationCardsOff
{
    [OneTimeSetUp] public void Off()
    {
        ExplanationCardView.AutoShow = false;
        GameProgressionManager.ModeOverride = RecoveryMode.WindowsBench;
        HospitalNoiseDirector.Enabled = false;
    }
    [OneTimeTearDown] public void Restore()
    {
        ExplanationCardView.AutoShow = true;
        GameProgressionManager.ModeOverride = null;
        HospitalNoiseDirector.Enabled = true;
    }
}

namespace TheLastShift.Tests
{
    public sealed class ExplanationCardPlayTests
    {
        [TearDown] public void Off() { ExplanationCardView.AutoShow = false; Time.timeScale = 1; }

        [UnityTest] public IEnumerator CardAppearsAfterPuzzlePausesAndResumes()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel"); yield return null;
            ExplanationCardView.AutoShow = true;
            var core = Object.FindFirstObjectByType<GameProgressionManager>();
            var ui = Object.FindFirstObjectByType<UIStateManager>();
            var cards = core.Explanations;
            Assert.That(cards, Is.Not.Null);
            Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));

            Assert.That(core.SetFlag(GameProgressionManager.PowerRestored), Is.True);
            yield return null;
            Assert.That(cards.IsOpen, Is.False, "thẻ chờ một nhịp để người chơi thấy đèn sáng");
            double until = Time.realtimeSinceStartupAsDouble + ExplanationCardView.RevealDelay + 2;
            while (!cards.IsOpen && Time.realtimeSinceStartupAsDouble < until) yield return null;

            Assert.That(cards.IsOpen, Is.True);
            Assert.That(cards.Displayed.Id, Is.EqualTo("fuse_branches"));
            Assert.That(ui.State, Is.EqualTo(UIState.Paused));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(GameObject.Find("ExplanationCards").transform.GetSiblingIndex(),
                Is.EqualTo(GameObject.Find("ExplanationCards").transform.parent.childCount - 1));

            // Esc đóng thẻ và quay lại màn chơi, không rơi vào menu tạm dừng.
            Assert.That(ui.HandleCancel(), Is.True);
            Assert.That(cards.IsOpen, Is.False);
            Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(cards.Queue.Seen, Is.EqualTo(new[] { "fuse_branches" }));

            // Esc lần nữa khi không còn thẻ vẫn mở menu tạm dừng như cũ.
            Assert.That(ui.HandleCancel(), Is.True);
            Assert.That(ui.State, Is.EqualTo(UIState.Paused));
            ui.Resume();
        }

        [UnityTest] public IEnumerator CardWaitsUntilOverlayCloses()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel"); yield return null;
            ExplanationCardView.AutoShow = true;
            var core = Object.FindFirstObjectByType<GameProgressionManager>();
            var ui = Object.FindFirstObjectByType<UIStateManager>();
            Assert.That(ui.TryOpenInventory(), Is.True);
            core.SetFlag(GameProgressionManager.PowerRestored);
            double until = Time.realtimeSinceStartupAsDouble + ExplanationCardView.RevealDelay + 1;
            while (Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.That(core.Explanations.IsOpen, Is.False, "không chen lên giao diện đang mở");

            ui.CloseOverlay();
            until = Time.realtimeSinceStartupAsDouble + ExplanationCardView.RevealDelay + 2;
            while (!core.Explanations.IsOpen && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.That(core.Explanations.IsOpen, Is.True);
            Assert.That(core.Explanations.Dismiss(), Is.True);
            Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));
        }
    }
}
