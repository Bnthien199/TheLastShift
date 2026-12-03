#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using TheLastShift.AI;
using TheLastShift.Navigation;
using TheLastShift.UI;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed partial class Subject017Attack10C2E2PlayTests
    {
        IEnumerator ReachArchive(float x,float z)
        {
            yield return Reach303();
            yield return Walk(10.5f,8,-.5f,5);
            yield return Walk(-5,8,-.5f,5);
            yield return Walk(-5,8,z,5);
            if(x!=-5)yield return Walk(x,8,z,5);
            Assert.That(Subject017PosePlanner.Zone(player.transform.position),Is.EqualTo(304));
        }

        IEnumerator VerifyArchiveContact(float expectedX,float expectedZ,float xTolerance)
        {
            yield return NoiseWait(()=>ai.State==Subject017State.Attack,12000,"Room 304 live Chase approaches a strike stance");
            Assert.That(ai.AttackStarts,Is.EqualTo(1));
            Assert.That(ai.ConfirmedHits,Is.Zero,"Attack wind-up never catches immediately");
            Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            Assert.That(player.transform.position.x,Is.EqualTo(expectedX).Within(xTolerance));
            Assert.That(player.transform.position.z,Is.EqualTo(expectedZ).Within(.12f));
            Assert.That(Subject017PosePlanner.Zone(ai.Motor.transform.position),Is.EqualTo(304));
            Assert.That(Vector3.Distance(player.transform.position,ai.Motor.transform.position),Is.InRange(2.2f,2.8f));
            Assert.That(ai.CanSeePlayerNow(),Is.True);
            Assert.That(ai.Motor.Done,Is.True);
            Assert.That(ai.Route.CompletedPortals,Is.GreaterThanOrEqualTo(2));
            var root=ai.Motor.transform.position;

            yield return WaitUntil(()=>ai.State==Subject017State.Caught||ai.AttackMisses>0||ai.AttackCancels>0,600,"Archive Attack resolves");
            RecordCombat();
            Assert.That(ai.State,Is.EqualTo(Subject017State.Caught),ai.LastAttackIssue);
            Assert.That(ai.LastHitClipTime,Is.InRange(.52f,.86f));
            Assert.That(ai.LastHitVertex,Is.GreaterThanOrEqualTo(0));
            var contact=ai.StrikeSurfacePoint(ai.LastHitVertex);
            Assert.That(Vector3.Distance(contact,player.ClosestPoint(contact)),Is.LessThanOrEqualTo(.00001f));
            Assert.That(Vector3.Distance(root,ai.Motor.transform.position),Is.LessThan(.00001f));
            for(int i=0;i<45;i++)yield return Frame();
            Assert.That(ui.State,Is.EqualTo(UIState.GameOver));
            Assert.That(ai.ConfirmedHits,Is.EqualTo(1));
            Assert.That(ai.AttackStarts,Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<WatcherGameOverView>().PresentedCatchCount,Is.EqualTo(1));
            RecordCombat();
        }

        [UnityTest,Timeout(1200000)]
        public IEnumerator Room304HistoricalPositionCatchesOnPhysicalContact()
        {
            yield return ReachArchive(-5,-5.5f);
            yield return ProfileArchiveContact(-5.5f,-5.42f,.17f);
        }

        [UnityTest,Timeout(1200000)]
        public IEnumerator Room304BackAisleCatchesOnPhysicalContact()
        {
            yield return ReachArchive(-5,-6.3f);
            yield return ProfileArchiveContact(-5,-6.3f,.55f);
        }

        Action<long> room304FrameSample;

        IEnumerator ProfileArchiveContact(float x,float z,float xTolerance)
        {
            if (room304FrameObserver != null)
            {
                yield return VerifyArchiveContact(x,z,xTolerance);
                yield break;
            }
            var samples = new List<string> { "NativeFrame,State,Stage,WallMs,AIMs,MotorMs,QASkinMs,GCCollections" };
            long aiLast=ai.AITicks, motorLast=ai.Motor.MotorTicks;
            int gcLast=GC.CollectionCount(0);
            double ms=1000.0/Stopwatch.Frequency;
            room304FrameSample = skinTicks =>
            {
                if (frameMs.Count == 0) return;
                long a=ai.AITicks, m=ai.Motor.MotorTicks;
                int gc=GC.CollectionCount(0);
                samples.Add(FormattableString.Invariant(
                    $"{Time.frameCount},{ai.State},{ai.Motor.Stage},{frameMs[frameMs.Count-1]:F4},{(a-aiLast)*ms:F4},{(m-motorLast)*ms:F4},{skinTicks*ms:F4},{gc-gcLast}"));
                aiLast=a;
                motorLast=m;
                gcLast=gc;
            };
            try
            {
                yield return VerifyArchiveContact(x,z,xTolerance);
            }
            finally
            {
                room304FrameSample=null;
                File.WriteAllLines(E+TestContext.CurrentContext.Test.Name+"_FrameProfile.csv",samples);
            }
        }

        Action room304FrameObserver;

        IEnumerator CaptureCombat(string take, IEnumerator scenario)
        {
            var folder = Path.GetFullPath(Path.Combine("Temp/Prompt10C2E3Frames", take));
            Directory.CreateDirectory(folder);
            var flashlight = fps.GetComponentInChildren<TheLastShift.Player.FlashlightController>(true);
            if (flashlight == null) flashlight = Object.FindAnyObjectByType<TheLastShift.Player.FlashlightController>();
            var rows = new List<string> { "Frame,NativeFrame,Time,State,Stage,RootX,RootZ,HitCount" };
            int firstCapture = -1;
            room304FrameObserver = () =>
            {
                if (!ai.Motor.gameObject.activeInHierarchy) return;
                Vector3 aim = ai.Motor.transform.position + Vector3.up * .68f;
                bool close = Vector3.Distance(player.transform.position, ai.Motor.transform.position) < 4.7f;
                bool combat = ai.State == Subject017State.Attack || ai.State == Subject017State.Recovery ||
                    ai.State == Subject017State.Caught || (ai.State == Subject017State.Chase && close &&
                        Subject017PosePlanner.Zone(player.transform.position) == Subject017PosePlanner.Zone(ai.Motor.transform.position));
                if (firstCapture < 0)
                {
                    if (!combat) return;
                    firstCapture = Time.frameCount;
                    camera.targetTexture = null;
                    if (flashlight != null && !flashlight.IsOn)
                        Assert.That(flashlight.TryToggle(), Is.True, "Use the collected gameplay flashlight for the video");
                }
                if (ai.State != Subject017State.Caught)
                    camera.transform.rotation = Quaternion.LookRotation(aim - camera.transform.position);
                if ((Time.frameCount - firstCapture) % 3 != 0) return;
                int index = rows.Count - 1;
                var root = ai.Motor.transform.position;
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, index.ToString("D4") + ".png"));
                rows.Add(FormattableString.Invariant($"{index},{Time.frameCount},{Time.time:F4},{ai.State},{ai.Motor.Stage},{root.x:F4},{root.z:F4},{ai.ConfirmedHits}"));
            };
            try
            {
                yield return scenario;
                for (int i = 0; i < 18; i++) yield return Frame();
                Assert.That(rows.Count, Is.GreaterThan(20));
            }
            finally
            {
                room304FrameObserver = null;
                if (camera != null) camera.targetTexture = target;
                File.WriteAllLines(Path.Combine(folder, "Frames.csv"), rows);
            }
        }

        [UnityTest,Timeout(1200000)]
        public IEnumerator Room304CombatVideoRecordsHit()
        {
            yield return CaptureCombat("Hit", Room304HistoricalPositionCatchesOnPhysicalContact());
        }

        [UnityTest,Timeout(600000)]
        public IEnumerator Room304CombatVideoRecordsEscapeFrom303()
        {
            yield return CaptureCombat("Escape", RealWindupEscapeMissesAndRecoversWithoutGameOver());
        }
        IEnumerator Sidestep303()
        {
            yield return Reach303();
            yield return WaitUntil(()=>ai.State==Subject017State.Attack,9000,"Wait for visible wind-up");
            Assert.That(ai.ConfirmedHits,Is.Zero);
            yield return Walk(9,8,3.2f,5);
            yield return WaitUntil(()=>ai.State==Subject017State.Recovery,600,"Sidestep leaves the claw volume");
            for(int i=0;i<86;i++)yield return Frame();
            Assert.That(ai.State,Is.EqualTo(Subject017State.Recovery));
            Assert.That(ai.AttackMisses,Is.EqualTo(1));
            Assert.That(ai.ConfirmedHits,Is.Zero);
            Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            RecordCombat();
        }

        [UnityTest,Timeout(600000)]
        public IEnumerator Room304CombatVideoRecordsSidestepFrom303()
        {
            yield return CaptureCombat("Sidestep", Sidestep303());
        }

    }
}
#endif
