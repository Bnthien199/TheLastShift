using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public class Learning016Tests
    {
        private const RecoveryMode Mode=RecoveryMode.WindowsBench;
        private static EvidenceRecord E(string run,string criterion,string id,string result="verified")=>
            new EvidenceRecord{runId=run,executionMode=Mode.ToString(),missionId="Investigation",criterionId=criterion,eventId=id,result=result};
        [Test] public void MissingWrongRetriedAndForeignAreDifferent()
        {
            var e=new List<EvidenceRecord>{E("old","LOG-01","date_rule_verified"),E("r",null,"keypad_solved"),E("r","LOG-01","date_field_rejected","incorrect")};
            var score=LearningAssessment.Score("r",Mode,e);
            Assert.That(score[2].normalizedAssessedScore,Is.Null);
            Assert.That(score[1].assessedMaximum,Is.EqualTo(40));Assert.That(score[1].earnedPoints,Is.EqualTo(0));
            Assert.That(score[1].criteria[1].earnedPoints,Is.Null);
            e.Add(E("r","LOG-01","date_rule_verified"));e.Add(e.Last());
            e.Add(E("r","STEM-04","ar_circuit_verified"));e.Add(E("r",null,"recognition_accepted"));
            score=LearningAssessment.Score("r",Mode,e);
            Assert.That(score[1].earnedPoints,Is.EqualTo(40));Assert.That(score[1].normalizedAssessedScore,Is.EqualTo(100));
            Assert.That(score[0].assessedMaximum,Is.Zero);Assert.That(score[2].assessedMaximum,Is.Zero);
        }
        [Test] public void AndroidReviewWaitsForValidatedMatchingRequest()
        {
            var run=new MissionRun(RecoveryMode.AndroidTechnology);
            var observe=typeof(MissionRun).GetMethod("Observe",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            foreach(var key in new[]{"flashlight","security_shift_101","security_keycard","fuse_01","fuse_02","power_restored","patient_echo_017","keypad_solved"})
                observe.Invoke(run,new object[]{key});
            var request=run.BeginRecovery();
            Assert.That(run.ReviewPrediction(request,"qa-model",true,true),Is.False);
            Assert.That(run.AcquireCamera(request,true),Is.True);
            Assert.That(run.ReviewPrediction(request,"qa-model",false,true),Is.True);
            Assert.That(run.LearningActions.Any(a=>a.CriterionId=="AI-01"),Is.False);
            run.ReleaseCamera(request);
            var result=MissionV2EditTests.Result(request);result.RecognitionAccepted=true;result.MarkerTracked=true;
            Assert.That(run.Submit(request,result),Is.True);
            Assert.That(run.ReviewPrediction(request,"qa-model",true,true),Is.False);
            Assert.That(run.AssessedModelVersion,Is.EqualTo("qa-model"));
            var events=run.LearningActions.Select(a=>new EvidenceRecord{runId=a.RunId,executionMode=a.ExecutionMode.ToString(),eventId=a.EventId,criterionId=a.CriterionId,result=a.ActionResult});
            var ai=LearningAssessment.Score(run.RunId,run.Mode,events)[2];
            Assert.That(ai.coveragePercent,Is.EqualTo(100));Assert.That(ai.earnedPoints,Is.EqualTo(50));
        }
        [Test] public void StoreSurvivesReopenAndRejectsInvalidInput()
        {
            var dir=Path.Combine(Path.GetTempPath(),"TLS016_"+Guid.NewGuid().ToString("N"));
            var store=new LearningReportStore(dir);string id=Guid.NewGuid().ToString("N");
            var e=new[]{E(id,"LOG-01","date_rule_verified")};
            var r=new LearningReport{runId=id,executionMode=Mode.ToString(),completionStatus="Completed",startedUtc=DateTime.UtcNow,completedUtc=DateTime.UtcNow,
                completedMissions=Enum.GetNames(typeof(MissionStage)),evidence=e,hintRequests=new SortedDictionary<string,int>(),competencies=LearningAssessment.Score(id,Mode,e)};
            try
            {
                store.Save(r);string bytes=File.ReadAllText(store.PathFor(id));store.Save(r);
                Assert.That(File.ReadAllText(store.PathFor(id)),Is.EqualTo(bytes));
                Assert.That(new LearningReportStore(dir).Latest(out _).runId,Is.EqualTo(id));
                r.completionStatus="Incomplete";Assert.Throws<InvalidDataException>(()=>store.Save(r));Assert.That(store.Read(id).completionStatus,Is.EqualTo("Completed"));
                var bad=Guid.NewGuid().ToString("N");File.WriteAllText(store.PathFor(bad),"{");
                Assert.Catch(()=>store.Read(bad));Assert.That(store.Latest(out _).runId,Is.EqualTo(id));
                Assert.Throws<InvalidDataException>(()=>store.Read("../invalid"));
                r.completionStatus="Completed";Assert.Catch(()=>new LearningReportStore(store.PathFor(id)).Save(r));
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
    }
}
