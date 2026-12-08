using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TheLastShift.Tests
{
    public class RecoverySimulation017Tests
    {
        sealed class DelayedHost : IRecoveryModule, IRecoveryCameraHost
        {
            public string UnavailableReason => null;
            public IRecoveryCameraHost CameraHost => this;
            public ModuleTicket Pending;
            public void RequestPermission(ModuleTicket ticket,IRecoveryCallbacks callbacks) { Pending=ticket; }
            public void Start(ModuleTicket ticket,IRecoveryCallbacks callbacks) { Assert.Fail("Permission still pending"); }
            public void Release(ModuleTicket ticket,CameraReleaseScope scope,IRecoveryCallbacks callbacks)
            { Assert.AreEqual(CameraReleaseScope.EndPhysicalSession,scope); }
        }
        [UnityTest] public IEnumerator ModuleOverlayWaitsForReleaseThenRestoresPriorTimeScale()
        {
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            var core=Object.FindFirstObjectByType<GameProgressionManager>();
            var ui=Object.FindFirstObjectByType<UIStateManager>();
            var original=core.Missions;
            Assert.AreEqual(RecoveryMode.WindowsBench,original.Mode);
            Assert.IsNull(core.Modules);
            var run=new MissionRun(RecoveryMode.AndroidTechnology);
            var observe=typeof(MissionRun).GetMethod("Observe",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(var id in new[]{"flashlight","security_shift_101","security_keycard","fuse_01","fuse_02","power_restored","patient_echo_017","keypad_solved"})
                observe.Invoke(run,new object[]{id});
            var flow=new RecoveryModuleFlow(run,new RecoveryCameraGate(),()=>ui.State==UIState.Puzzle && Time.timeScale==0,()=>Time.realtimeSinceStartupAsDouble);
            var host=new DelayedHost();
            flow.Configure(host,host);
            var missions=typeof(GameProgressionManager).GetProperty("Missions");
            var modules=typeof(GameProgressionManager).GetProperty("Modules");
            var savedScale=Time.timeScale;
            try
            {
                missions.SetValue(core,run);modules.SetValue(core,flow);
                Time.timeScale=.65f;
                core.Workstation.OpenModules(run.BeginRecovery());
                Assert.AreEqual(RecoveryPhase.Reading,flow.Phase);
                flow.ConfirmSheet();
                Assert.IsNotNull(host.Pending);
                Assert.IsFalse(ui.HandleCancel());
                Assert.IsFalse(core.Hints.Open());
                Assert.AreEqual(UIState.Puzzle,ui.State);
                Assert.AreEqual(0,Time.timeScale);
                Assert.IsTrue(flow.ReleaseAcknowledged(host.Pending,CameraReleaseScope.EndPhysicalSession,true));
                yield return null; yield return null;
                Assert.AreEqual(UIState.Gameplay,ui.State);
                Assert.AreEqual(.65f,Time.timeScale);
                Assert.IsFalse(run.Authorized301);
            }
            finally
            {
                flow.Dispose();missions.SetValue(core,original);modules.SetValue(core,null);Time.timeScale=savedScale;
            }
        }
    }
}