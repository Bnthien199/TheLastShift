#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Player;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class DossierUi10D9PlayTests
    {
        readonly List<string> shots=new List<string>();
        readonly List<string> layout=new List<string>();
        bool after;
        int currentWidth;
        string output;
        Camera camera;
        GameObject player;
        FlashlightController flash;
        bool oldBackground;
        EditorWindow gameView;
        object sizeGroup;
        PropertyInfo sizeIndex;
        int originalSize, customStart;
        const BindingFlags Instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;

        static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
        void InitGameView()
        {
            var editor=typeof(EditorWindow).Assembly;
            var viewType=editor.GetType("UnityEditor.GameView");
            gameView=EditorWindow.GetWindow(viewType);
            gameView.Focus();
            sizeIndex=viewType.GetProperty("selectedSizeIndex",Instance);
            originalSize=(int)sizeIndex.GetValue(gameView);
            var sizesType=editor.GetType("UnityEditor.GameViewSizes");
            var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
            var group=Enum.Parse(editor.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone");
            sizeGroup=sizesType.GetMethod("GetGroup",Instance).Invoke(singleton,new[]{group});
            customStart=(int)sizeGroup.GetType().GetMethod("GetCustomCount",Instance).Invoke(sizeGroup,null);
        }
        void SelectSize(int width,int height)
        {
            var groupType=sizeGroup.GetType();
            int builtin=(int)groupType.GetMethod("GetBuiltinCount",Instance).Invoke(sizeGroup,null);
            int custom=(int)groupType.GetMethod("GetCustomCount",Instance).Invoke(sizeGroup,null);
            var at=groupType.GetMethod("GetGameViewSize",Instance);
            for(int i=0;i<builtin+custom;i++)
            {
                var item=at.Invoke(sizeGroup,new object[]{i});
                var type=item.GetType();
                if((int)type.GetProperty("width",Instance).GetValue(item)!=width||
                   (int)type.GetProperty("height",Instance).GetValue(item)!=height)continue;
                sizeIndex.SetValue(gameView,i);
                return;
            }
            var editor=typeof(EditorWindow).Assembly;
            var fixedSize=Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.9 temporary capture"},null);
            groupType.GetMethod("AddCustomSize",Instance).Invoke(sizeGroup,new[]{size});
            sizeIndex.SetValue(gameView,builtin+custom);
        }
        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale=1;
            Application.runInBackground=oldBackground;
            if(gameView!=null&&sizeIndex!=null)sizeIndex.SetValue(gameView,originalSize);
            if(sizeGroup!=null)
            {
                var type=sizeGroup.GetType();
                int count=(int)type.GetMethod("GetCustomCount",Instance).Invoke(sizeGroup,null);
                for(int i=count-1;i>=customStart;i--)type.GetMethod("RemoveCustomSize",Instance).Invoke(sizeGroup,new object[]{i});
            }
            yield return null;
        }
        static Transform Node(Transform root,string name) =>
            root.GetComponentsInChildren<Transform>(true).Single(x=>x.name==name);

        static void AssertSliderHandlesFitTrack(PauseSettingsView pause)
        {
            foreach (var slider in new[] { pause.Settings.Master, pause.Settings.Ambience, pause.Settings.SFX })
            {
                var track = (RectTransform)slider.transform;
                Assert.That(slider.handleRect.rect.height, Is.EqualTo(track.rect.height).Within(.01f), slider.name);
            }
        }

        IEnumerator Shot(string name,Transform ui=null,System.Action beforeCapture=null)
        {
            Canvas.ForceUpdateCanvases();
            for(int i=0;i<7;i++)yield return null;
            var deadline=Time.realtimeSinceStartup+25;
            while(ShaderUtil.anythingCompiling&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(ShaderUtil.anythingCompiling,Is.False);
            beforeCapture?.Invoke();
            Canvas.ForceUpdateCanvases();
            Assert.That(Screen.width,Is.EqualTo(currentWidth));
            Assert.That(Screen.height,Is.EqualTo(currentWidth==1920?1080:768));
            if(ui!=null)
            {
                foreach(var text in ui.GetComponentsInChildren<Text>(false).Where(t=>t.enabled&&!string.IsNullOrWhiteSpace(t.text)))
                {
                    var r=text.rectTransform.rect;
                    layout.Add(FormattableString.Invariant($"{currentWidth},{name},{text.name},{r.width:F1},{r.height:F1},{text.preferredWidth:F1},{text.preferredHeight:F1},{text.fontSize}"));
                }
                if(after)
                {
                    foreach(var btn in ui.GetComponentsInChildren<Button>(false).Where(b=>b.interactable))
                    {
                        var r=(RectTransform)btn.transform;var canvas=btn.GetComponentInParent<Canvas>();
                        Assert.That(r.rect.height*canvas.scaleFactor,Is.GreaterThanOrEqualTo(40),name+"/"+btn.name);
                    }
                }
            }
            shots.Add($"{currentWidth},{Screen.height},{name}");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,currentWidth+"_"+name+".png"));
            for(int i=0;i<4;i++)yield return null;
        }

        IEnumerator Capture(int width,int height)
        {
            currentWidth=width;SelectSize(width,height);
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
            var menu=Find<MainMenuView>();
            after=menu.GetComponentsInChildren<Transform>(true).Any(x=>x.name=="D9_MenuHeader");
            output=Path.GetFullPath("Logs/Prompt10D9/"+(after?"After":"Before"));
            Directory.CreateDirectory(output);
            yield return Shot("MainMenu",menu.transform);
            menu.HelpButton.onClick.Invoke();Assert.That(menu.HelpVisible,Is.True);
            yield return Shot("Guide",menu.transform);
            menu.CloseHelpButton.onClick.Invoke();Assert.That(menu.HelpVisible,Is.False);
            var menuPause=Find<PauseSettingsView>();
            menuPause.SettingsButton.onClick.Invoke();
            yield return Shot("MenuSettings",menu.transform,after ? () => AssertSliderHandlesFitTrack(menuPause) : (System.Action)null);
            menuPause.Settings.Back.onClick.Invoke();
            Assert.That(menuPause.Settings.Root.activeSelf,Is.False);
            menu.StartButton.onClick.Invoke();
            float until=Time.realtimeSinceStartup+10;
            while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<until)yield return null;
            yield return null;Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("HospitalLevel"));
            var ui=Find<UIStateManager>();
            player=GameObject.Find("Player");camera=Camera.main;
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            player.GetComponent<CharacterController>().enabled=false;
            flash=player.GetComponent<FlashlightController>();
            var inv=Find<PlayerInventory>();
            var pickup=GameObject.Find("Pickup_FlashlightPickup_101");
            var hit=pickup.GetComponentInChildren<Collider>().bounds.center;
            player.transform.position=new Vector3(hit.x,.03f,hit.z-1.35f);
            camera.transform.rotation=Quaternion.LookRotation(hit-camera.transform.position);
            Physics.SyncTransforms();
            var interaction=player.GetComponent<PlayerInteraction>();
            Assert.That(interaction.RefreshTarget(),Is.True,"Actual flashlight raycast");
            Assert.That(Find<InteractionPromptView>().DisplayedText,Does.Contain("Đèn pin").IgnoreCase);
            yield return Shot("HUD",ui.transform,()=>Assert.That(interaction.RefreshTarget(),Is.True));
            Assert.That(interaction.TryInteract(),Is.True);
            Assert.That(flash.TryToggle(),Is.True);
            Assert.That(GameObject.Find("Pickup_SecurityKeycard_102").GetComponent<PickupItem>().TryInteract(inv),Is.True);
            Assert.That(GameObject.Find("Pickup_Fuse01_103").GetComponent<PickupItem>().TryInteract(inv),Is.True);
            Assert.That(ui.TryOpenInventory(),Is.True);
            var panel=Find<InventoryPanel>();
            Assert.That(panel.SelectItem(1),Is.True);
            yield return Shot("Inventory",ui.transform,after ? () =>
            {
                var inventoryFrame = Node(panel.transform,"D9_InventoryDivider").parent;
                var closeLabel = Node(inventoryFrame,"CloseButton").GetComponentInChildren<Text>(true);
                Assert.That(closeLabel.cachedTextGenerator.lineCount, Is.EqualTo(1));
            } : (System.Action)null);
            ui.HandleCancel();Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            var doc=AssetDatabase.LoadAssetAtPath<TheLastShift.Inspect.DocumentDefinition>("Assets/_TheLastShift/Settings/Documents/patient_echo_017.asset");
            Assert.That(ui.TryOpenInspect(doc),Is.True);
            Assert.That(Find<InspectPanel>().DisplayedBody,Is.EqualTo(doc.Body));
            yield return Shot("Inspect",ui.transform);
            ui.HandleCancel();Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            var keypad=GameObject.Find("Keypad_203_Interaction").GetComponent<KeypadController>();
            Assert.That(keypad.TryInteract(inv),Is.True);
            yield return Shot("Keypad",ui.transform);
            ui.HandleCancel();Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            Assert.That(ui.TryPause(),Is.True);
            yield return Shot("Pause",ui.transform);
            var pause=Find<PauseSettingsView>();
            pause.SettingsButton.onClick.Invoke();Assert.That(ui.State,Is.EqualTo(UIState.AudioSettings));
            yield return Shot("Settings",ui.transform,after ? () => AssertSliderHandlesFitTrack(pause) : (System.Action)null);
            ui.HandleCancel();Assert.That(ui.State,Is.EqualTo(UIState.Paused));
            pause.ResumeButton.onClick.Invoke();Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            var chase=Node(ui.transform,"ChaseWarning").gameObject;
            chase.SetActive(true);yield return Shot("Chase",ui.transform);chase.SetActive(false);

            Assert.That(Find<WatcherGameOverView>().TryPresentCaught(GameOverCause.Subject017),Is.True);
            Assert.That(Node(ui.transform,"GameOverBody").GetComponent<Text>().text,Does.Contain("Subject 017"));
            yield return Shot("GameOver",ui.transform);

            if(!after&&width==1920)
            {
                Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
                player.transform.position=new Vector3(-15.4f,4.03f,.0f);
                camera.transform.rotation=Quaternion.LookRotation(new Vector3(-4.5f,5.5f,0.5f)-camera.transform.position);
                var canvases=ui.GetComponentsInChildren<Canvas>(true);
                foreach(var canvas in canvases)canvas.enabled=false;
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("MenuPlate");
                foreach(var canvas in canvases)canvas.enabled=true;
            }
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            var ending=Find<LevelCompletionView>();inv=Find<PlayerInventory>();
            Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(inv),Is.True);
            Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv),Is.True);
            until=Time.realtimeSinceStartup+8;
            while(!ending.IsCompleted&&Time.realtimeSinceStartup<until)yield return null;
            Assert.That(ending.IsCompleted,Is.True);
            ending.Sequence.SkipToCredits();
            Assert.That(ending.Sequence.DisplayedBody,Does.Contain("Cù Đức Khoa").And.Contain("Bùi Ngọc Thiện").And.Contain("Vũ Xuân Trường").And.Contain("DM-913"));
            yield return Shot("Credits",ending.Root.transform);
        }

        static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            for(int i=0;i<3;i++)yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            for(int i=0;i<2;i++)yield return null;
        }

        [UnityTest,Timeout(45000)]
        public IEnumerator NativeMenuKeyboardFocusAndMouse()
        {
            oldBackground=Application.runInBackground;
            Application.runInBackground=true;
            InitGameView();SelectSize(1366,768);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Find<MainMenuView>();
            var settings=InputSystem.settings;
            var originalFocus=settings.backgroundBehavior;
            var property=typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode");
            var originalRouting=property?.GetValue(settings);
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                if(property!=null)property.SetValue(settings,Enum.Parse(property.PropertyType,"AllDeviceInputAlwaysGoesToGameView"));
                yield return null;
                Assert.That(EventSystem.current.currentSelectedGameObject,Is.SameAs(menu.StartButton.gameObject));
                yield return Press(keyboard,Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject,Is.SameAs(Find<PauseSettingsView>().SettingsButton.gameObject));
                yield return Press(keyboard,Key.DownArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject,Is.SameAs(menu.HelpButton.gameObject));
                yield return Press(keyboard,Key.Enter);
                Assert.That(menu.HelpVisible,Is.True);
                yield return Press(keyboard,Key.Escape);
                Assert.That(menu.HelpVisible,Is.False);

                var target=Find<PauseSettingsView>().SettingsButton;
                var initial=target.targetGraphic.canvasRenderer.GetColor();
                var point=RectTransformUtility.WorldToScreenPoint(null,target.transform.position);
                InputSystem.QueueStateEvent(mouse,new MouseState { position=point });
                yield return new WaitForSecondsRealtime(.23f);
                Assert.That(target.targetGraphic.canvasRenderer.GetColor(),Is.Not.EqualTo(initial),"Pointer hover changes visual state");
                InputSystem.QueueStateEvent(mouse,new MouseState { position=point }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState { position=point });
                yield return null;yield return null;
                Assert.That(Find<PauseSettingsView>().Settings.Root.activeSelf,Is.True);
                yield return Press(keyboard,Key.Escape);
                Assert.That(Find<PauseSettingsView>().Settings.Root.activeSelf,Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior=originalFocus;
                if(property!=null)property.SetValue(settings,originalRouting);
            }
        }

        [UnityTest,Timeout(240000)]
        public IEnumerator MatchedDossierUiAndInteractions()
        {
            oldBackground=Application.runInBackground;
            Application.runInBackground=true;Time.timeScale=1;
            InitGameView();
            yield return Capture(1920,1080);
            yield return Capture(1366,768);
            File.WriteAllLines(Path.Combine(output,"Captures.csv"),new[]{"Width,Height,Screen"}.Concat(shots));
            File.WriteAllLines(Path.Combine(output,"Layout.csv"),new[]{"Width,Screen,Text,RectW,RectH,PreferredW,PreferredH,FontSize"}.Concat(layout));
        }
    }
}
#endif
