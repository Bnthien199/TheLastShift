using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TheLastShift.UI;
using TheLastShift.Player;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Inspect;

namespace TheLastShift.Editor
{
    public static class TheLastShiftUIBuilder
    {
        private const string Root = "Assets/_TheLastShift/";
        private static readonly Color Main = Hex("101923", .76f);
        private static readonly Color Secondary = Hex("172632", .98f);
        private static readonly Color TextColor = Hex("E5EDF2");
        private static readonly Color Muted = Hex("99ACB8");
        private static readonly Color Accent = Hex("79C5D8");
        private static Font font;
        private static Color Hex(string hex, float alpha = 1f) { Color c; ColorUtility.TryParseHtmlString("#"+hex,out c); c.a=alpha;return c; }
        private static void Ref(UnityEngine.Object obj,string key,UnityEngine.Object value)
        { var so=new SerializedObject(obj);so.FindProperty(key).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Str(UnityEngine.Object obj,string key,string value)
        { var so=new SerializedObject(obj);so.FindProperty(key).stringValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
        private static RectTransform Rect(Transform parent,string name,float x0,float y0,float x1,float y1)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);
            r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;return r;
        }
        private static Image Surface(Transform p,string n,float x0,float y0,float x1,float y1,Color color,bool raycast=true)
        {var r=Rect(p,n,x0,y0,x1,y1);var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=raycast;return i;}
        private static Text Label(Transform p,string n,string value,float x0,float y0,float x1,float y1,int size,Color color,TextAnchor alignment=TextAnchor.UpperLeft)
        {var r=Rect(p,n,x0,y0,x1,y1);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=color;t.text=value;t.alignment=alignment;t.raycastTarget=false;t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        private static Button Button(Transform p,string n,string value,float x0,float y0,float x1,float y1)
        {
            var image=Surface(p,n,x0,y0,x1,y1,Hex("203340",.8f));var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;
            var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=Hex("B8DFE8");colors.pressedColor=Hex("79C5D8");colors.selectedColor=Hex("B8DFE8");b.colors=colors;
            Label(b.transform,"Label",value,0,0,1,1,20,TextColor,TextAnchor.MiddleCenter);return b;
        }
        private static Canvas Canvas(Transform parent,string name,int order,bool interactive)
        {
            var r=Rect(parent,name,0,0,1,1);var c=r.gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;
            var scale=r.gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1920,1080);scale.matchWidthOrHeight=.5f;
            if(interactive)r.gameObject.AddComponent<GraphicRaycaster>();return c;
        }
        private static GameObject Cube(Transform p,string name,Vector3 position,Vector3 size,Material material,bool collider=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(p,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        [MenuItem("The Last Shift/UI/Build Prompt 03B")]
        public static void Build()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(Application.isPlaying||scene.isDirty||scene.path!=Root+"Scenes/HospitalLevel.unity")throw new InvalidOperationException("Expected saved HospitalLevel outside Play Mode.");
            var roots=scene.GetRootGameObjects();var uiRoot=roots.Single(g=>g.name=="UIRoot");
            if(uiRoot.GetComponent<UIStateManager>()!=null)throw new InvalidOperationException("03B already integrated; refuse duplicate UI.");
            if(roots.SelectMany(g=>g.GetComponentsInChildren<EventSystem>(true)).Any())throw new InvalidOperationException("Inspect existing EventSystem before integration.");
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var inputPath=Root+"Settings/TheLastShiftControls.inputactions";
            var data=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(inputPath));
            if(!data["maps"].Any(m=>(string)m["name"]=="UI")) {
            var uiMap=new Newtonsoft.Json.Linq.JObject();
            uiMap["name"]="UI";uiMap["id"]=Guid.NewGuid().ToString();var actions=new Newtonsoft.Json.Linq.JArray();var bindings=new Newtonsoft.Json.Linq.JArray();uiMap["actions"]=actions;uiMap["bindings"]=bindings;
            Action<string,string,string,string> action=(n,type,control,path)=>{
                actions.Add(Newtonsoft.Json.Linq.JObject.FromObject(new{name=n,type=type,id=Guid.NewGuid().ToString(),expectedControlType=control,processors="",interactions="",initialStateCheck=type!="Button"}));
                if(!string.IsNullOrEmpty(path))bindings.Add(Newtonsoft.Json.Linq.JObject.FromObject(new{name="",id=Guid.NewGuid().ToString(),path=path,interactions="",processors="",groups="",action=n,isComposite=false,isPartOfComposite=false}));
            };
            action("Inventory","Button","Button","<Keyboard>/tab");action("Cancel","Button","Button","<Keyboard>/escape");
            action("Point","PassThrough","Vector2","<Mouse>/position");action("Click","PassThrough","Button","<Mouse>/leftButton");action("Scroll","PassThrough","Vector2","<Mouse>/scroll");
            action("Move","PassThrough","Vector2",null);action("Submit","Button","Button","<Keyboard>/enter");
            bindings.Add(Newtonsoft.Json.Linq.JObject.FromObject(new{name="Arrows",id=Guid.NewGuid().ToString(),path="2DVector",interactions="",processors="",groups="",action="Move",isComposite=true,isPartOfComposite=false}));
            var directions=new[]{"up","down","left","right"};foreach(var d in directions)bindings.Add(Newtonsoft.Json.Linq.JObject.FromObject(new{name=d,id=Guid.NewGuid().ToString(),path="<Keyboard>/"+d+"Arrow",interactions="",processors="",groups="",action="Move",isComposite=false,isPartOfComposite=true}));
            ((Newtonsoft.Json.Linq.JArray)data["maps"]).Add(uiMap);File.WriteAllText(inputPath,data.ToString());AssetDatabase.ImportAsset(inputPath);
            }
            var input=AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
            var refs=AssetDatabase.LoadAllAssetsAtPath(inputPath).OfType<InputActionReference>().ToArray();
            Func<string,InputActionReference> inputRef=n=>refs.First(r=>r.action!=null&&r.action.id==input.FindAction("UI/"+n,true).id);
            // Ensure importer supplied persistent action subassets before touching the scene.
            inputRef("Point");inputRef("Click");inputRef("Scroll");inputRef("Move");inputRef("Submit");inputRef("Cancel");
            var fps=roots.Single(g=>g.name=="PlayerRoot").GetComponentInChildren<FirstPersonController>();var inventory=fps.GetComponent<PlayerInventory>();
            var gameplayCanvas=uiRoot.GetComponentInChildren<Canvas>(true);gameplayCanvas.name="GameplayCanvas";
            var prompt=gameplayCanvas.GetComponent<InteractionPromptView>();
            var oldPanel=gameplayCanvas.transform.Find("PromptPanel");oldPanel.name="InteractionPrompt";oldPanel.GetComponent<Image>().color=Hex("101923",.50f);
            oldPanel.GetComponentInChildren<Text>().supportRichText=true;oldPanel.GetComponentInChildren<Text>().color=TextColor;
            var crosshair=Surface(gameplayCanvas.transform,"Crosshair",.5f,.5f,.5f,.5f,Hex("E5EDF2",.72f),false).rectTransform;crosshair.sizeDelta=new Vector2(4,4);
            var notify=Surface(gameplayCanvas.transform,"PickupNotification",.5f,.10f,.5f,.10f,Hex("101923",.5f),false).rectTransform;notify.sizeDelta=new Vector2(520,42);
            var notifyText=Label(notify,"Text","",.02f,0,.98f,1,20,TextColor,TextAnchor.MiddleCenter);notify.gameObject.SetActive(false);
            var hud=uiRoot.AddComponent<GameplayHUD>();Ref(hud,"inventory",inventory);Ref(hud,"gameplayGraphics",gameplayCanvas.gameObject);Ref(hud,"notificationPanel",notify.gameObject);Ref(hud,"notificationText",notifyText);
            var overlay=Canvas(uiRoot.transform,"OverlayCanvas",20,true);
            var invRoot=Rect(overlay.transform,"InventoryRoot",0,0,1,1);
            Surface(invRoot,"BackgroundOverlay",0,0,1,1,Hex("101923",.18f));
            var panel=Surface(invRoot,"InventoryPanel",.13f,.14f,.87f,.86f,Main).rectTransform;
            var border=panel.gameObject.AddComponent<Outline>();border.effectColor=Hex("79C5D8",.22f);border.effectDistance=new Vector2(1,-1);
            Label(panel,"Header","INVENTORY",.04f,.84f,.73f,.95f,42,TextColor);
            Label(panel,"Subtitle","PERSONAL BELONGINGS",.04f,.78f,.6f,.84f,18,Muted);
            Surface(panel,"HeaderRule",.04f,.76f,.96f,.7615f,Hex("79C5D8",.25f),false);
            var invClose=Button(panel,"CloseButton","ĐÓNG  ×",.84f,.86f,.96f,.94f);
            Label(panel,"CloseHint","[TAB] CLOSE",.75f,.06f,.96f,.13f,18,Muted,TextAnchor.MiddleRight);
            var grid=Rect(panel,"InventoryGrid",.04f,.20f,.61f,.73f);var layout=grid.gameObject.AddComponent<GridLayoutGroup>();layout.cellSize=new Vector2(240,184);layout.spacing=new Vector2(16,16);layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount;layout.constraintCount=3;
            var slots=new InventorySlotView[6];
            for(int i=0;i<slots.Length;i++){
                var slot=Surface(grid,"Slot_"+i,0,0,0,0,Hex("172632",.72f));var b=slot.gameObject.AddComponent<Button>();b.targetGraphic=slot;b.transition=Selectable.Transition.None;
                var outline=slot.gameObject.AddComponent<Outline>();outline.effectColor=Accent;outline.effectDistance=new Vector2(1,-1);outline.enabled=false;
                var symbol=Label(slot.transform,"Fallback","",.10f,.36f,.90f,.92f,48,Accent,TextAnchor.MiddleCenter);
                var icon=Surface(slot.transform,"Icon",.30f,.40f,.70f,.88f,Color.white,false);icon.preserveAspect=true;
                var name=Label(slot.transform,"ItemName","",.07f,.06f,.93f,.34f,22,TextColor,TextAnchor.MiddleCenter);
                var view=slot.gameObject.AddComponent<InventorySlotView>();Ref(view,"button",b);Ref(view,"background",slot);Ref(view,"selectionOutline",outline);Ref(view,"icon",icon);Ref(view,"fallback",symbol);Ref(view,"itemName",name);slots[i]=view;
            }
            var empty=Label(panel,"EmptyState","Chưa thu thập vật phẩm nào.",.04f,.28f,.61f,.66f,28,Muted,TextAnchor.MiddleCenter);
            Surface(panel,"DetailsRule",.64f,.20f,.641f,.73f,Hex("79C5D8",.18f),false);
            Label(panel,"DetailCategory","VẬT PHẨM NHIỆM VỤ",.69f,.66f,.95f,.73f,18,Accent);
            var detailName=Label(panel,"DetailName","",.69f,.48f,.95f,.64f,34,TextColor);
            var detailBody=Label(panel,"DetailDescription","",.69f,.20f,.95f,.46f,24,Muted);
            var count=Label(panel,"ItemCount","",.04f,.06f,.50f,.13f,18,Muted,TextAnchor.MiddleLeft);
            var invPanel=overlay.gameObject.AddComponent<InventoryPanel>();
            Ref(invPanel,"inventory",inventory);Ref(invPanel,"root",invRoot.gameObject);Ref(invPanel,"emptyState",empty.gameObject);Ref(invPanel,"detailName",detailName);Ref(invPanel,"detailDescription",detailBody);Ref(invPanel,"itemCount",count);Ref(invPanel,"closeButton",invClose);
            var invSo=new SerializedObject(invPanel);var array=invSo.FindProperty("slots");array.arraySize=slots.Length;for(int i=0;i<slots.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=slots[i];invSo.ApplyModifiedPropertiesWithoutUndo();

            var inspectRoot=Rect(overlay.transform,"InspectRoot",0,0,1,1);Surface(inspectRoot,"BackgroundOverlay",0,0,1,1,Hex("101923",.65f));
            var docPanel=Surface(inspectRoot,"DocumentPanel",.18f,.10f,.82f,.90f,Secondary).rectTransform;
            var id=Label(docPanel,"DocumentIdentifier","",.06f,.93f,.70f,.98f,18,Accent);
            var confidential=Label(docPanel,"Confidential","CONFIDENTIAL",.70f,.93f,.94f,.98f,18,Hex("B64A4A"),TextAnchor.UpperRight);
            var title=Label(docPanel,"DocumentTitle","",.06f,.78f,.94f,.91f,36,TextColor);
            Surface(docPanel,"TitleRule",.06f,.77f,.94f,.7715f,Hex("79C5D8",.25f),false);
            var viewport=Rect(docPanel,"BodyViewport",.06f,.17f,.94f,.76f);viewport.gameObject.AddComponent<RectMask2D>();
            var viewportHit=viewport.gameObject.AddComponent<Image>();viewportHit.color=Color.clear;
            var body=Label(viewport,"DocumentContent","",0,1,1,1,26,TextColor);body.lineSpacing=1.22f;body.verticalOverflow=VerticalWrapMode.Overflow;body.rectTransform.pivot=new Vector2(.5f,1);body.rectTransform.sizeDelta=Vector2.zero;
            var fitter=body.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=body.rectTransform;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.inertia=false;scroll.scrollSensitivity=30;
            var illustration=Surface(docPanel,"OptionalDocumentImage",.68f,.22f,.94f,.74f,Color.white,false);illustration.preserveAspect=true;
            var placeholder=Surface(docPanel,"PhotographPlaceholder",.68f,.22f,.94f,.74f,Hex("203340")).rectTransform;
            Label(placeholder,"PlaceholderText","ECHO / 017\n\nẢNH TẠM\n\nChưa có chân dung\nđược duyệt.",.08f,.10f,.92f,.90f,22,Muted,TextAnchor.MiddleCenter);
            var close=Button(docPanel,"CloseButton","ĐÓNG TÀI LIỆU",.06f,.045f,.32f,.12f);Label(docPanel,"EscapeHint","[ESC] CLOSE",.65f,.045f,.94f,.12f,18,Muted,TextAnchor.MiddleRight);
            var inspect=overlay.gameObject.AddComponent<InspectPanel>();Ref(inspect,"root",inspectRoot.gameObject);Ref(inspect,"title",title);Ref(inspect,"body",body);Ref(inspect,"documentIdentifier",id);Ref(inspect,"confidentialLabel",confidential.gameObject);Ref(inspect,"illustration",illustration);Ref(inspect,"photographPlaceholder",placeholder.gameObject);Ref(inspect,"scrollRect",scroll);Ref(inspect,"closeButton",close);Ref(inspect,"bodyViewport",viewport);
            var esObject=new GameObject("EventSystem");esObject.transform.SetParent(uiRoot.transform,false);var es=esObject.AddComponent<EventSystem>();var module=esObject.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset=input;module.point=inputRef("Point");module.leftClick=inputRef("Click");module.scrollWheel=inputRef("Scroll");module.move=inputRef("Move");module.submit=inputRef("Submit");module.cancel=inputRef("Cancel");
            var moduleSo=new SerializedObject(module); var uiFields=new[]{"m_PointAction","m_LeftClickAction","m_ScrollWheelAction","m_MoveAction","m_SubmitAction","m_CancelAction"};var uiNames=new[]{"Point","Click","Scroll","Move","Submit","Cancel"};for(int i=0;i<uiFields.Length;i++)moduleSo.FindProperty(uiFields[i]).objectReferenceValue=inputRef(uiNames[i]);moduleSo.ApplyModifiedPropertiesWithoutUndo();
            var manager=uiRoot.AddComponent<UIStateManager>();Ref(manager,"firstPersonController",fps);Ref(manager,"interaction",fps.GetComponent<PlayerInteraction>());Ref(manager,"flashlight",fps.GetComponent<FlashlightController>());Ref(manager,"inventoryPanel",invPanel);Ref(manager,"inspectPanel",inspect);Ref(manager,"gameplayHUD",hud);Ref(manager,"inputActions",input);Ref(manager,"eventSystem",es);
            BuildDocuments(roots,manager);
            invPanel.Refresh();invPanel.Hide();inspect.Hide();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("Prompt03B: UI/documents integrated and scene saved.");
        }
        private static void BuildDocuments(GameObject[] roots,UIStateManager manager)
        {
            if(!AssetDatabase.IsValidFolder(Root+"Settings/Documents"))AssetDatabase.CreateFolder(Root+"Settings","Documents");
            var ids=new[]{"security_shift_101","echo_research_105","patient_echo_017","photograph_017"};
            var titles=new[]{"THÔNG BÁO CA TRỰC","HỒ SƠ NGHIÊN CỨU ECHO","HỒ SƠ BỆNH NHÂN 017","BỨC ẢNH CŨ"};
            var bodies=new[]{
                "Bệnh viện An Bình sẽ chính thức ngừng hoạt động sau ca trực cuối cùng.\n\nNhân viên bảo vệ có trách nhiệm kiểm tra khu vực tiếp nhận và phòng kỹ thuật.\n\nTrong trường hợp mất điện, hãy khởi động nguồn điện dự phòng.\n\nKhông truy cập tầng hai nếu chưa được cấp quyền.",
                "Dự án ECHO được triển khai với mục đích phục hồi ký ức bằng kích thích thần kinh.\n\nĐối tượng thử nghiệm 017 đã xuất hiện những phản ứng bất thường.\n\nCác thử nghiệm sau ngày 14/08/2014 phải được giữ bí mật.",
                "Mã bệnh nhân: ECHO-017\n\nKhoa: Nghiên cứu thần kinh\n\nTrạng thái: Không xác định\n\nGhi chú: Đối tượng liên tục mô tả cùng một ký ức về ca trực đêm.\n\nMã tham chiếu: [SẼ ĐƯỢC XÁC ĐỊNH TRONG THIẾT KẾ PUZZLE].",
                "Một bức ảnh đã phai màu. Người trong ảnh có gương mặt giống Minh.\n\nPhía sau ảnh có dòng chữ:\n\nSUBJECT 017 — MEMORY RECONSTRUCTION."
            };
            var markerNames=new[]{"IntroductoryNote_101","NarrativeNote_105","PatientRecord_201","Photograph017_205"};
            var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            var parent=new GameObject("Documents");parent.transform.SetParent(roots.Single(g=>g.name=="GameplayRoot").transform,false);
            var paper=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Greybox/LightDiffuser.mat");var dark=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Greybox/FrameDark.mat");var cyan=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Greybox/PuzzleCyan.mat");
            for(int i=0;i<4;i++)
            {
                var definition=ScriptableObject.CreateInstance<DocumentDefinition>();Str(definition,"documentId",ids[i]);Str(definition,"title",titles[i]);Str(definition,"body",bodies[i]);var so=new SerializedObject(definition);so.FindProperty("documentType").enumValueIndex=i;so.ApplyModifiedPropertiesWithoutUndo();
                if(i==2)Ref(definition,"relatedItem",AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root+"Settings/Items/patient_record_017.asset"));
                AssetDatabase.CreateAsset(definition,Root+"Settings/Documents/"+ids[i]+".asset");
                var marker=all.Single(t=>t.name==markerNames[i]);var go=new GameObject("Document_"+ids[i]);go.transform.SetParent(parent.transform,false);go.transform.position=marker.position;
                var doc=go.AddComponent<DocumentInteractable>();Ref(doc,"document",definition);Ref(doc,"uiStateManager",manager);
                if(i==1||i==2)
                {
                    // Papers rest on the existing cabinet/table; marker transforms remain untouched.
                    float offset=i==1?-.183f:-.183f;
                    Cube(go.transform,"Paper",new Vector3(0,offset,0),new Vector3(.42f,.028f,.31f),paper,true);
                    Cube(go.transform,"EchoStripe",new Vector3(-.14f,offset+.018f,0),new Vector3(.035f,.008f,.25f),cyan);
                }
                else
                {
                    // Explicit freestanding holder avoids floating documents without changing architecture.
                    float floor=i==3?4f:0f;float relativeFloor=floor-marker.position.y;
                    Cube(go.transform,"DocumentFace",Vector3.zero,new Vector3(.50f,.38f,.025f),paper,true);
                    Cube(go.transform,"Holder",new Vector3(0,relativeFloor/2-.10f,.035f),new Vector3(.035f,-relativeFloor-.20f,.04f),dark);
                    Cube(go.transform,"HolderBase",new Vector3(0,relativeFloor+.04f,0),new Vector3(.48f,.08f,.32f),dark,true);
                    Cube(go.transform,"EchoStripe",new Vector3(-.18f,0,-.017f),new Vector3(.035f,.30f,.008f),cyan);
                }
            }
        }
    }
}
