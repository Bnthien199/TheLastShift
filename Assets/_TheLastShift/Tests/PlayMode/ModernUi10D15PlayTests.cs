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
    public sealed class ModernUi10D15PlayTests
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
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.15 temporary capture"},null);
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

        IEnumerator Shot(string name, Transform root)
        {
            Canvas.ForceUpdateCanvases();
            for(int i=0;i<10;i++)yield return null;
            Assert.That(Screen.width, Is.EqualTo(currentWidth));
            Assert.That(Screen.height, Is.EqualTo(currentWidth == 1920 ? 1080 : 768));
            var buttons = root.GetComponentsInChildren<Button>(false).Where(b=>b.interactable).ToArray();
            var rects = new List<Rect>();
            foreach(var button in buttons)
            {
                var corners = new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                var rect = Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(-1), name+"/"+button.name);
                Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(-1), name+"/"+button.name);
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(Screen.width+1), name+"/"+button.name);
                Assert.That(rect.yMax, Is.LessThanOrEqualTo(Screen.height+1), name+"/"+button.name);
                Assert.That(rect.height, Is.GreaterThanOrEqualTo(40), name+"/"+button.name);
                foreach(var other in rects) Assert.That(rect.Overlaps(other), Is.False, name+" overlapping buttons");
                rects.Add(rect);
            }
            foreach(var text in root.GetComponentsInChildren<Text>(false).Where(t=>t.enabled&&!string.IsNullOrWhiteSpace(t.text)))
            {
                var rect=text.rectTransform.rect;
                layout.Add(FormattableString.Invariant($"{currentWidth},{name},{text.name},{rect.width:F2},{rect.height:F2},{text.preferredHeight:F2}"));
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(rect.height+1),name+"/"+text.name+" clipped text");
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(output,currentWidth+"_"+name+".png"));
            for(int i=0;i<5;i++)yield return null;
        }

        IEnumerator Capture(int width,int height)
        {
            currentWidth=width;SelectSize(width,height);
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            var menu=Find<MainMenuView>();
            after=menu.GetComponentsInChildren<Transform>(true).Any(x=>x.name=="M15_Location");
            output=Path.GetFullPath("Logs/Prompt10D15/"+(after?"After":"Before"));Directory.CreateDirectory(output);
            yield return Shot("Menu", menu.transform);
            menu.HelpButton.onClick.Invoke(); Assert.That(menu.HelpVisible,Is.True);
            yield return Shot("Guide",menu.transform);
            menu.CloseHelpButton.onClick.Invoke();
            var preferences=Find<PauseSettingsView>();preferences.SettingsButton.onClick.Invoke();
            yield return Shot("Settings",menu.transform);
            preferences.Settings.Back.onClick.Invoke();
            menu.StartButton.onClick.Invoke();
            var end=Time.realtimeSinceStartup+15;
            while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<end)yield return null;
            yield return null;Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("HospitalLevel"));
            var ui=Find<UIStateManager>();var panel=Find<InventoryPanel>();var inv=Find<PlayerInventory>();
            Assert.That(ui.HandleTab(),Is.True);Assert.That(panel.DisplayedCount,Is.Zero);
            yield return Shot("InventoryEmpty",ui.transform);
            Assert.That(ui.HandleTab(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            var items=AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/_TheLastShift/Settings/Items"})
                .Select(guid=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            foreach(var item in items)Assert.That(inv.TryAdd(item),Is.True);
            Assert.That(ui.HandleTab(),Is.True);Assert.That(panel.DisplayedCount,Is.EqualTo(items.Length));
            var longest=items.OrderByDescending(item=>item.Description.Length).First();
            int index=Array.IndexOf(items,longest);Assert.That(panel.SelectItem(index),Is.True);
            Assert.That(panel.SelectedDescription,Is.EqualTo(longest.Description));
            yield return Shot("InventoryFull",ui.transform);
            Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            Assert.That(ui.TryPause(),Is.True);
            yield return Shot("Pause",ui.transform);
            var pause=Find<PauseSettingsView>();
            pause.MenuButton.onClick.Invoke();Assert.That(pause.ConfirmationVisible,Is.True);
            yield return Shot("ReturnMenuConfirmation",ui.transform);
            Assert.That(ui.HandleCancel(),Is.True);Assert.That(pause.ConfirmationVisible,Is.False);
            Assert.That(ui.State,Is.EqualTo(UIState.Paused));
            Assert.That(ui.Resume(),Is.True);
        }

        [UnityTest,Timeout(180000)]
        public IEnumerator CaptureAndValidateMenuInventoryAtTwoResolutions()
        {
            oldBackground=Application.runInBackground;Application.runInBackground=true;InitGameView();
            yield return Capture(1920,1080);
            yield return Capture(1366,768);
            File.WriteAllLines(Path.Combine(output,"Layout.csv"),new[]{"width,screen,name,rectWidth,rectHeight,preferredHeight"}.Concat(layout));
        }
    }
}
#endif
