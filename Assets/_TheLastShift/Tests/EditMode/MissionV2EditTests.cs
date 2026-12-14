using NUnit.Framework;
using System.Reflection;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public class MissionV2EditTests
    {
        private static void Observe(MissionRun run, params string[] ids)
        {
            var method = typeof(MissionRun).GetMethod("Observe", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var id in ids) method.Invoke(run, new object[] { id });
        }
        private static MissionRun Recovery(RecoveryMode mode)
        {
            var run = new MissionRun(mode);
            Observe(run, "patient_echo_017", "evidence_303", "security_keycard", "fuse_01", "fuse_02", "power_restored");
            Assert.That(run.Done(MissionStage.PowerFailure), Is.False);
            Observe(run, "flashlight", "security_shift_101", "keypad_solved");
            return run;
        }
        public static RecoveryResult Result(RecoveryRequest request) => new RecoveryResult {
            Version = RecoveryRequest.Version, MissionId = RecoveryRequest.MissionId, RunId = request.RunId,
            Mode = request.Mode, RequestId = request.RequestId, Status = RecoveryStatus.Completed,
            BatteryAA = true, FunctionVerified = true, Polarity = true, Wired = true, SwitchClosed = true, CircuitPassed = true
        };
        [Test] public void EveryDependencyTerminatesAtNightShift()
        {
            foreach (MissionStage stage in System.Enum.GetValues(typeof(MissionStage)))
            {
                var visited = new System.Collections.Generic.HashSet<MissionStage>();
                MissionStage? current = stage;
                while (current.HasValue)
                {
                    Assert.That(visited.Add(current.Value), Is.True);
                    current = MissionRun.Dependency(current.Value);
                }
                Assert.That(visited.Contains(MissionStage.NightShift), Is.True);
            }
        }
        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        public void AndroidRequiresBothTechnologies(bool inference, bool marker, bool accepted)
        {
            var run = Recovery(RecoveryMode.AndroidTechnology);
            var request = run.BeginRecovery();
            Assert.That(run.Authorized301, Is.False);
            Assert.That(run.AcquireCamera(request, false), Is.False);
            Assert.That(run.AcquireCamera(request, true), Is.True);
            Assert.That(run.ReleaseCamera(request), Is.True);
            var result = Result(request);
            result.MarkerTracked = marker; result.RecognitionAccepted = inference;
            Assert.That(run.Submit(request, result), Is.EqualTo(accepted));
            Assert.That(run.Authorized301, Is.EqualTo(accepted));
            Assert.That(run.Submit(request, result), Is.False);
        }
        [Test] public void WindowsAndEarlyEvidence()
        {
            var run = Recovery(RecoveryMode.WindowsBench);
            var request = run.BeginRecovery();
            Assert.That(run.Submit(request, Result(request)), Is.True);
            Assert.That(run.Has("ar_circuit_verified") || run.Has("recognition_accepted"), Is.False);
            Assert.That(run.AcceptAnalysis(run.RunId,true), Is.False);
            typeof(MissionRun).GetMethod("UseStation", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(run,null);
            Assert.That(run.CanOpen205, Is.False);
            Assert.That(run.AcceptAnalysis(run.RunId,true), Is.True);
            Assert.That(run.CanOpen205, Is.True);
            int finishes = 0;
            run.RunFinished += id => { Assert.That(id, Is.EqualTo(run.RunId)); finishes++; };
            Observe(run,"isolation_unlocked","escape_key","exit_open");
            Assert.That(finishes,Is.Zero);
            Observe(run,"ending_started","ending_started");
            Assert.That(finishes,Is.EqualTo(1));
            Assert.That(run.Objective,Is.Empty);
        }
        [Test] public void IncompleteBenchOrWrongVersionNeverGrantsAccess()
        {
            var run = Recovery(RecoveryMode.WindowsBench);
            var request = run.BeginRecovery();
            var result = Result(request);
            result.Version++;
            Assert.That(run.Submit(request,result),Is.False);
            result.Version = RecoveryRequest.Version;
            result.CircuitPassed = false;
            Assert.That(run.Submit(request,result),Is.False);
            Assert.That(run.Authorized301,Is.False);
            Assert.That(run.BeginRecovery(),Is.Not.Null);
        }

        [Test] public void CancelledAndForeignRequestsCannotUnlock()
        {
            var run = Recovery(RecoveryMode.AndroidTechnology);
            var old = run.BeginRecovery();
            run.AcquireCamera(old,true);
            run.Cancel();
            Assert.That(run.BeginRecovery(), Is.Null);
            Assert.That(run.ReleaseCamera(old), Is.True);
            var next = run.BeginRecovery();
            Assert.That(run.Submit(old,Result(old)),Is.False);
            Assert.That(run.Submit(next,Result(old)),Is.False);
            var fresh = new MissionRun(run.Mode);
            Assert.That(fresh.RunId,Is.Not.EqualTo(run.RunId));
            Assert.That(fresh.Submit(old,Result(old)),Is.False);
            Assert.That(fresh.BeginRecovery(),Is.Null);
        }
    }
}
