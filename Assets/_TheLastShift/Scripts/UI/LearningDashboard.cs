using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TheLastShift.Progression;

namespace TheLastShift.UI
{
    public sealed class LearningDashboard
    {
        private readonly RectTransform root,content;
        private readonly Text body,heading;
        private readonly ScrollRect scroll;
        private readonly LearningReport report;
        private readonly RunReportSession session;
        private readonly Font font;
        private readonly Button retrySave;
        private readonly Button[] tabs=new Button[3];
        private static readonly string[] titles={"Tổng quan","Kết quả học tập","Nhiệm vụ"};
        public bool Visible=>root && root.gameObject.activeSelf;
        public LearningDashboard(Transform parent,Font font,LearningReport report,RunReportSession session,Action menu,Action play,Action credits=null)
        {
            this.font=font;this.report=report;this.session=session;
            root=(RectTransform)EchoDossierLayout.Block(parent,"LearningDashboard",EchoDossierLayout.Deep,1920,1080,0,0).transform;
            root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;root.GetComponent<Image>().raycastTarget=true;
            var card=EchoDossierLayout.Block(root,"Report",EchoDossierLayout.Paper,1370,858,0,0).transform;
            EchoDossierLayout.Label(card,font,"Title","ECHO  /  Báo cáo học tập",38,1250,60,0,362,EchoUIStyle.Ink);
            for(int i=0;i<3;i++){int j=i;tabs[i]=ButtonAt(card,"Tab"+i,titles[i],370,(i-1)*406,273,()=>Select(j));}
            heading=EchoDossierLayout.Label(card,font,"Section","",28,1200,50,0,195,EchoUIStyle.Ink);
            var viewport=EchoDossierLayout.Block(card,"Reader",EchoDossierLayout.Deep,1240,420,0,-47);
            viewport.raycastTarget=true;viewport.gameObject.AddComponent<RectMask2D>();
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport.rectTransform;
            content=EchoDossierLayout.Rect(viewport.transform,"Content",1210,420,0,0);
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
            body=EchoDossierLayout.Label(content,font,"Text","",25,1160,410,0,0,EchoUIStyle.Ink,TextAnchor.UpperLeft);
            body.rectTransform.anchorMin=body.rectTransform.anchorMax=body.rectTransform.pivot=new Vector2(.5f,1);
            body.rectTransform.anchoredPosition=new Vector2(0,-14);body.supportRichText=false;
            scroll.content=content;scroll.horizontal=false;scroll.scrollSensitivity=48;scroll.movementType=ScrollRect.MovementType.Clamped;
            ButtonAt(card,"Menu","Menu chính",240,-460,-343,menu);
            ButtonAt(card,"NewRun","Chơi lại từ 101",260,-178,-343,play);
            if(credits!=null)ButtonAt(card,"Credits","Danh đề",220,108,-343,credits);
            retrySave=ButtonAt(card,"RetrySave","Thử lưu lại",220,445,-343,()=>{session?.Save();Select(2);});
            Open();
        }
        private Button ButtonAt(Transform parent,string id,string title,int w,int x,int y,Action action)
        {
            var img=EchoDossierLayout.Block(parent,id,EchoDossierLayout.Field,w,56,x,y);img.raycastTarget=true;
            var button=img.gameObject.AddComponent<Button>();button.targetGraphic=img;
            EchoDossierLayout.Label(img.transform,font,"Label",title,24,w-12,54,0,0,EchoUIStyle.Ink,TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>action());return button;
        }
        public void Open(){root.SetAsLastSibling();root.gameObject.SetActive(true);Select(0);if(EventSystem.current)EventSystem.current.SetSelectedGameObject(tabs[0].gameObject);}
        public void Hide()=>root.gameObject.SetActive(false);
        private void Select(int tab)
        {
            for(int i=0;i<3;i++)tabs[i].image.color=i==tab?new Color32(61,93,77,255):EchoDossierLayout.Field;
            var text=new StringBuilder();heading.text=titles[tab];
            if(tab==0)
            {
                text.AppendLine("Đã hoàn thành ca trực  ·  "+report.completedMissions.Length+"/7 chặng");
                text.AppendLine("Thời lượng lượt: "+TimeSpan.FromSeconds(report.elapsedSeconds).ToString(@"hh\:mm\:ss")+"   ·   "+report.platform+" / "+report.executionMode);
                text.AppendLine("Kết thúc: "+report.completedUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm")+"   ·   Lượt "+report.runId.Substring(0,8));
                foreach(var g in report.competencies)
                    text.Append("\n").Append(g.category).Append("  ·  ").Append(g.assessedMaximum==0?"Chưa đánh giá":g.earnedPoints+"/"+g.assessedMaximum+" điểm quan sát  ·  "+g.normalizedAssessedScore.Value.ToString("0.#")+"/100 trên phần đã đánh giá").Append("  ·  Bao phủ ").Append(g.coveragePercent).Append("%");
            }
            else if(tab==1)
            {
                foreach(var g in report.competencies)foreach(var c in g.criteria)
                {
                    text.AppendLine(c.id+"   "+c.objective);
                    text.AppendLine((c.earnedPoints.HasValue?c.earnedPoints+"/"+c.maxPoints+" điểm":"Chưa đánh giá (Not Assessed)")+"  ·  "+c.feedback);
                    if(c.observedEvents.Length>0)text.AppendLine("Bằng chứng: "+string.Join(", ",c.observedEvents));text.AppendLine();
                }
            }
            else
            {
                foreach(var stage in report.completedMissions)text.AppendLine("Hoàn thành   ·   "+stage);
                text.AppendLine("\nLượt yêu cầu gợi ý: "+report.hintRequestCount);
                foreach(var pair in report.hintRequests)text.AppendLine(pair.Key+"   × "+pair.Value);
                text.AppendLine("\nPhương thức: "+report.executionMode);
                text.AppendLine("Nhận diện: "+(report.recognitionStatus=="Validated"?"Đã xác minh":"Chưa quan sát")+"   ·   AR: "+(report.arStatus=="Validated"?"Đã xác minh":"Chưa quan sát"));
            }
            bool failed=session!=null && !session.Saved;
            retrySave.gameObject.SetActive(failed);
            text.Append("\n\n").Append(failed?session.SaveError:"Đã lưu báo cáo trên thiết bị.");
            body.text=text.ToString();float h=Mathf.Max(396,body.preferredHeight+10);
            body.rectTransform.sizeDelta=new Vector2(1160,h);content.sizeDelta=new Vector2(1210,h+27);
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
    }
}
