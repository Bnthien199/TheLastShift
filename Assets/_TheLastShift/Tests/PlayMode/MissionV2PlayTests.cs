using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Progression;
using TheLastShift.UI;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Inspect;

namespace TheLastShift.Tests
{
    public class MissionV2PlayTests
    {
        private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();
        private static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsSortMode.None);
        private static IEnumerator Press(string caption)
        {
            yield return null; // Let uGUI register and draw the newly activated controls.
            var button=GameObject.Find("FieldWorkstation").GetComponentsInChildren<UnityEngine.UI.Button>()
                .Single(b=>b.GetComponentInChildren<UnityEngine.UI.Text>().text==caption);
            Canvas.ForceUpdateCanvases();
            var canvas=button.GetComponentInParent<Canvas>();
            Assert.That(canvas,Is.Not.Null,caption);
            var screen=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,button.transform.position);
            var system=UnityEngine.EventSystems.EventSystem.current;
            var pointer=new UnityEngine.EventSystems.PointerEventData(system){position=screen};
            var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            system.RaycastAll(pointer,hits);
            Assert.That(hits.Count,Is.GreaterThan(0),$"{caption}: pos={screen} display={Screen.width}x{Screen.height} canvas={canvas.name} depth={button.targetGraphic.depth} scale={canvas.scaleFactor}");
            Assert.That(hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>(),Is.SameAs(button),caption);
            UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }
        private static void Close()=>Assert.That(Find<UIStateManager>().HandleCancel(),Is.True);
        private static void Read(string id, PlayerInventory inv)
        {
            Assert.That(All<DocumentInteractable>().Single(x => x.Document.Id == id).TryInteract(inv), Is.True);
            Assert.That(Find<UIStateManager>().HandleCancel(), Is.True);
        }
        [UnityTest] public IEnumerator ConsecutiveRetriesResetEarlyStagesAndKeepPreferences()
        {
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            string pref=TheLastShift.Audio.AudioPreferences.Prefix+"Master";
            float initial=PlayerPrefs.GetFloat(pref,1);
            for (int attempt=0; attempt<2; attempt++)
            {
                var manager=Find<GameProgressionManager>();
                var inv=Find<PlayerInventory>();
                if (attempt==1)
                {
                    Read("security_shift_101",inv);
                    Assert.That(All<PickupItem>().Single(x=>x.Item.Id=="flashlight").TryInteract(inv),Is.True);
                    Assert.That(manager.Missions.Done(MissionStage.NightShift),Is.True);
                }
                var old=manager.Missions;
                Assert.That(manager.Hints.Open(),Is.True);
                int oldHint=manager.Hints.RequestId;
                Assert.That(manager.Hints.Step(oldHint,1) && manager.Hints.Close(),Is.True);
                var gameOver=Find<WatcherGameOverView>();
                Assert.That(gameOver.TryPresentCaught(GameOverCause.Subject017),Is.True);
                gameOver.RetryFromBeginning();
                float until=Time.realtimeSinceStartup+10;
                while(manager!=null && Time.realtimeSinceStartup<until) yield return null;
                yield return null;
                var fresh=Find<GameProgressionManager>().Missions;
                Assert.That(fresh.RunId,Is.Not.EqualTo(old.RunId));
                var freshHints=Find<GameProgressionManager>().Hints;
                Assert.That(freshHints.Open(),Is.True);
                Assert.That(freshHints.Level,Is.EqualTo(1));
                Assert.That(freshHints.Current.ObjectiveId,Is.EqualTo("shift"));
                Assert.That(freshHints.Step(oldHint,1),Is.False);
                Assert.That(freshHints.Close(),Is.True);
                Assert.That(fresh.Done(MissionStage.NightShift),Is.False);
                Assert.That(Find<PlayerInventory>().Items,Is.Empty);
                Assert.That(PlayerPrefs.GetFloat(pref,1),Is.EqualTo(initial));
            }
        }
        [UnityTest] public IEnumerator HospitalGatesAndRestart() => HospitalRoute(false);
        [UnityTest] public IEnumerator VerifiedBenchAndEnding() => HospitalRoute(true);
        [UnityTest] public IEnumerator VerifiedBenchAndEndingWithEarlyEvidenceAndWriteRetry() => HospitalRoute(true,true);
        private IEnumerator HospitalRoute(bool complete,bool earlyEvidence=false)
        {
            Time.timeScale = 1;
            if (complete)
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Find<MainMenuView>().StartButton.onClick.Invoke();
                double limit=Time.realtimeSinceStartupAsDouble+15;
                while (!Find<GameProgressionManager>() && Time.realtimeSinceStartupAsDouble<limit) yield return null;
                Assert.IsNotNull(Find<GameProgressionManager>());
            }
            else yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            var manager = Find<GameProgressionManager>();
            var inv = Find<PlayerInventory>();
            var keypad = Find<KeypadController>();
            var controlDoor = All<DoorController>().Single(x=>x.name == "ControlDoor_204");
            var isolationDoor = All<DoorController>().Single(x=>x.name == "IsolationDoor_205");
            Assert.That(controlDoor.TryInteract(inv),Is.False);
            Assert.That(isolationDoor.TryInteract(inv),Is.False);
            var run = manager.Missions;
            Assert.That(keypad.TrySubmit("1408"),Is.False);
            var pickups=All<PickupItem>();
            Assert.That(pickups.Single(x=>x.Item.Id=="flashlight").TryInteract(inv),Is.True);
            Read("security_shift_101",inv);
            var engineering=All<DoorController>().Single(x=>x.name=="EngineeringDoor_104");
            Assert.That(engineering.TryInteract(inv),Is.False);
            Assert.That(pickups.Single(x=>x.Item.Id=="security_keycard").TryInteract(inv),Is.True);
            Assert.That(pickups.Single(x=>x.Item.Id=="fuse_01").TryInteract(inv),Is.True);
            Assert.That(engineering.TryInteract(inv),Is.True);
            Assert.That(pickups.Single(x=>x.Item.Id=="fuse_02").TryInteract(inv),Is.True);
            var fuse = Find<FuseBoxController>();
            Assert.That(fuse.TryInstall("fuse_01",inv),Is.False);
            Assert.That(Find<GeneratorController>().TryInteract(inv),Is.False);
            Assert.That(fuse.TryInteract(inv),Is.True);
            Assert.That(manager.Hints.Current.ObjectiveId,Is.EqualTo("sheet"));
            yield return Press("Đọc phiếu bảo trì");
            Assert.That(manager.Hints.Current.ObjectiveId,Is.EqualTo("isolate"));
            yield return Press("Kiểm tra và ngắt tủ");
            Assert.That(manager.Hints.Current.ObjectiveId,Is.EqualTo("lamp"));
            yield return Press("Cầm cầu chì 01");yield return Press("Khe điều khiển");Assert.That(fuse.BothInstalled,Is.False);
            yield return Press("Khe đèn");Assert.That(manager.Hints.Current.ObjectiveId,Is.EqualTo("control"));
            yield return Press("Cầm cầu chì 02");yield return Press("Khe điều khiển");
            Assert.That(fuse.BothInstalled,Is.True);Assert.That(manager.Hints.Current.ObjectiveId,Is.EqualTo("seal"));
            yield return Press("Kiểm tra và đóng nắp");Assert.That(manager.Hints.Current.ObjectiveId,Is.EqualTo("generator"));Close();
            Assert.That(Find<GeneratorController>().TryInteract(inv),Is.True);
            Assert.That(Find<GeneratorController>().TryInteract(inv),Is.False);
            Assert.That(run.LearningActions.Count(a=>a.EventId=="power_restored" && a.RunId==run.RunId),Is.EqualTo(1));
            Assert.That(keypad.TrySubmit("1408"),Is.False);
            var points = All<ResearchInteraction>();
            Assert.That(points.Length,Is.EqualTo(3));
            if (!complete || earlyEvidence) Assert.That(points.Single(x=>x.InteractionPrompt.Contains("303")).TryInteract(inv),Is.True);
            Assert.That(points.Single(x=>x.InteractionPrompt.Contains("301")).TryInteract(inv),Is.False);
            Read("patient_echo_017",inv);
            Assert.That(keypad.TrySubmit("1234"),Is.False);
            Assert.That(keypad.TryInteract(inv),Is.True);
            yield return Press(complete?"Trích ngày và tháng sự cố":"Dùng bàn phím");
            var entry=Find<PuzzlePanel>();foreach(char c in "1408") entry.AppendDigit(c-'0');entry.Confirm();
            Assert.That(run.Has("date_rule_verified"),Is.EqualTo(complete));Close();
            Assert.That(manager.IsFlagSet(GameProgressionManager.KeypadSolved),Is.True);
            Assert.That(controlDoor.TryInteract(inv),Is.True);
            Assert.That(isolationDoor.TryInteract(inv),Is.False);
            Assert.That(GameObject.Find("MissionObjective").GetComponent<UnityEngine.UI.Text>().text,Is.EqualTo(run.Objective));
            Assert.That(isolationDoor.TryInteract(inv),Is.False);
            Assert.That(Find<LevelCompletionView>().IsCompleted,Is.False);
            RecoveryRequest request = null;
            var console = Find<IsolationConsole>();
            console.RecoveryRequested += pending => request = pending;
            double started=Time.realtimeSinceStartupAsDouble;
            Assert.That(console.TryInteract(inv),Is.True);
            Assert.That(request,Is.Not.Null);
            if (complete)
            {
                var hints = manager.Hints;
                if (run.Mode == RecoveryMode.PCScanner)
                {
                    yield return Scanner204PlaySupport.Solve(manager, Press);
                    Close();
                }
                else
                {
                    double openMs=1000*(Time.realtimeSinceStartupAsDouble-started);
                    var first=request;
                    Assert.That(Time.timeScale,Is.Zero);
                    yield return Survival013Tests.Sample("workbench204",120);
                    Assert.That(hints.Open(),Is.True);
                    Assert.That(hints.Current.ObjectiveId,Is.EqualTo("component"));
                    Assert.That(hints.Step(hints.RequestId,1),Is.True);
                    Assert.That(hints.OpenJournal(),Is.True);
                    Assert.That(hints.Level,Is.EqualTo(2));
                    yield return Journal015Tests.Click("Next");
                    Assert.That(hints.Level,Is.EqualTo(3));
                    Assert.That(Find<UIStateManager>().HandleCancel(),Is.True);
                    Assert.That(hints.JournalOpen,Is.False);
                    Assert.That(hints.IsOpen && hints.Level==3,Is.True);
                    Assert.That(request,Is.SameAs(first));
                    Assert.That(Find<UIStateManager>().HandleCancel(),Is.True);
                    Assert.That(Find<UIStateManager>().State,Is.EqualTo(UIState.Puzzle));
                    Assert.That(Time.timeScale,Is.Zero);
                    started=Time.realtimeSinceStartupAsDouble;Close();
                    double closeMs=1000*(Time.realtimeSinceStartupAsDouble-started);
                    Debug.Log($"PHASE012_TIMING platform={Application.platform} open_ms={openMs:F2} close_ms={closeMs:F2}");
                    Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(run.Authorized301,Is.False);
                    Assert.That(console.TryInteract(inv),Is.True);Assert.That(request,Is.Not.SameAs(first));
                    yield return Press("Cáp USB");yield return Press("Pin AA");yield return Press("Lắp vào cổng dữ liệu");yield return Press("Lắp vào khoang nguồn");
                    yield return Press("Kiểm tra thiết bị");Assert.That(run.Authorized301,Is.False);
                    yield return Press("Tháo mạch và làm lại");yield return Press("Pin AA");yield return Press("Lắp vào khoang nguồn");yield return Press("Đảo chiều pin");
                    yield return Press("Cầm dây P");yield return Press("Cọc R");yield return Press("Cầm dây P");yield return Press("Cọc IN");
                    yield return Press("Cầm dây OUT");yield return Press("Cọc R");yield return Press("Đổi trạng thái công tắc");
                    if (!Application.isEditor)
                    {
                        for(int warm=0;warm<30;warm++) yield return null;
                        var frames=new double[120];double sum=0;
                        using(var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame"))
                        {
                            long maxAlloc=0;
                            for(int i=0;i<frames.Length;i++){
                                double start=Time.realtimeSinceStartupAsDouble;yield return null;
                                frames[i]=1000*(Time.realtimeSinceStartupAsDouble-start);sum+=frames[i];
                                if(gc.Valid)maxAlloc=System.Math.Max(maxAlloc,gc.LastValue);
                            }
                            System.Array.Sort(frames);
                            Debug.Log($"PHASE012_FRAMES {Screen.width}x{Screen.height} n=120 fps={120000/sum:F1} mean_ms={sum/120:F2} p95_ms={frames[113]:F2} max_ms={frames[119]:F2} gc_valid={gc.Valid} peak_frame_gc_bytes={maxAlloc}");
                        }
                        string path=System.IO.Path.Combine(Application.temporaryCachePath,"Phase012_Workbench.png");
                        ScreenCapture.CaptureScreenshot(path); Debug.Log("PHASE012_IMAGE "+path);
                        for(int i=0;i<5;i++) yield return null;
                    }
                    yield return Press("Kiểm tra thiết bị");
                    Assert.That(run.Authorized301,Is.True);Assert.That(run.Has("windows_bench_completed"),Is.True);
                    Assert.That(run.Has("ar_circuit_verified") || run.Has("recognition_accepted"),Is.False);Close();
                }
                Assert.That(console.TryInteract(inv),Is.False);
                Assert.That(points.Single(x=>x.InteractionPrompt.Contains("301")).TryInteract(inv),Is.True);
                Assert.That(run.Has("station_used"),Is.False);
                Assert.That(hints.Open(),Is.True);
                Assert.That(hints.Current.ObjectiveId,Is.EqualTo("station"));
                Assert.That(hints.OpenJournal(),Is.True);
                yield return Journal015Tests.Click("Tab2");
                Assert.That(GameObject.Find("ResearchJournal").transform.Find("Reader/Content/Text").GetComponent<UnityEngine.UI.Text>().text,Does.Contain("Chưa truy xuất"));
                Assert.That(hints.Close(),Is.True);
                Assert.That(hints.Close(),Is.True);
                Assert.That(Time.timeScale,Is.Zero);
                Assert.That(Find<WatcherGameOverView>().TryPresentCaught(GameOverCause.Subject017),Is.False);
                yield return Press("ECHO-128");Assert.That(run.Has("station_used"),Is.False);yield return Press("ECHO-017");Close();
                Assert.That(run.Has("station_used"),Is.True);Assert.That(run.CanOpen205,Is.False);
                if(earlyEvidence) Assert.That(run.Has("evidence_303"),Is.True);
                else Assert.That(points.Single(x=>x.InteractionPrompt.Contains("303")).TryInteract(inv),Is.True);
                Assert.That(console.TryInteract(inv),Is.False);
                Assert.That(points.Single(x=>x.InteractionPrompt.Contains("301")).TryInteract(inv),Is.True);
                yield return Press("ECHO-017");yield return Press("Đối chiếu vật chứng");yield return Press("Bảng phân phối điện");
                yield return Press("Nhãn chu kỳ trên đai giường 303");Assert.That(run.CanOpen205,Is.False);
                yield return Press("Lời kể lặp lại của 017");yield return Press("Nhãn chu kỳ trên đai giường 303");
                Assert.That(run.CanOpen205,Is.True);Close();
                yield return Journal015Tests.ArchiveAfterAnalysis(manager);
                Assert.That(console.TryInteract(inv),Is.True);
                Assert.That(isolationDoor.TryInteract(inv),Is.True);
                Assert.That(All<PickupItem>().Single(x=>x.Item.Id=="escape_key").TryInteract(inv),Is.True);
                int finished = 0;
                run.RunFinished += id => finished++;
                string blockedPath=manager.Reports.Store.PathFor(run.RunId);
                if(earlyEvidence)
                {
                    Assert.IsFalse(System.IO.Directory.Exists(blockedPath) || System.IO.File.Exists(blockedPath));
                    System.IO.Directory.CreateDirectory(blockedPath);
                }
                try
                {
                    Assert.That(All<DoorController>().Single(x=>x.name=="MainExitDoor_101").TryInteract(inv),Is.True);
                    if(earlyEvidence)
                    {
                        double deadline=Time.realtimeSinceStartupAsDouble+5;
                        while(!Find<LevelCompletionView>().IsCompleted && Time.realtimeSinceStartupAsDouble<deadline) yield return null;
                        Assert.IsTrue(Find<LevelCompletionView>().IsCompleted);
                        Assert.IsFalse(manager.Reports.Saved);
                        Assert.AreEqual(0,Find<LevelCompletionView>().Sequence.StartCount);
                    }
                }
                finally
                {
                    if(earlyEvidence) System.IO.Directory.Delete(blockedPath);
                }
                if(earlyEvidence)
                {
                    Find<LevelCompletionView>().MenuButton.onClick.Invoke();
                    Assert.AreEqual(1,Find<LevelCompletionView>().Sequence.StartCount);
                }
                float until=Time.realtimeSinceStartup+5;
                while (!manager.ExitReady && Time.realtimeSinceStartup<until) yield return null;
                Assert.That(Find<LevelCompletionView>().IsCompleted,Is.True);
                Assert.That(finished,Is.EqualTo(1));
                Assert.That(manager.Reports.Saved,Is.True,manager.Reports.SaveError);
                Assert.That(manager.Reports.Snapshot.runId,Is.EqualTo(run.RunId));
                Assert.That(Find<LevelCompletionView>().Sequence.Phase,Is.Not.EqualTo(EndingPhase.Credits));
                yield return Survival013Tests.Sample("ending",120);
                var sequence=Find<LevelCompletionView>().Sequence;
                Assert.That(hints.Open(),Is.False);
                sequence.SkipButton.onClick.Invoke();Assert.That(sequence.Phase,Is.EqualTo(EndingPhase.Credits));
                Assert.That(hints.Open(),Is.True);
                Assert.That(hints.Current.ObjectiveId,Is.EqualTo("ending"));
                Assert.That(hints.Close(),Is.True);
                Assert.That(finished,Is.EqualTo(1));
                yield return Dashboard016Checks.CheckCompletedRun(manager);
                until=Time.realtimeSinceStartup+10;
                while (Find<MainMenuView>()==null && Time.realtimeSinceStartup<until) yield return null;
                yield return null;
                yield return Dashboard016Checks.PlayAgainFromSavedReport();
                until=Time.realtimeSinceStartup+10;
                while (Find<GameProgressionManager>()==null && Time.realtimeSinceStartup<until) yield return null;
                yield return null;
                Assert.That(Find<GameProgressionManager>().Missions.RunId,Is.Not.EqualTo(run.RunId));
                Assert.That(Find<PlayerInventory>().Items,Is.Empty);
                yield break;
            }
            Assert.That(Find<WatcherGameOverView>().TryPresentCaught(GameOverCause.Watcher),Is.False);
            Close();Assert.That(run.Authorized301,Is.False);
            var gameOver = Find<WatcherGameOverView>();
            Assert.That(gameOver.TryPresentCaught(GameOverCause.Watcher),Is.True);
            Assert.That(run.BeginRecovery(),Is.Null);
            gameOver.RetryFromBeginning();
            for(int i=0;i<600 && manager != null;i++) yield return null;
            yield return null;
            var fresh = Find<GameProgressionManager>();
            Assert.That(fresh.Missions.RunId,Is.Not.EqualTo(run.RunId));
            Assert.That(fresh.Missions.Has("evidence_303"),Is.False);
            Assert.That(Find<PlayerInventory>().Items,Is.Empty);
            Assert.That(run.BeginRecovery(),Is.Null);
        }
    }
}
