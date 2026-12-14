using System;
using System.Collections.Generic;
using System.Linq;

namespace TheLastShift.Progression
{
    public sealed class EvidenceRecord
    {
        public string runId, missionId, eventId, criterionId, result, executionMode;
    }
    public sealed class CriterionResult
    {
        public string id, objective, requiredEvidence, status, feedback, executionMode;
        public int maxPoints;
        public int? earnedPoints;
        public string[] observedEvents;
    }
    public sealed class CompetencyResult
    {
        public string category, status;
        public int rubricMaximum=100, assessedMaximum, coveragePercent;
        public int? earnedPoints;
        public double? normalizedAssessedScore;
        public CriterionResult[] criteria;
    }
    public sealed class LearningReport
    {
        public int schemaVersion=1;
        public string rubricVersion="echo-v2.1",runId,gameVersion,platform,executionMode,completionStatus;
        public DateTime startedUtc,completedUtc;
        public double elapsedSeconds,activeWorldSeconds;
        public string[] completedMissions;
        public System.Collections.Generic.SortedDictionary<string,int> hintRequests;
        public int hintRequestCount;
        public string recognitionStatus,arStatus,modelVersion;
        public EvidenceRecord[] evidence;
        public CompetencyResult[] competencies;
    }
    public static class LearningAssessment
    {
        private sealed class Rule
        {
            public readonly string id, group, objective, success, failure;
            public readonly int maximum;
            public Rule(string id,string group,int max,string objective,string success,string failure=null)
            { this.id=id;this.group=group;maximum=max;this.objective=objective;this.success=success;this.failure=failure; }
        }
        private static readonly Rule[] rules={
            new Rule("STEM-01","STEM",25,"Lắp đúng hai nhánh cầu chì và khởi động máy phát.","power_restored","fuse_slot_rejected"),
            new Rule("STEM-02","STEM",25,"Xác minh chức năng nguồn và lắp pin đúng cực.","object_function_verified","source_rejected"),
            new Rule("STEM-03","STEM",30,"Nối hai dây, đóng công tắc và kiểm tra mạch.","circuit_recovery","circuit_test_failed"),
            new Rule("STEM-04","STEM",20,"Hoàn tất câu đố mạch AR trên marker thật.","ar_circuit_verified"),
            new Rule("LOG-01","Logic",40,"Chọn ngày và tháng sự cố, áp dụng DDMM.","date_rule_verified","date_field_rejected"),
            new Rule("LOG-02","Logic",60,"Ghép lời kể 301 với nhãn chu kỳ 303 và xác minh.","analysis_verified","pair_rejected"),
            new Rule("AI-01","AI Literacy",50,"Đối chiếu và đánh giá dự đoán từ inference thật.","prediction_reviewed","prediction_reviewed_incorrect"),
            new Rule("AI-02","AI Literacy",50,"Kiểm tra chức năng độc lập để xác nhận hoặc sửa nhận định.","prediction_cross_checked","prediction_cross_checked_incorrect")
        };
        public static CompetencyResult[] Score(string runId,RecoveryMode mode,IEnumerable<EvidenceRecord> source)
        {
            var events=source.Where(e=>e!=null && e.runId==runId && e.executionMode==mode.ToString()).ToArray();
            var groups=new List<CompetencyResult>();
            foreach(var grouping in rules.GroupBy(r=>r.group))
            {
                var group=new CompetencyResult{category=grouping.Key};
                var criteria=new List<CriterionResult>();int earned=0;
                foreach(var r in grouping)
                {
                    var success=r.id=="STEM-03"?r.success+"/"+mode:r.success;
                    bool Has(string id)=>events.Any(e=>e.eventId==id && e.result=="verified");
                    bool passed=events.Any(e=>e.criterionId==r.id && e.eventId==success && e.result=="verified");
                    if(r.id=="STEM-02")passed&=Has("battery_polarity_correct");
                    // PCScanner chỉ ghi ar_circuit_verified khi điện thoại gửi circuit.completed hợp lệ.
                    if(r.id=="STEM-04")passed&=mode is RecoveryMode.AndroidTechnology or RecoveryMode.PCScanner;
                    if(r.group=="AI Literacy")passed&=Has("recognition_accepted");
                    bool attempted=r.failure!=null && events.Any(e=>e.criterionId==r.id && e.eventId==r.failure && e.result=="incorrect");
                    if(r.group=="AI Literacy")attempted&=Has("recognition_accepted");
                    bool assessed=passed||attempted;
                    var c=new CriterionResult{id=r.id,objective=r.objective,maxPoints=r.maximum,
                        executionMode=mode.ToString(),requiredEvidence=success+(r.id=="STEM-02"?" + battery_polarity_correct":r.group=="AI Literacy"?" + recognition_accepted":""),
                        status=assessed?"Assessed":"Not Assessed",earnedPoints=assessed?(passed?r.maximum:0):(int?)null,
                        observedEvents=events.Where(e=>e.criterionId==r.id && (e.eventId==success || e.eventId==r.failure)).Select(e=>e.eventId).Distinct().ToArray(),
                        feedback=passed?"Đã xác minh thao tác.":attempted?"Đã thử; chưa có lần sửa đúng được xác minh.":"Chưa có bằng chứng đủ điều kiện."};
                    criteria.Add(c);if(assessed){group.assessedMaximum+=r.maximum;earned+=c.earnedPoints.Value;}
                }
                group.criteria=criteria.ToArray();group.coveragePercent=group.assessedMaximum;
                group.status=group.assessedMaximum==0?"Not Assessed":group.assessedMaximum==100?"Assessed":"Partially assessed";
                if(group.assessedMaximum>0){group.earnedPoints=earned;group.normalizedAssessedScore=100.0*earned/group.assessedMaximum;}
                groups.Add(group);
            }
            return groups.ToArray();
        }
    }
}
