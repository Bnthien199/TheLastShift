using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TheLastShift.UI;
using TheLastShift.Player;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.Inspect;

namespace TheLastShift.Editor
{
    /// <summary>Editor-only real Game View/input QA; never runs automatically or saves Play Mode state.</summary>
    public static class Prompt03BValidation
    {
        private const string Folder="Assets/_TheLastShift/Documentation/Validation/Prompt03B/";
        private static IEnumerator<int> routine;
        private static int nextFrame;
        private static float deadline;
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static InputSettings originalSettings;
        private static InputSettings.BackgroundBehavior originalInputBackground;
        private static object originalEditorInput;
        private static EditorWindow gameView;
        private static int originalSize;
        private static bool originalBackground;
        private static UIStateManager manager;
        private static InventoryPanel panel;
        private static InspectPanel inspect;
        private static FirstPersonController fps;
        private static PlayerInventory inventory;
        private static PlayerInteraction interaction;
        private static FlashlightController flashlight;
        private static Camera camera;
        private static CharacterController cc;
        private static Transform[] all;
        private static Vector3 originalPosition;
        private static Quaternion originalRotation,originalCameraRotation;
        private static readonly List<object> checks=new List<object>();
        public static string Status {get;private set;}="idle";
        private static void Require(bool condition,string name)
        {checks.Add(new{name,pass=condition,frame=Time.frameCount});if(!condition)throw new InvalidOperationException(name);}
        public static void Start()
        {
            if(!Application.isPlaying||routine!=null)throw new InvalidOperationException("Start once in Play Mode.");
            all=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            manager=all.Select(t=>t.GetComponent<UIStateManager>()).Single(x=>x!=null);
            panel=all.Select(t=>t.GetComponent<InventoryPanel>()).Single(x=>x!=null);inspect=all.Select(t=>t.GetComponent<InspectPanel>()).Single(x=>x!=null);
            fps=all.Select(t=>t.GetComponent<FirstPersonController>()).Single(x=>x!=null);inventory=fps.GetComponent<PlayerInventory>();interaction=fps.GetComponent<PlayerInteraction>();flashlight=fps.GetComponent<FlashlightController>();camera=fps.GetComponentInChildren<Camera>();cc=fps.GetComponent<CharacterController>();
            originalPosition=fps.transform.position;originalRotation=fps.transform.rotation;originalCameraRotation=camera.transform.localRotation;
            originalSettings=InputSystem.settings;originalInputBackground=originalSettings.backgroundBehavior;originalSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var property=typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode");originalEditorInput=property.GetValue(originalSettings,null);property.SetValue(originalSettings,Enum.Parse(property.PropertyType,"AllDeviceInputAlwaysGoesToGameView"),null);
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            originalBackground=Application.runInBackground;Application.runInBackground=true;
            gameView=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));originalSize=(int)gameView.GetType().GetProperty("selectedSizeIndex").GetValue(gameView,null);gameView.Show();gameView.Focus();
            checks.Clear();Status="running";deadline=Time.realtimeSinceStartup+120f;routine=Run();nextFrame=Time.frameCount;EditorApplication.update+=Tick;
        }
        private static void Tick()
        {
            if(!Application.isPlaying){Finish("interrupted: Play Mode ended");return;}
            EditorApplication.QueuePlayerLoopUpdate();gameView.Repaint();
            if(Time.realtimeSinceStartup>deadline){Finish("failed: timeout");return;}
            if(Time.frameCount<nextFrame)return;
            try{if(routine.MoveNext())nextFrame=Time.frameCount+Mathf.Max(1,routine.Current);else Finish("succeeded");}
            catch(Exception e){Finish("failed: "+e.Message);}
        }
        private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        private static void Pointer(Vector2 point,bool down=false,Vector2 delta=default(Vector2))
        {InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=(ushort)(down?1:0),delta=delta});}
        private static void Resolution(int width,int height)
        {
            var asm=typeof(EditorWindow).Assembly;var type=asm.GetType("UnityEditor.GameViewSizes");
            var instance=typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null,null);
            var group=type.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(asm.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone")});
            var kind=Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{kind,width,height,"QA03B "+width+"x"+height},null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameView.GetType().GetProperty("selectedSizeIndex").SetValue(gameView,index,null);gameView.Repaint();
        }
        private static void Capture(string name)
        {Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder+name));}
        private static void Captured(string name,int width,int height)
        {
            var path=Folder+name;Require(File.Exists(path),"Game View screenshot "+name);
            var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(path));Require(tex.width==width&&tex.height==height,"Screenshot native resolution "+width+"x"+height);UnityEngine.Object.Destroy(tex);
        }
        private static void Layout(string name)
        {
            Canvas.ForceUpdateCanvases();
            var ui=all.Single(t=>t.name=="UIRoot");
            var clipped=ui.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled&&t.verticalOverflow==VerticalWrapMode.Truncate&&t.preferredHeight>t.rectTransform.rect.height+1f).Select(t=>t.name).ToArray();
            checks.Add(new{name="layout "+name,width=Screen.width,height=Screen.height,clippedText=clipped});
            Require(clipped.Length==0,"No clipped UI text at "+name);
            foreach(var button in ui.GetComponentsInChildren<UnityEngine.UI.Button>()){
                var corners=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(corners);
                Require(corners.All(p=>p.x>=-1&&p.y>=-1&&p.x<=Screen.width+1&&p.y<=Screen.height+1),"Accessible button "+button.name+" "+name);
            }
        }
        private static bool Aim(Vector3 target)
        {
            float floor=target.y>4?4f:0f;
            foreach(var offset in new[]{new Vector3(0,0,-1.6f),new Vector3(1.6f,0,0),new Vector3(-1.6f,0,0),new Vector3(0,0,1.6f),new Vector3(0,0,-1.1f),new Vector3(.8f,0,-1.5f)}){
                cc.enabled=false;var pos=new Vector3(target.x,floor+.03f,target.z)+offset;
                fps.transform.position=pos;Physics.SyncTransforms();
                if(Physics.CheckCapsule(pos+Vector3.up*.32f,pos+Vector3.up*1.48f,.3f,Physics.AllLayers,QueryTriggerInteraction.Ignore))continue;
                var direction=target-(pos+Vector3.up*1.65f);float yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;float pitch=-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg;
                fps.transform.rotation=Quaternion.Euler(0,yaw,0);camera.transform.localRotation=Quaternion.Euler(pitch,0,0);typeof(FirstPersonController).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(fps,pitch);cc.enabled=true;Physics.SyncTransforms();
                if(interaction.RefreshTarget())return true;
            }
            cc.enabled=true;return false;
        }
        private static void Collect()
        {
            fps.SetGameplayInputEnabled(false);
            foreach(var pickup in all.Select(t=>t.GetComponent<PickupItem>()).Where(x=>x!=null)){
                Require(Aim(pickup.transform.position)&&ReferenceEquals(interaction.CurrentTarget,pickup),"Reach pickup "+pickup.Item.Id);
                Require(interaction.TryInteract(),"Collect actual pickup "+pickup.Item.Id);
            }
            RestorePose();fps.SetGameplayInputEnabled(true);
        }
        private static void RestorePose()
        {
            cc.enabled=false;fps.transform.SetPositionAndRotation(originalPosition,originalRotation);camera.transform.localRotation=originalCameraRotation;
            typeof(FirstPersonController).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(fps,Mathf.DeltaAngle(0,originalCameraRotation.eulerAngles.x));cc.enabled=true;Physics.SyncTransforms();
        }
        private static IEnumerator<int> Run()
        {
            Resolution(1920,1080);yield return 6;
            Require(inventory.Items.Count==0&&!flashlight.TryToggle(),"Initial empty inventory and flashlight ownership gate");
            Keys(Key.Tab);yield return 3;
            Require(manager.State==UIState.Inventory,"Actual Tab opens Inventory");Keys();Layout("1920x1080 empty");Capture("01_Inventory_Empty.png");yield return 5;Captured("01_Inventory_Empty.png",1920,1080);
            Keys(Key.Tab);yield return 3;Require(manager.State==UIState.Gameplay,"Actual Tab closes Inventory");Keys();yield return 2;
            Collect();yield return 3;Require(inventory.Items.Count==5,"Existing five pickups preserved");
            Keys(Key.Tab);yield return 3;Require(manager.State==UIState.Inventory&&panel.DisplayedCount==5,"Inventory shows actual acquired items");Keys();Capture("02_Inventory_WithItems.png");yield return 5;Captured("02_Inventory_WithItems.png",1920,1080);
            var slot=all.Select(t=>t.GetComponent<InventorySlotView>()).Single(s=>s!=null&&s.Item!=null&&s.Item.Id=="security_keycard");
            var rect=slot.GetComponent<RectTransform>();var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            Pointer(point,true);yield return 2;Pointer(point);yield return 3;
            Require(panel.SelectedName=="Thẻ bảo vệ"&&slot.IsSelected,"Actual pointer click selects item");Capture("03_Inventory_ItemSelected.png");yield return 5;Captured("03_Inventory_ItemSelected.png",1920,1080);
            var position=fps.transform.position;var rotation=camera.transform.rotation;bool light=flashlight.IsOn;
            Keys(Key.W,Key.LeftShift,Key.E,Key.F);Pointer(point,false,new Vector2(120,80));yield return 4;
            Require(Vector3.Distance(position,fps.transform.position)<.002f&&Quaternion.Angle(rotation,camera.transform.rotation)<.01f,"Overlay blocks actual WASD/sprint/mouse delta");
            Require(inventory.Items.Count==5&&flashlight.IsOn==light&&!interaction.enabled&&!flashlight.enabled,"Overlay blocks E/F without changing inventory");
            Keys();Pointer(point);yield return 2;Keys(Key.Escape);yield return 3;
            Require(manager.State==UIState.Gameplay&&fps.GameplayInputEnabled,"Actual Escape closes Inventory");Require(!Application.isFocused||fps.IsCursorCaptured,"Overlay Escape does not also release gameplay cursor");Keys();yield return 2;
            var documents=all.Select(t=>t.GetComponent<DocumentInteractable>()).Where(d=>d!=null).OrderBy(d=>d.Document.Id).ToArray();
            var names=new Dictionary<string,string>{{"security_shift_101","04_Inspect_Notice101.png"},{"echo_research_105","05_Inspect_ECHO105.png"},{"patient_echo_017","06_Inspect_Patient017.png"},{"photograph_017","07_Inspect_Photograph205.png"}};
            foreach(var doc in documents){
                var target=doc.GetComponentsInChildren<Renderer>().First(r=>r.name=="Paper"||r.name=="DocumentFace").bounds.center;
                Require(Aim(target)&&ReferenceEquals(interaction.CurrentTarget,doc),"Reach document "+doc.Document.Id);
                gameView.Focus();yield return 3;Keys(Key.E);yield return 3;
                Require(manager.State==UIState.Inspect&&inspect.CurrentDocument==doc.Document,"Actual E opens "+doc.Document.Id);Keys();Layout(doc.Document.Id+" 1920x1080");Capture(names[doc.Document.Id]);yield return 5;Captured(names[doc.Document.Id],1920,1080);
                Keys(Key.Tab);yield return 3;Require(manager.State==UIState.Inspect,"Actual Tab ignored during Inspect");Keys();yield return 2;
                Keys(Key.Escape);yield return 3;Require(manager.State==UIState.Gameplay,"Actual Escape closes Inspect");Keys();yield return 2;
                Require(doc.HasBeenRead&&doc.gameObject.activeSelf,"Read document stays available");
                Require(interaction.TryInteract(),"Repeat document inspection "+doc.Document.Id);manager.CloseOverlay();
            }
            Require(inventory.Items.Count==6&&inventory.HasItem("patient_record_017"),"Patient document grants unique sixth item only once");
            var notice=documents.Single(d=>d.Document.Id=="security_shift_101");Require(Aim(notice.GetComponentsInChildren<Renderer>().First(r=>r.name=="DocumentFace").bounds.center),"Gameplay prompt target");yield return 3;
            Require(interaction.RefreshTarget(),"Gameplay prompt refresh after closing overlays");Capture("08_Gameplay_InteractionPrompt.png");yield return 5;Captured("08_Gameplay_InteractionPrompt.png",1920,1080);
            Keys(Key.Escape);yield return 3;Require(!fps.IsCursorCaptured,"Gameplay Escape preserves cursor-release behavior");Keys();yield return 2;
            Resolution(1600,900);manager.TryOpenInventory();yield return 6;Layout("1600x900 owned inventory");Capture("09_Inventory_1600x900.png");yield return 5;Captured("09_Inventory_1600x900.png",1600,900);manager.CloseOverlay();
            Resolution(1280,720);manager.TryOpenInspect(documents.Single(d=>d.Document.Id=="patient_echo_017").Document);yield return 6;Layout("1280x720 patient document");Capture("10_Inspect_1280x720.png");yield return 5;Captured("10_Inspect_1280x720.png",1280,720);manager.CloseOverlay();
            var qa=ScriptableObject.CreateInstance<DocumentDefinition>();var so=new SerializedObject(qa);so.FindProperty("documentId").stringValue="qa_scroll_only";so.FindProperty("title").stringValue="KIỂM TRA CUỘN / TYPOGRAPHY";
            so.FindProperty("body").stringValue=string.Join("\n\n",Enumerable.Range(1,35).Select(i=>i.ToString("00")+"  ă â ê ô ơ ư đ  á à ả ã ạ  ế ề ể ễ ệ").ToArray());so.ApplyModifiedPropertiesWithoutUndo();manager.TryOpenInspect(qa);yield return 5;
            var scroll=all.Select(t=>t.GetComponent<ScrollRect>()).Single(s=>s!=null);
            Require(scroll.content.rect.height>scroll.viewport.rect.height,"Long document expands within ScrollRect");
            scroll.verticalNormalizedPosition=0;yield return 3;Require(scroll.verticalNormalizedPosition<.01f,"Long document scrolls to bottom");
            Capture("11_Typography_Scroll_1280x720.png");yield return 5;Captured("11_Typography_Scroll_1280x720.png",1280,720);
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");font.RequestCharactersInTexture("ăâêôơưđáàảãạếềểễệ",26);Require("ăâêôơưđáàảãạếềểễệ".All(font.HasCharacter),"Vietnamese glyph coverage");
            manager.CloseOverlay();UnityEngine.Object.Destroy(qa);
            fps.SendMessage("OnApplicationFocus",false);Require(!fps.IsCursorCaptured,"Focus-loss callback releases cursor");
            RestorePose();yield return 2;
            var center=new Vector2(Screen.width/2f,Screen.height/2f);
            Pointer(center,true);yield return 3;Require(fps.IsCursorCaptured,"Actual click recaptures cursor after focus loss");
            Pointer(center);yield return 2;
            var movementStart=fps.transform.position;var lookStart=camera.transform.rotation;
            Keys(Key.W);Pointer(center,false,new Vector2(30,0));yield return 3;
            Require(new Vector2(fps.transform.position.x-movementStart.x,fps.transform.position.z-movementStart.z).magnitude>.01f,"Actual W resumes movement after overlays");
            Require(Quaternion.Angle(lookStart,camera.transform.rotation)>.1f,"Actual mouse delta resumes look after overlays");
            Keys();Pointer(center);yield return 2;
            Keys(Key.F);yield return 3;Require(flashlight.IsOn,"Actual F turns owned flashlight on");Keys();yield return 2;
            Keys(Key.F);yield return 3;Require(!flashlight.IsOn,"Actual F turns owned flashlight off");Keys();yield return 2;
            Keys(Key.Tab);yield return 3;Require(manager.State==UIState.Inventory,"Inventory opens for pointer close test");Keys();
            var closeRect=panel.CloseButton.GetComponent<RectTransform>();
            var closePoint=RectTransformUtility.WorldToScreenPoint(null,closeRect.TransformPoint(closeRect.rect.center));
            Pointer(closePoint,true);yield return 2;Pointer(closePoint);yield return 3;
            Require(manager.State==UIState.Gameplay&&!panel.IsVisible,"Actual pointer close button restores Gameplay");

        }
        private static void Finish(string status)
        {
            Status=status;EditorApplication.update-=Tick;routine=null;
            if(manager!=null)manager.CloseOverlay();
            if(fps!=null&&Application.isPlaying)RestorePose();
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
            if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
            if(originalSettings!=null){originalSettings.backgroundBehavior=originalInputBackground;typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode").SetValue(originalSettings,originalEditorInput,null);}
            Application.runInBackground=originalBackground;
            if(gameView!=null)gameView.GetType().GetProperty("selectedSizeIndex").SetValue(gameView,originalSize,null);
            File.WriteAllText(Folder+"PlayModeValidation.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{status,physicalKeyboardUsed=false,virtualInputSystemDevices=true,inputSettingsRestored=InputSystem.settings!=null&&InputSystem.settings.backgroundBehavior==originalInputBackground,checks},Newtonsoft.Json.Formatting.Indented));
        }
    }
}
