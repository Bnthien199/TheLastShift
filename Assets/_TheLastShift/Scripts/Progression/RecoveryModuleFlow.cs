using System;

namespace TheLastShift.Progression
{
    public sealed class RecoveryModuleFlow : IRecoveryCallbacks, IDisposable
    {
        private readonly MissionRun run;
        private readonly RecoveryCameraGate gate;
        private readonly Func<bool> suspended;
        private readonly Func<double> now;
        private IRecoveryModule dl,ar,driver;
        private IRecoveryCameraHost host;
        private RecoveryRequest request;
        private ModuleTicket lease;
        private double deadline;
        private CameraReleaseScope releaseScope;
        private bool aborted,disposed,functionVerified;
        private string model;
        private CircuitObservation circuitEvidence;
        public RecoveryPhase Phase {get;private set;}
        public string Status {get;private set;}="Chưa bắt đầu.";
        public RecognitionReadout? LastRecognition {get;private set;}
        public string ErrorCode {get;private set;}
        public bool Holding=>lease!=null;
        public event Action Changed;
        public RecoveryModuleFlow(MissionRun run,RecoveryCameraGate gate,Func<bool> suspended,Func<double> now)
        {
            this.run=run;this.gate=gate;this.suspended=suspended;this.now=now;
            run.RequestCancelled+=OnCancelled;
        }
        public bool Configure(IRecoveryModule recognition,IRecoveryModule circuit)
        {
            if(disposed || request!=null || Holding)return false;
            dl=recognition;ar=circuit;return true;
        }
        private void State(RecoveryPhase next,string message)
        {Phase=next;Status=message;Changed?.Invoke();}
        public bool Begin(RecoveryRequest r)
        {
            if(disposed || Holding || request!=null || !run.IsActiveRequest(r) || r.Mode!=RecoveryMode.AndroidTechnology || !suspended())return false;
            request=r;aborted=false;functionVerified=false;circuitEvidence=default;model=null;ErrorCode=null;LastRecognition=null;
            State(RecoveryPhase.Reading,"Đọc phiếu thiết bị 204 trước khi yêu cầu camera.");return true;
        }
        public void ConfirmSheet()
        {
            if(Phase!=RecoveryPhase.Reading || !Live())return;
            if(dl==null || ar==null){Cancel(dl==null?"ModelUnavailable":"ArUnavailable");return;}
            if(dl.CameraHost==null || !ReferenceEquals(dl.CameraHost,ar.CameraHost)){Cancel("CameraHostMismatch");return;}
            host=ar.CameraHost;
            if(!string.IsNullOrEmpty(dl.UnavailableReason)){Cancel(dl.UnavailableReason);return;}
            if(!string.IsNullOrEmpty(ar.UnavailableReason)){Cancel(ar.UnavailableReason);return;}
            Reserve(CameraConsumer.Recognition);
        }
        private bool Live()=>!disposed && !aborted && run.IsActiveRequest(request) && suspended();
        private void Reserve(CameraConsumer consumer)
        {
            if(!Live()){Cancel("SuspensionLost");return;}
            var next=new ModuleTicket(request,consumer);
            if(!gate.Reserve(next)){Cancel("CameraBusy");return;}
            lease=next;driver=consumer==CameraConsumer.Recognition?dl:ar;
            deadline=now()+45;
            State(RecoveryPhase.Permission,"Đang yêu cầu quyền camera.");
            try{host.RequestPermission(next,this);}catch(Exception){Fail(next,"CameraInitializationFailed");}
        }
        public bool Permission(ModuleTicket t,bool granted,string error=null)
        {
            if(t==null || lease!=t || Phase!=RecoveryPhase.Permission || !Live())return false;
            if(!granted){Cancel(error??"CameraPermissionDenied");return true;}
            if(!gate.Grant(t) || !run.AcquireCamera(request,true)){Cancel("CameraUnavailable");return false;}
            deadline=now()+60;
            State(t.Consumer==CameraConsumer.Recognition?RecoveryPhase.Recognition:RecoveryPhase.Circuit,
                t.Consumer==CameraConsumer.Recognition?"Đang chờ kết quả nhận diện.":"Đang chờ kiểm tra mạch trên marker.");
            try{driver.Start(t,this);}catch(Exception){Fail(t,"ModuleError");}
            return true;
        }
        public bool Recognition(ModuleTicket t,RecognitionObservation r)
        {
            if(t==null || t!=lease || Phase!=RecoveryPhase.Recognition || !Live())return false;
            if(!r.Envelope.BelongsTo(t) || !Completed(r.Envelope))return false;
            if(!r.Validated || string.IsNullOrWhiteSpace(r.ModelVersion) || r.ModelVersion.Length>80 ||
                float.IsNaN(r.Confidence) || float.IsInfinity(r.Confidence) || r.Confidence<0 || r.Confidence>1)
            {Cancel("RecognitionRejected");return false;}
            switch(r.ClassId)
            {
                case ScannerLabels.BatteryAA: case ScannerLabels.BatteryAAA: break;
                case ScannerLabels.Cable:case ScannerLabels.Key:case ScannerLabels.Flashlight:case ScannerLabels.PlasticCard:Cancel("WrongObject");return false;
                default:Cancel("UnknownObject");return false;
            }
            model=r.ModelVersion;LastRecognition=new RecognitionReadout(r.ClassId,r.Confidence,null,true,r.ModelVersion);
            State(RecoveryPhase.VerifyFunction,"Đã nhận diện "+ScannerLabels.DisplayName(r.ClassId)+" (AI tin cậy "+LastRecognition.Value.Percent+"%). Hãy đối chiếu chức năng với phiếu kỹ thuật.");return true;
        }
        private bool Completed(ModuleEnvelope message)
        {
            if(message.ResultStatus==RecoveryStatus.Completed)return true;
            if(message.ResultStatus==RecoveryStatus.Cancelled || message.ResultStatus==RecoveryStatus.Failed)Cancel(message.ErrorCode??message.ResultStatus.ToString());
            return false;
        }
        public bool VerifyFunction(bool suppliesPower)
        {
            if(Phase!=RecoveryPhase.VerifyFunction || !Live())return false;
            if(!suppliesPower){State(Phase,"Đối chiếu lại chức năng của pin với hai tiếp điểm trên thiết bị.");return false;}
            functionVerified=true;Release(CameraReleaseScope.StopInferenceFrames);return true;
        }
        public bool Circuit(ModuleTicket t,CircuitObservation result)
        {
            if(t==null || t!=lease || Phase!=RecoveryPhase.Circuit || !Live())return false;
            if(!result.Envelope.BelongsTo(t) || !Completed(result.Envelope))return false;
            if(!result.Complete || !functionVerified){Cancel("IncompleteCircuit");return false;}
            circuitEvidence=result;
            Release();return true;
        }
        public bool Fail(ModuleTicket t,string error)
        {
            if(t==null || t!=lease || aborted || Phase==RecoveryPhase.Releasing || Phase==RecoveryPhase.CameraError)return false;
            Cancel(error??"ModuleError");return true;
        }
        private void Release(CameraReleaseScope scope=CameraReleaseScope.EndPhysicalSession)
        {
            var t=lease;releaseScope=scope;gate.Releasing(t);deadline=now()+10;
            State(RecoveryPhase.Releasing,scope==CameraReleaseScope.StopInferenceFrames?"Chờ AR xác nhận đã ngắt luồng ảnh nhận diện.":"Chờ AR xác nhận đã đóng camera.");
            try{host.Release(t,scope,this);}catch(Exception){ReleaseAcknowledged(t,scope,false);}
        }
        public bool ReleaseAcknowledged(ModuleTicket t,CameraReleaseScope scope,bool released)
        {
            if(t==null || t!=lease || releaseScope!=scope || (Phase!=RecoveryPhase.Releasing && Phase!=RecoveryPhase.CameraError))return false;
            if(scope==CameraReleaseScope.StopInferenceFrames && released)
            {
                if(!Live()){Release();return true;}
                var next=new ModuleTicket(request,CameraConsumer.Circuit);
                if(!gate.Transfer(t,next))return false;
                run.ReleaseCamera(request);lease=next;driver=ar;deadline=now()+60;
                if(!gate.Grant(next) || !run.AcquireCamera(request,true)){Cancel("CameraUnavailable");return false;}
                State(RecoveryPhase.Circuit,"AR giữ camera. Lắp pin và kiểm tra mạch trên marker.");
                try{driver.Start(next,this);}catch(Exception){Fail(next,"ModuleError");}
                return true;
            }
            if(!gate.Released(t,released))return false;
            if(!released)
            {
                aborted=true;ErrorCode="CameraReleaseFailed";Invalidate();
                State(RecoveryPhase.CameraError,"Chưa xác minh camera đã nhả. Thử yêu cầu giải phóng lại.");return true;
            }
            run.ReleaseCamera(request);lease=null;driver=null;
            if(!Live()){FinishCancelled();return true;}
            if(t.Consumer!=CameraConsumer.Circuit){FinishCancelled();return true;}
            var r=request;request=null;
            // Model provenance alone does not establish either AI-literacy criterion.
            r.ModelVersion=model;
            bool ok=run.Submit(r,new RecoveryResult{Version=RecoveryRequest.Version,RunId=r.RunId,RequestId=r.RequestId,MissionId=RecoveryRequest.MissionId,
                Mode=r.Mode,Status=RecoveryStatus.Completed,BatteryAA=circuitEvidence.BatteryPlaced,FunctionVerified=functionVerified,Polarity=circuitEvidence.CorrectPolarity,Wired=circuitEvidence.WiresConnected,SwitchClosed=circuitEvidence.SwitchClosed,
                CircuitPassed=circuitEvidence.CircuitPassed,RecognitionAccepted=model!=null,MarkerTracked=circuitEvidence.MarkerTracked});
            State(ok?RecoveryPhase.Completed:RecoveryPhase.Cancelled,ok?"Mạch đã xác minh. Trạm 301 đã được cấp quyền.":"Yêu cầu không còn hiệu lực.");return true;
        }
        public void RetryRelease(){if(Phase==RecoveryPhase.CameraError && Holding)Release();}
        public void Tick()
        {
            if(!Holding)return;
            if(Phase==RecoveryPhase.Releasing && now()>=deadline){ReleaseAcknowledged(lease,releaseScope,false);return;}
            if(Phase==RecoveryPhase.CameraError || Phase==RecoveryPhase.Releasing)return;
            if(!Live())Cancel("SuspensionLost");
            else if(Phase!=RecoveryPhase.VerifyFunction && now()>=deadline)Cancel("ModuleTimeout");
        }
        private void OnCancelled(RecoveryRequest r){if(request==r && !aborted)Cancel("Cancelled");}
        private void Invalidate(){if(run.IsActiveRequest(request))run.Cancel();}
        public void Cancel(string error="Cancelled")
        {
            if(request==null || aborted)return;
            aborted=true;ErrorCode=error;Invalidate();
            if(!Holding)FinishCancelled();
            else if(releaseScope==CameraReleaseScope.StopInferenceFrames || (Phase!=RecoveryPhase.Releasing && Phase!=RecoveryPhase.CameraError))Release();
        }
        private void FinishCancelled()
        {
            Invalidate();request=null;
            State(RecoveryPhase.Cancelled,"Yêu cầu đã dừng · "+(ErrorCode??"Cancelled")+". Có thể trở lại console 204 để thử lại.");
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;Changed=null;run.RequestCancelled-=OnCancelled;Cancel("SceneUnloaded");
        }
    }
}
