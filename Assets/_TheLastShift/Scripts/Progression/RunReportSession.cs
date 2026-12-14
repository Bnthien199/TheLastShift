using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TheLastShift.Progression
{
    public sealed class RunReportSession : IDisposable
    {
        private readonly MissionRun run;
        public readonly LearningReportStore Store;
        private readonly SortedDictionary<string,int> hints=new SortedDictionary<string,int>(StringComparer.Ordinal);
        private readonly DateTime started=DateTime.UtcNow;
        private readonly double startClock=Time.realtimeSinceStartupAsDouble, startWorld=Time.timeAsDouble;
        public LearningReport Snapshot { get; private set; }
        public bool Saved {get;private set;}
        public string SaveError {get;private set;}
        public RunReportSession(MissionRun run,LearningReportStore store)
        {this.run=run;Store=store;run.RunFinished+=Finish;}
        internal void Hint(string key)
        {
            if(Snapshot!=null || string.IsNullOrEmpty(key))return;
            hints.TryGetValue(key,out int count);hints[key]=count+1;
        }
        private void Finish(string id)
        {
            if(id!=run.RunId || Snapshot!=null || !run.Done(MissionStage.FinalReport))return;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var evidence=run.LearningActions.Select(a=>new EvidenceRecord{runId=a.RunId,executionMode=a.ExecutionMode.ToString(),missionId=a.MissionId,eventId=a.EventId,criterionId=a.CriterionId,result=a.ActionResult}).ToArray();
            var scores=LearningAssessment.Score(id,run.Mode,evidence);
            double scoreMs=timer.Elapsed.TotalMilliseconds;
            Snapshot=new LearningReport{runId=id,gameVersion=Application.version,platform=Application.platform.ToString(),
                executionMode=run.Mode.ToString(),completionStatus="Completed",startedUtc=started,completedUtc=DateTime.UtcNow,
                elapsedSeconds=Time.realtimeSinceStartupAsDouble-startClock,activeWorldSeconds=Time.timeAsDouble-startWorld,
                completedMissions=Enum.GetNames(typeof(MissionStage)),hintRequests=new SortedDictionary<string,int>(hints),hintRequestCount=hints.Values.Sum(),
                recognitionStatus=run.Has("recognition_accepted")?"Validated":"Not observed",arStatus=run.Has("ar_circuit_verified")?"Validated":"Not observed",
                modelVersion=run.AssessedModelVersion,evidence=evidence,competencies=scores};
            double snapshotMs=timer.Elapsed.TotalMilliseconds;
            Save();Debug.Log(FormattableString.Invariant($"REPORT016 scoreAndEvidenceMs={scoreMs:F2} snapshotTotalMs={snapshotMs:F2} saveAndReadMs={timer.Elapsed.TotalMilliseconds-snapshotMs:F2} saved={Saved}"));
        }
        public void Save()
        {
            if(Snapshot==null || Saved)return;
            try{Snapshot=Store.Save(Snapshot);Saved=true;SaveError=null;}
            catch(Exception e){SaveError="Lưu thất bại. Kiểm tra quyền ghi và dung lượng rồi thử lại.";Debug.LogWarning("LearningReport: "+e.GetType().Name);}
        }
        public void Dispose(){run.RunFinished-=Finish;}
    }
}
