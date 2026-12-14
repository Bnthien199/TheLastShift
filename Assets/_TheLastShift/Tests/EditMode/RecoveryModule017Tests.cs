using NUnit.Framework;
using System.Reflection;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public class RecoveryModule017Tests
    {
        sealed class Provider : IRecoveryModule, IRecoveryCameraHost
        {
            public string UnavailableReason { get; set; }
            public IRecoveryCameraHost CameraHost => this;
            public ModuleTicket Ticket;
            public int Opens, Starts;
            public CameraReleaseScope Scope;
            public void Start(ModuleTicket t, IRecoveryCallbacks cb) { Ticket=t; Starts++; }
            public void RequestPermission(ModuleTicket t,IRecoveryCallbacks cb) { Ticket=t; Opens++; }
            public void Release(ModuleTicket t, CameraReleaseScope scope,IRecoveryCallbacks cb) { Scope=scope; }
        }

        Provider provider;
        MissionRun run;
        RecoveryModuleFlow flow;
        double clock;
        RecoveryCameraGate gate;
        [SetUp] public void Setup()
        {
            run=new MissionRun(RecoveryMode.AndroidTechnology);
            var observe=typeof(MissionRun).GetMethod("Observe",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(var id in new[]{"flashlight","security_shift_101","security_keycard","fuse_01","fuse_02","power_restored","patient_echo_017","keypad_solved"})
                observe.Invoke(run,new object[]{id});
            provider=new Provider();
            gate=new RecoveryCameraGate();
            flow=new RecoveryModuleFlow(run,gate,()=>true,()=>clock);
            flow.Configure(provider,provider);
            Assert.IsTrue(flow.Begin(run.BeginRecovery()));
        }
        [TearDown] public void TearDown() => flow.Dispose();
        static ModuleEnvelope Envelope(ModuleTicket t) => new ModuleEnvelope {
            ContractVersion=t.Version,RunId=t.RunId,RequestId=t.RequestId,MissionId=t.MissionId,
            AttemptId=t.LeaseId,Mode=t.Mode,ResultStatus=RecoveryStatus.Completed };
        RecognitionObservation Observe(string id) => new RecognitionObservation {
            Envelope=Envelope(provider.Ticket),ClassId=id,ModelVersion="qa",Confidence=.01f,Validated=true };
        void StartRecognition() { flow.ConfirmSheet(); Assert.IsTrue(flow.Permission(provider.Ticket,true)); }
        void StartTransfer()
        {
            StartRecognition();
            Assert.IsTrue(flow.Recognition(provider.Ticket,Observe("battery_aa")));
            Assert.IsFalse(flow.VerifyFunction(false));
            Assert.IsTrue(flow.VerifyFunction(true));
            Assert.AreEqual(CameraReleaseScope.StopInferenceFrames,provider.Scope);
        }
        [Test] public void CompletedCircuitWaitsForBothAcknowledgements()
        {
            StartTransfer();
            var old=provider.Ticket;
            Assert.IsFalse(flow.ReleaseAcknowledged(old,CameraReleaseScope.EndPhysicalSession,true));
            Assert.IsTrue(flow.ReleaseAcknowledged(old,provider.Scope,true));
            Assert.AreEqual(1,provider.Opens);
            Assert.AreEqual(2,provider.Starts);
            Assert.AreNotSame(old,provider.Ticket);
            Assert.IsFalse(flow.ReleaseAcknowledged(old,CameraReleaseScope.StopInferenceFrames,true));
            var result=new CircuitObservation {Envelope=Envelope(provider.Ticket),MarkerTracked=true,BatteryPlaced=true,
                CorrectPolarity=true,WiresConnected=true,SwitchClosed=true,CircuitPassed=true};
            Assert.IsTrue(flow.Circuit(provider.Ticket,result));
            Assert.IsFalse(run.Authorized301);
            Assert.IsFalse(flow.Circuit(provider.Ticket,result));
            Assert.IsTrue(flow.ReleaseAcknowledged(provider.Ticket,provider.Scope,true));
            Assert.IsTrue(run.Authorized301);
            Assert.IsFalse(run.CanOpen205);
            Assert.IsFalse(flow.ReleaseAcknowledged(provider.Ticket,provider.Scope,true));
        }
        [TestCase("unknown","UnknownObject")]
        [TestCase("key","WrongObject")]
        public void RejectedObjectCancelsWithoutEvidence(string id,string code)
        {
            StartRecognition();
            Assert.IsFalse(flow.Recognition(provider.Ticket,Observe(id)));
            Assert.AreEqual(code,flow.ErrorCode);
            Assert.IsTrue(flow.ReleaseAcknowledged(provider.Ticket,provider.Scope,true));
            Assert.IsFalse(run.Authorized301);
        }
        [Test] public void StaleEnvelopeDoesNotConsumeLiveRequest()
        {
            StartRecognition(); var result=Observe("battery_aa"); result.Envelope.AttemptId="old";
            Assert.IsFalse(flow.Recognition(provider.Ticket,result));
            Assert.AreEqual(RecoveryPhase.Recognition,flow.Phase);
        }
        [Test] public void TimeoutDuringTransferRequiresPhysicalClosure()
        {
            StartTransfer(); clock+=11; flow.Tick();
            Assert.AreEqual(RecoveryPhase.CameraError,flow.Phase);
            flow.RetryRelease();
            Assert.IsFalse(flow.ReleaseAcknowledged(provider.Ticket,CameraReleaseScope.StopInferenceFrames,true));
            Assert.IsTrue(flow.ReleaseAcknowledged(provider.Ticket,CameraReleaseScope.EndPhysicalSession,true));
            Assert.IsFalse(flow.Holding);
            Assert.IsFalse(run.Authorized301);
        }
        [Test] public void SceneUnloadAcceptsOnlyCleanup()
        {
            StartTransfer(); flow.Dispose();
            Assert.IsFalse(flow.ReleaseAcknowledged(provider.Ticket,CameraReleaseScope.StopInferenceFrames,true));
            Assert.IsTrue(flow.ReleaseAcknowledged(provider.Ticket,CameraReleaseScope.EndPhysicalSession,true));
            Assert.IsFalse(run.Authorized301);
        }
        [Test] public void OtherRunCannotAcquireDeviceWhilePhysicalAckIsPending()
        {
            StartRecognition();
            flow.Dispose();
            var next=new MissionRun(RecoveryMode.AndroidTechnology);
            var observe=typeof(MissionRun).GetMethod("Observe",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(var id in new[]{"flashlight","security_shift_101","security_keycard","fuse_01","fuse_02","power_restored","patient_echo_017","keypad_solved"})
                observe.Invoke(next,new object[]{id});
            using(var second=new RecoveryModuleFlow(next,gate,()=>true,()=>clock))
            {
                var secondHost=new Provider();
                second.Configure(secondHost,secondHost);
                Assert.IsTrue(second.Begin(next.BeginRecovery()));
                second.ConfirmSheet();
                Assert.AreEqual("CameraBusy",second.ErrorCode);
                Assert.AreEqual(0,secondHost.Opens);
                Assert.IsTrue(flow.ReleaseAcknowledged(provider.Ticket,CameraReleaseScope.EndPhysicalSession,true));
                Assert.IsTrue(second.Begin(next.BeginRecovery()));
                second.ConfirmSheet();
                Assert.AreEqual(1,secondHost.Opens);
                Assert.IsFalse(second.Permission(provider.Ticket,true));
                Assert.IsFalse(next.Authorized301);
                second.Cancel();
                second.ReleaseAcknowledged(secondHost.Ticket,CameraReleaseScope.EndPhysicalSession,true);
            }
        }
        [Test] public void MeasureRejectedCallbackProcessing()
        {
            StartRecognition();
            var invalid=Observe("battery_aa");
            invalid.Envelope.RequestId="expired";
            var t=provider.Ticket;
            flow.Recognition(t,invalid);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int accepted=0;
            for(int i=0;i<10000;i++) if(flow.Recognition(t,invalid)) accepted++;
            timer.Stop();
            TestContext.WriteLine("10000 stale recognition callbacks, elapsed ms = "+timer.Elapsed.TotalMilliseconds);
            Assert.AreEqual(0,accepted);
            Assert.AreEqual(RecoveryPhase.Recognition,flow.Phase);
        }
        [Test] public void MarkerAloneIsInsufficient()
        {
            StartTransfer();flow.ReleaseAcknowledged(provider.Ticket,provider.Scope,true);
            Assert.IsFalse(flow.Circuit(provider.Ticket,new CircuitObservation{Envelope=Envelope(provider.Ticket),MarkerTracked=true}));
            Assert.AreEqual("IncompleteCircuit",flow.ErrorCode);
        }
        [Test] public void DeniedPermissionDoesNotStartDriver()
        {
            flow.ConfirmSheet();flow.Permission(provider.Ticket,false);
            Assert.AreEqual(0,provider.Starts);
            Assert.AreEqual("CameraPermissionDenied",flow.ErrorCode);
        }
        [Test] public void UnsupportedDeviceDoesNotRequestCamera()
        {
            provider.UnavailableReason="ARCoreUnsupported";flow.ConfirmSheet();
            Assert.AreEqual(0,provider.Opens);
            Assert.AreEqual(RecoveryPhase.Cancelled,flow.Phase);
        }
    }
}