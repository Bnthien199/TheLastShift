using System;

namespace TheLastShift.Progression
{
    public enum RecoveryPhase { Idle, Reading, Permission, Recognition, VerifyFunction, Releasing, Circuit, CameraError, Cancelled, Completed }
    public enum CameraReleaseScope { StopInferenceFrames, EndPhysicalSession }
    public enum CameraConsumer { Recognition, Circuit }
    public enum CameraLeaseState { Available, Requested, RecognitionOwned, CircuitOwned, Releasing, Released, Error }

    // Immutable correlation envelope. A new lease is issued for each consumer.
    public sealed class ModuleTicket
    {
        public readonly int Version=RecoveryRequest.Version;
        public readonly string RunId,RequestId,MissionId=RecoveryRequest.MissionId,LeaseId=Guid.NewGuid().ToString("N");
        public readonly RecoveryMode Mode;
        public readonly CameraConsumer Consumer;
        internal ModuleTicket(RecoveryRequest request,CameraConsumer consumer)
        {RunId=request.RunId;RequestId=request.RequestId;Mode=request.Mode;Consumer=consumer;}
        public bool Matches(int version,string run,string mission,string request,string lease,RecoveryMode mode)
            =>Version==version && RunId==run && MissionId==mission && RequestId==request && LeaseId==lease && Mode==mode;
    }
    // Transport adapters map the member attemptId to the issued lease, preserving all parent IDs.
    public struct ModuleEnvelope
    {
        public int ContractVersion;
        public string RunId,MissionId,RequestId,AttemptId;
        public RecoveryMode Mode;
        public RecoveryStatus ResultStatus;
        public string ErrorCode;
        public bool BelongsTo(ModuleTicket t)=>t!=null && t.Matches(ContractVersion,RunId,MissionId,RequestId,AttemptId,Mode);
    }
    public struct RecognitionObservation
    {
        public ModuleEnvelope Envelope;
        public string ClassId,ModelVersion;
        public float Confidence;
        public bool Validated;
    }
    public struct CircuitObservation
    {
        public ModuleEnvelope Envelope;
        public bool MarkerTracked,BatteryPlaced,CorrectPolarity,WiresConnected,SwitchClosed,CircuitPassed;
        public bool Complete=>MarkerTracked && BatteryPlaced && CorrectPolarity && WiresConnected && SwitchClosed && CircuitPassed;
    }
    // Driver adapters dispatch notifications on the Unity main thread. Release must stop
    // both pending permission/initialization and any capture before acknowledging.
    public interface IRecoveryCallbacks
    {
        bool Permission(ModuleTicket ticket,bool granted,string error=null);
        bool Recognition(ModuleTicket ticket,RecognitionObservation result);
        bool Circuit(ModuleTicket ticket,CircuitObservation result);
        bool Fail(ModuleTicket ticket,string error);
        bool ReleaseAcknowledged(ModuleTicket ticket,CameraReleaseScope scope,bool released);
    }
    public interface IRecoveryCameraHost
    {
        void RequestPermission(ModuleTicket ticket,IRecoveryCallbacks callbacks);
        void Release(ModuleTicket ticket,CameraReleaseScope scope,IRecoveryCallbacks callbacks);
    }
    public interface IRecoveryModule
    {
        string UnavailableReason { get; }
        IRecoveryCameraHost CameraHost { get; }
        void Start(ModuleTicket ticket,IRecoveryCallbacks callbacks);
    }

    public sealed class RecoveryCameraGate
    {
        internal static readonly RecoveryCameraGate Device=new RecoveryCameraGate();
        private ModuleTicket owner;
        public CameraLeaseState State {get;private set;}
        internal bool Reserve(ModuleTicket t)
        {if(owner!=null)return false;owner=t;State=CameraLeaseState.Requested;return true;}
        internal bool Grant(ModuleTicket t)
        {
            if(t!=owner || State!=CameraLeaseState.Requested)return false;
            State=t.Consumer==CameraConsumer.Recognition?CameraLeaseState.RecognitionOwned:CameraLeaseState.CircuitOwned;return true;
        }
        internal void Releasing(ModuleTicket t){if(t==owner)State=CameraLeaseState.Releasing;}
        internal bool Transfer(ModuleTicket previous,ModuleTicket next)
        {
            if(owner!=previous || State!=CameraLeaseState.Releasing)return false;
            owner=next;State=CameraLeaseState.Requested;return true;
        }
        internal bool Released(ModuleTicket t,bool verified)
        {
            if(t==null || t!=owner || (State!=CameraLeaseState.Releasing && State!=CameraLeaseState.Error))return false;
            if(!verified){State=CameraLeaseState.Error;return true;}
            owner=null;State=CameraLeaseState.Released;return true;
        }
    }
}
