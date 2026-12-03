#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TheLastShift.AI;
using TheLastShift.Interaction;
using TheLastShift.Player;
using TheLastShift.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed partial class Subject017Attack10C2E2PlayTests
    {
        const string D1Evidence="Assets/_TheLastShift/Documentation/Validation/Prompt10D1/";
        const string WatcherBody="Bạn đã bị The Watcher bắt.\nThử lại sẽ bắt đầu bệnh viện từ đầu.";
        const string SubjectBody="Bạn đã bị Subject 017 bắt.\nThử lại sẽ bắt đầu bệnh viện từ đầu.";

        static Text D1Body(WatcherGameOverView view)=>view.GetComponentsInChildren<Text>(true).Single(t=>t.name=="GameOverBody");

        WatcherGameOverView CheckD1Message(string expected,GameOverCause competingCause)
        {
            var view=Object.FindAnyObjectByType<WatcherGameOverView>();
            Assert.That(ui.State,Is.EqualTo(UIState.GameOver));
            Assert.That(view.PresentedCatchCount,Is.EqualTo(1));
            var body=D1Body(view);
            Canvas.ForceUpdateCanvases();
            Assert.That(body.isActiveAndEnabled,Is.True);
            Assert.That(body.text,Is.EqualTo(expected));
            Assert.That(body.cachedTextGenerator.lineCount,Is.GreaterThanOrEqualTo(2));
            Assert.That(view.TryPresentCaught(competingCause),Is.False);
            Assert.That(view.PresentedCatchCount,Is.EqualTo(1));
            Assert.That(body.text,Is.EqualTo(expected),"Rejected terminal ownership cannot replace the visible message");
            Assert.That(Time.timeScale,Is.EqualTo(1));
            return view;
        }

        void RebindD1Scene()
        {
            ai=Object.FindAnyObjectByType<Subject017Encounter>();
            fps=Object.FindAnyObjectByType<FirstPersonController>();
            player=fps.GetComponent<CharacterController>();
            interaction=fps.GetComponent<PlayerInteraction>();
            ui=Object.FindAnyObjectByType<UIStateManager>();
            camera=Camera.main;
            camera.targetTexture=target;
            fps.SetGameplayInputEnabled(false);
            skin=null;
            observedRoot=false;
            boxes=Object.FindObjectsByType<BoxCollider>().Where(b=>b.enabled&&!b.isTrigger&&b.bounds.max.y>8.005f&&b.bounds.min.y<10).ToArray();
            Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            Assert.That(ai.State,Is.EqualTo(Subject017State.Dormant));
            var view=Object.FindAnyObjectByType<WatcherGameOverView>();
            Assert.That(view.PresentedCatchCount,Is.Zero);
            Assert.That(D1Body(view).gameObject.activeInHierarchy,Is.False);
            Assert.That(D1Body(view).text,Is.EqualTo(WatcherBody));
        }

        IEnumerator D1FilmSubjectCatch()
        {
            var folder=Path.GetFullPath("Temp/Prompt10D1Frames/Subject");
            Directory.CreateDirectory(folder);
            var frames=new List<string>{"Frame,NativeFrame,Time,State,ClipTime,Hits"};
            int first=-1;
            room304FrameObserver=()=>
            {
                if(!ai.Motor.gameObject.activeInHierarchy)return;
                if(first<0)
                {
                    first=Time.frameCount;
                    camera.targetTexture=null;
                    var flashlight=fps.GetComponent<FlashlightController>();
                    if(!flashlight.IsOn)Assert.That(flashlight.TryToggle(),Is.True);
                }
                if(ai.State!=Subject017State.Caught)
                    camera.transform.rotation=Quaternion.LookRotation(ai.Motor.transform.position+Vector3.up*.68f-camera.transform.position);
                if((Time.frameCount-first)%3!=0)return;
                int index=frames.Count-1;
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,index.ToString("D4")+".png"));
                frames.Add(FormattableString.Invariant($"{index},{Time.frameCount},{Time.time:F4},{ai.State},{ai.AttackClipTime:F4},{ai.ConfirmedHits}"));
            };
            try
            {
                yield return Reach303();
                yield return WaitUntil(()=>ai.State==Subject017State.Attack,9000,"First real Subject 017 wind-up");
                Assert.That(ai.ConfirmedHits,Is.Zero);
                yield return WaitUntil(()=>ai.State==Subject017State.Caught,600,"First real Subject 017 catch");
                Assert.That(ai.ConfirmedHits,Is.EqualTo(1));
                Assert.That(ai.LastHitClipTime,Is.InRange(.52f,.86f));
                CheckD1Message(SubjectBody,GameOverCause.Watcher);
                for(int i=0;i<55;i++)yield return Frame();
                Assert.That(ai.ConfirmedHits,Is.EqualTo(1));
                Assert.That(frames.Count,Is.GreaterThan(30));
            }
            finally
            {
                room304FrameObserver=null;
                if(camera!=null)camera.targetTexture=target;
                File.WriteAllLines(Path.Combine(folder,"Frames.csv"),frames);
            }
        }

        [UnityTest,Timeout(600000)]
        public IEnumerator D1SubjectWatcherSubjectAcrossRetryAndNewGame()
        {
            yield return D1FilmSubjectCatch();
            var original=CheckD1Message(SubjectBody,GameOverCause.Watcher);
            original.RetryFromBeginning();
            float until=Time.realtimeSinceStartup+15;
            while(Object.FindAnyObjectByType<WatcherGameOverView>()==original&&Time.realtimeSinceStartup<until)yield return null;
            yield return null;
            RebindD1Scene();

            // Controlled initial placement; the original Watcher AI still owns the catch.
            player.enabled=false;
            player.transform.position=new Vector3(-3,4.03f,0);
            player.enabled=true;
            var watcher=Object.FindAnyObjectByType<WatcherAI>();
            Assert.That(watcher.GetComponent<NavMeshAgent>().Warp(new Vector3(-9,4.013f,0)),Is.True);
            watcher.transform.rotation=Quaternion.Euler(0,90,0);
            Assert.That(watcher.TryActivate(),Is.True);
            yield return WaitUntil(()=>watcher.State==WatcherState.Caught,1800,"Original Watcher catch after Retry");
            var second=CheckD1Message(WatcherBody,GameOverCause.Subject017);
            camera.targetTexture=null;
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/Prompt10D1Frames/WatcherGameOver.png"));
            for(int i=0;i<6;i++)yield return null;

            second.ReturnToMenu();
            until=Time.realtimeSinceStartup+15;
            while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<until)yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));
            Object.FindAnyObjectByType<MainMenuView>().StartButton.onClick.Invoke();
            until=Time.realtimeSinceStartup+15;
            while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<until)yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("HospitalLevel"));
            yield return null;
            RebindD1Scene();
            yield return Reach303();
            yield return WaitUntil(()=>ai.State==Subject017State.Caught,12000,"Second real Subject 017 catch after New Game");
            Assert.That(ai.ConfirmedHits,Is.EqualTo(1));
            CheckD1Message(SubjectBody,GameOverCause.Watcher);
            File.WriteAllText(E+"EnemyGameOverCycle.txt","Subject 017 (real route) -> Retry -> The Watcher (controlled start, live AI) -> Menu -> New Game -> Subject 017 (real route). Each accepted one catch and rejected replacement with the other cause. TimeScale=1.\n"+SubjectBody+"\n"+WatcherBody);
        }

        [UnityTest,Timeout(600000)]
        public IEnumerator D1WindupEscapeRemainsNonTerminal()
        {
            yield return RealWindupEscapeMissesAndRecoversWithoutGameOver();
            Assert.That(Object.FindAnyObjectByType<WatcherGameOverView>().PresentedCatchCount,Is.Zero);
        }

        [UnityTest,Timeout(600000)]
        public IEnumerator D1PauseRetainsSubjectCauseAfterResume()
        {
            yield return PauseFreezesAttackThenResumeAllowsOneContact();
            CheckD1Message(SubjectBody,GameOverCause.Watcher);
        }

        [UnityTest,Timeout(300000)]
        public IEnumerator D1CorridorAndBehindStayIneligible()
        {
            yield return ControlledBehindAndCorridorCannotInitiateAttack();
            Assert.That(Object.FindAnyObjectByType<WatcherGameOverView>().PresentedCatchCount,Is.Zero);
        }

        [UnityTest,Timeout(300000)]
        public IEnumerator D1WallCoverRejectsSubjectHit()
        {
            yield return ControlledWindupPlayerHidesBehindOriginalWallNoHit();
            Assert.That(Object.FindAnyObjectByType<WatcherGameOverView>().PresentedCatchCount,Is.Zero);
        }
    }
}
#endif
