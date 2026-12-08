using System;
using System.Collections.Generic;
using System.Text;
using TheLastShift.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    internal sealed class ResearchJournal
    {
        private readonly SmartHintView hints;
        private readonly GameProgressionManager core;
        private readonly RectTransform host;
        private readonly Font font;
        private readonly Func<bool> maintenanceRead;
        private readonly List<Button> rows=new List<Button>();
        private readonly List<string> names=new List<string>(), details=new List<string>();
        private readonly List<Button> controls=new List<Button>();
        private readonly Button[] tabs=new Button[4];
        private static readonly string[] tabNames={"Hồ sơ","Kiến thức","Nhiệm vụ","Gợi ý"};
        private static readonly string[] stages={"The Night Shift","Power Failure","ECHO Investigation","ECHO Power Recovery","Subject 017","The Last Escape","Final Report"};
        private RectTransform panel, listContent, bodyContent;
        private ScrollRect listScroll, bodyScroll;
        private Text caption, heading, body;
        private Button previous,next,close;
        private int tab,selected;
        internal bool ViewingHints=>Visible && tab==3;
        public bool Visible=>panel && panel.gameObject.activeSelf;
        internal ResearchJournal(SmartHintView hints,GameProgressionManager core,RectTransform host,Font font,Func<bool> maintenanceRead)
        { this.hints=hints;this.core=core;this.host=host;this.font=font;this.maintenanceRead=maintenanceRead; }

        internal void Show(bool fromHint)
        {
            if(!panel)Build();
            panel.gameObject.SetActive(true);
            OpenTab(fromHint?3:0);
            Focus(tabs[tab]);
        }
        internal void Hide(){if(panel)panel.gameObject.SetActive(false);}
        private static void Focus(Button b){if(b && EventSystem.current)EventSystem.current.SetSelectedGameObject(b.gameObject);}
        private Button ButtonAt(Transform parent,string id,string label,int w,int x,int y,Action action)
        {
            var image=EchoDossierLayout.Block(parent,id,EchoDossierLayout.Field,w,54,x,y);
            image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            EchoDossierLayout.Label(image.transform,font,"Label",label,23,w-18,52,0,0,EchoUIStyle.Ink,TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>action());return button;
        }
        private ScrollRect Scroll(string id,int width,int height,int x,out RectTransform content)
        {
            var image=EchoDossierLayout.Block(panel,id,EchoDossierLayout.Deep,width,height,x,-35);
            image.raycastTarget=true;
            var viewport=(RectTransform)image.transform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;
            content=EchoDossierLayout.Rect(viewport,"Content",width,height,0,0);
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;scroll.content=content;scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
            return scroll;
        }
        private void Build()
        {
            panel=(RectTransform)EchoDossierLayout.Block(host,"ResearchJournal",EchoDossierLayout.Paper,1240,790,0,0).transform;
            EchoDossierLayout.Label(panel,font,"Title","ECHO Research Journal",38,1100,60,0,331,EchoUIStyle.Ink);
            for(int i=0;i<4;i++){int index=i;tabs[i]=ButtonAt(panel,"Tab"+i,tabNames[i],276,-435+290*i,247,()=>{if(index==3 && tab!=3)hints.RequestHint();OpenTab(index);});}
            listScroll=Scroll("Records",414,420,-373,out listContent);
            bodyScroll=Scroll("Reader",730,420,220,out bodyContent);
            heading=EchoDossierLayout.Label(panel,font,"Heading","",26,722,38,220,197,EchoUIStyle.Ink);
            caption=EchoDossierLayout.Label(panel,font,"Section","",24,414,38,-373,197,EchoDossierLayout.Muted);
            body=EchoDossierLayout.Label(bodyContent,font,"Text","",26,674,360,0,0,EchoUIStyle.Ink,TextAnchor.UpperLeft);
            body.rectTransform.anchorMin=body.rectTransform.anchorMax=body.rectTransform.pivot=new Vector2(.5f,1);
            body.rectTransform.anchoredPosition=new Vector2(0,-20);
            previous=ButtonAt(panel,"Previous","Cấp trước",190,-155,-306,()=>hints.Step(hints.RequestId,-1));
            next=ButtonAt(panel,"Next","Cấp tiếp",190,55,-306,()=>hints.Step(hints.RequestId,1));
            close=ButtonAt(panel,"Close","Đóng   [Esc]",220,455,-306,()=>hints.Close());
            EchoDossierLayout.Label(panel,font,"ScrollInstruction","Cuộn để đọc",21,300,55,-415,-306,EchoDossierLayout.Muted);
        }
        private void OpenTab(int value)
        {
            tab=value;selected=0;
            if(tab==2)while(selected<stages.Length-1 && core.Missions.Done((MissionStage)selected))selected++;
            listScroll.StopMovement();listScroll.verticalNormalizedPosition=1;
            Refresh();
        }
        internal void Refresh()
        {
            if(!Visible)return;
            var run=core.Missions; names.Clear();details.Clear();
            foreach(var button in tabs)button.image.color=EchoDossierLayout.Field;
            tabs[tab].image.color=new Color32(56,88,77,255);
            if(tab<2)
            {
                foreach(var entry in JournalCatalog.Records)
                {
                    if(entry.Knowledge!=(tab==1) || !entry.Available(run,maintenanceRead(),core.Workstation.TechnicalSheetSeen))continue;
                    if(core.ReadJournalSource(entry,out var title,out var text))
                    { names.Add(title); details.Add(entry.Source+"\n\n"+text); }
                }
            }
            else if(tab==2)
            {
                int done=0;
                for(int i=0;i<stages.Length;i++)
                {
                    var stage=(MissionStage)i;var state=run.State(stage);
                    if(state==MissionState.Completed)done++;
                    string status=state==MissionState.Locked?"Chưa mở":state==MissionState.Completed?"Hoàn thành":"Đang thực hiện";
                    names.Add((i+1).ToString("00")+" · "+(state==MissionState.Locked?"Chưa mở":stages[i]));
                    var text=new StringBuilder(status);
                    if(state==MissionState.Available || state==MissionState.InProgress)text.Append("\n\n").Append(run.Objective);
                    if(state!=MissionState.Locked)
                    {
                        if(stage==MissionStage.Recovery && core.Modules!=null)text.Append("\n").Append(core.Modules.Status);
                        if(stage==MissionStage.Subject017)
                            text.Append(run.Authorized301?"\n\nTrạm 301 đã cấp quyền.":"")
                                .Append(run.Has("station_used")?" Đã truy xuất.":" Chưa truy xuất.")
                                .Append(run.Has("evidence_303")?"\nĐã thu nhãn chu kỳ 303.":"")
                                .Append(run.Has("analysis_verified")?" Đã xác minh liên hệ.":" Chưa xác minh liên hệ.");
                        if(stage==MissionStage.Escape && run.CanOpen205)text.Append("\n\nĐủ điều kiện sử dụng console 204.");
                        foreach(var record in JournalCatalog.Records)
                            if(!record.Knowledge && record.Mission==stage && record.Available(run,maintenanceRead(),core.Workstation.TechnicalSheetSeen) && core.ReadJournalSource(record,out var clue,out _))
                                text.Append("\n• ").Append(clue);
                        foreach(var action in run.LearningActions)
                            if(action.MissionId==stage.ToString() && action.RunId==run.RunId)
                                {
                                    var label=ActionLabel(action.EventId);
                                    if(label.Length>0)text.Append("\n").Append(label);
                                }
                    }
                    details.Add(text.ToString());
                }
                caption.text=done+" / 7 chặng hoàn thành";
            }
            else
            {
                var entry=hints.Current;
                if(entry!=null){names.Add(stages[(int)entry.Mission]);details.Add(hints.Content(entry,entry.Mission==MissionStage.FinalReport?3:hints.Level));}
            }
            if(tab!=2)caption.text=tab==3?"Gợi ý hiện tại":names.Count+" mục đã mở";
            selected=Mathf.Clamp(selected,0,Mathf.Max(0,names.Count-1));
            listContent.sizeDelta=new Vector2(414,Mathf.Max(420,names.Count*66+12));
            for(int i=0;i<names.Count;i++)
            {
                if(i==rows.Count)
                {
                    int index=i;var row=ButtonAt(listContent,"Record"+i,"",386,0,0,()=>Select(index));
                    var rect=(RectTransform)row.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);
                    rect.anchoredPosition=new Vector2(0,-34-i*66);
                    var label=row.GetComponentInChildren<Text>();label.resizeTextForBestFit=true;label.resizeTextMinSize=18;label.resizeTextMaxSize=23;
                    rows.Add(row);
                }
                rows[i].GetComponentInChildren<Text>(true).text=names[i];
            }
            for(int i=0;i<rows.Count;i++)rows[i].gameObject.SetActive(i<names.Count);
            bool steps=tab==3 && hints.Current!=null && hints.Current.Mission!=MissionStage.FinalReport;
            previous.gameObject.SetActive(steps);next.gameObject.SetActive(steps);
            previous.interactable=steps && hints.Level>1;next.interactable=steps && hints.Level<3;
            Select(selected);LinkControls();
        }
        private static string ActionLabel(string id)
        {
            switch(id)
            {
                case "date_rule_verified": return "Đã xác minh quy tắc ngày/tháng.";
                case "recognition_accepted": return "Đã nhận kết quả nhận diện.";
                case "ar_circuit_verified": return "Đã xác minh mạch AR.";
                case "windows_bench_completed": return "Đã chạy phép thử trên bàn Windows.";
                case "analysis_verified": return "Đã ghi nhận xác minh chứng cứ.";
                default:return "";
            }
        }
        private void Select(int index)
        {
            selected=index;
            for(int i=0;i<names.Count;i++)rows[i].image.color=i==index?new Color32(56,88,77,255):EchoDossierLayout.Field;
            heading.text=names.Count==0?tabNames[tab]:tab==3 && hints.Current?.Mission==MissionStage.FinalReport?"Hoàn thành":tab==3?"Gợi ý · Cấp "+hints.Level:names[index];
            heading.resizeTextForBestFit=true;heading.resizeTextMinSize=20;heading.resizeTextMaxSize=26;
            body.text=names.Count==0?"Chưa có nội dung đã mở trong lượt này.":details[index];
            float height=Mathf.Ceil(body.preferredHeight)+12;
            body.rectTransform.sizeDelta=new Vector2(674,height);
            bodyContent.sizeDelta=new Vector2(730,Mathf.Max(420,height+42));
            bodyScroll.StopMovement();bodyScroll.verticalNormalizedPosition=1;
        }
        private void LinkControls()
        {
            controls.Clear();controls.AddRange(tabs);
            for(int i=0;i<names.Count;i++)controls.Add(rows[i]);
            if(previous.gameObject.activeSelf && previous.interactable)controls.Add(previous);
            if(next.gameObject.activeSelf && next.interactable)controls.Add(next);
            controls.Add(close);
            for(int i=0;i<controls.Count;i++)
            {
                var before=controls[(i+controls.Count-1)%controls.Count];var after=controls[(i+1)%controls.Count];
                controls[i].navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.Explicit,selectOnLeft=before,selectOnUp=before,selectOnRight=after,selectOnDown=after};
            }
            if(EventSystem.current && EventSystem.current.currentSelectedGameObject &&
                EventSystem.current.currentSelectedGameObject.TryGetComponent<Button>(out var b) && !controls.Contains(b))Focus(tabs[tab]);
        }
    }
}
