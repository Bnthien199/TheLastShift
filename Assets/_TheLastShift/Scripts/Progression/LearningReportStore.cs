using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace TheLastShift.Progression
{
    public sealed class LearningReportStore
    {
        private static readonly bool IncludesPlayerTests=AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name=="TheLastShift.PlayModeTests");
        public static LearningReportStore ForPlayer()=>new LearningReportStore(Path.Combine(Application.persistentDataPath,
            !Application.isEditor && IncludesPlayerTests?"TestLearningReports":Application.isEditor?"EditorLearningReports":"LearningReports"));
        public readonly string DirectoryPath;
        public LearningReportStore(string directory){DirectoryPath=directory;}
        public string PathFor(string id)
        {
            if(!Guid.TryParseExact(id,"N",out _))throw new InvalidDataException("Mã lượt chơi không hợp lệ.");
            return Path.Combine(DirectoryPath,id+".json");
        }
        private static void Validate(LearningReport r,string expected)
        {
            if(r==null || r.schemaVersion!=1 || r.rubricVersion!="echo-v2.1" || r.runId!=expected || r.completionStatus!="Completed"
              || !Enum.TryParse<RecoveryMode>(r.executionMode,out var mode) || !Enum.IsDefined(typeof(RecoveryMode),mode)
              || r.completedMissions==null || !r.completedMissions.SequenceEqual(Enum.GetNames(typeof(MissionStage)))
              || r.evidence==null || r.evidence.Any(e=>e==null || e.runId!=expected || e.executionMode!=r.executionMode)
              || r.hintRequests==null || r.hintRequests.Values.Any(count=>count<=0) || r.hintRequestCount!=r.hintRequests.Values.Sum() || r.competencies==null
              || r.startedUtc==default || r.completedUtc==default || r.elapsedSeconds<0 || r.activeWorldSeconds<0)
                throw new InvalidDataException("Báo cáo thiếu dữ liệu hoặc sai phiên bản.");
            var calculated=LearningAssessment.Score(expected,mode,r.evidence);
            if(!JToken.DeepEquals(JToken.FromObject(calculated),JToken.FromObject(r.competencies)))
                throw new InvalidDataException("Kết quả không khớp bằng chứng.");
        }
        public LearningReport Read(string id) => ReadValidated(PathFor(id), id);

        private static LearningReport ReadValidated(string path, string id)
        {
            if(new FileInfo(path).Length>4*1024*1024)throw new InvalidDataException("Tệp quá lớn.");
            var json=JObject.Parse(File.ReadAllText(path));
            if(json.Value<int?>("schemaVersion")!=1 || json.Value<string>("rubricVersion")!="echo-v2.1")
                throw new InvalidDataException("Phiên bản báo cáo không được hỗ trợ.");
            var report=json.ToObject<LearningReport>();
            Validate(report,id);return report;
        }
        public LearningReport Save(LearningReport report)
        {
            string path=PathFor(report.runId);
            Directory.CreateDirectory(DirectoryPath);
            if(File.Exists(path))
            {
                Validate(report,report.runId);
                return Read(report.runId);
            }
            var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                var bytes=new UTF8Encoding(false).GetBytes(JsonConvert.SerializeObject(report,Formatting.Indented));
                using(var fs=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){fs.Write(bytes,0,bytes.Length);fs.Flush(true);}
                // Verify the durable bytes before publishing the same file by atomic rename.
                var verified = ReadValidated(temp, report.runId);
                try{File.Move(temp,path);}catch(IOException) when(File.Exists(path)){return Read(report.runId);}
                return verified;
            }
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public LearningReport Latest(out string warning)
        {
            warning=null;
            try
            {
                if(!Directory.Exists(DirectoryPath))return null;
                foreach(var f in new DirectoryInfo(DirectoryPath).EnumerateFiles("*.json").OrderByDescending(f=>f.LastWriteTimeUtc))
                {
                    try{return Read(Path.GetFileNameWithoutExtension(f.Name));}
                    catch(Exception){warning="Có báo cáo cục bộ không đọc được.";}
                }
            }
            catch(Exception){warning="Không truy cập được thư mục báo cáo.";}
            return null;
        }
    }
}
