using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TheLastShift.AI;
using TheLastShift.Progression;
using TheLastShift.UI;
using TheLastShift.Player;

namespace TheLastShift.Tests
{
    public class Journal015Tests
    {
        private static Transform Panel=>GameObject.Find("ResearchJournal").transform;
        private static Text Reader=>Panel.Find("Reader/Content/Text").GetComponent<Text>();
        private static RaycastResult Hit(Transform element)
        {
            Canvas.ForceUpdateCanvases();
            var canvas=element.GetComponentInParent<Canvas>();
            var pos=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,element.position);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=pos},hits);
            Assert.That(hits,Is.Not.Empty,element.name);return hits[0];
        }
        internal static IEnumerator Click(string path)
        {
            yield return null;
            var button=Panel.Find(path).GetComponent<Button>();var hit=Hit(button.transform);
            Assert.That(hit.gameObject.GetComponentInParent<Button>(),Is.SameAs(button),path);
            ExecuteEvents.ExecuteHierarchy(hit.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
        }
        [UnityTest] public IEnumerator JournalLayoutSafetyAndRunIsolation()
        {
            Time.timeScale=1;yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            var game=Object.FindFirstObjectByType<GameProgressionManager>();var hints=game.Hints;
            var ui=Object.FindFirstObjectByType<UIStateManager>();
            var player=Object.FindFirstObjectByType<FirstPersonController>();
            var initial=game.Missions.RunId;
            int oldW=Screen.width,oldH=Screen.height;var oldMode=Screen.fullScreenMode;
            foreach(int width in new[]{1280,1600,1920})
            {
                if(!Application.isEditor)
                {
                    int height=width*9/16;Screen.SetResolution(width,height,FullScreenMode.Windowed);
                    double end=Time.realtimeSinceStartupAsDouble+5;
                    while((Screen.width!=width || Screen.height!=height)&&Time.realtimeSinceStartupAsDouble<end)yield return null;
                    Assert.That(Screen.width,Is.EqualTo(width));Assert.That(Screen.height,Is.EqualTo(height));
                }
                double start=Time.realtimeSinceStartupAsDouble;
                Assert.That(hints.OpenJournal(),Is.True);
                double open=(Time.realtimeSinceStartupAsDouble-start)*1000;
                Assert.That(Time.timeScale,Is.Zero);Assert.That(player.GameplayInputEnabled,Is.False);
                Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));
                Assert.That(Object.FindFirstObjectByType<WatcherGameOverView>().TryPresentCaught(GameOverCause.Subject017),Is.False);
                Assert.That(Reader.text,Does.Contain("Chưa có"));
                yield return Click("Tab1");Assert.That(Reader.text,Does.Contain("Chưa có"));
                yield return Click("Tab2");
                yield return Click("Records/Content/Record1");
                Assert.That(Reader.text,Is.EqualTo("Chưa mở"));
                yield return Click("Tab3");Assert.That(Reader.text,Does.Not.Contain("1408"));
                var corners=new Vector3[4];((RectTransform)Panel).GetWorldCorners(corners);
                var canvas=Panel.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                var min=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);var max=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
                Assert.That(min.x>=0 && min.y>=0 && max.x<=Screen.width && max.y<=Screen.height,Is.True);
                start=Time.realtimeSinceStartupAsDouble;Assert.That(ui.HandleCancel(),Is.True);
                double close=(Time.realtimeSinceStartupAsDouble-start)*1000;
                Debug.Log(System.FormattableString.Invariant($"JOURNAL015 {Screen.width}x{Screen.height} openMs={open:F2} closeMs={close:F2}"));
                Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Assert.That(player.GameplayInputEnabled,Is.True);
                Assert.That(ui.TryOpenInventory(),Is.True);Assert.That(hints.OpenJournal(),Is.False);Assert.That(ui.HandleCancel(),Is.True);
                Assert.That(ui.TryPause(),Is.True);Assert.That(hints.OpenJournal(),Is.True);yield return Click("Close");
                Assert.That(ui.State,Is.EqualTo(UIState.Paused));Assert.That(ui.OpenPauseSettings(),Is.True);
                Assert.That(hints.OpenJournal(),Is.False);Assert.That(ui.ClosePauseSettings() && ui.Resume(),Is.True);
                Assert.That(game.Missions.LearningActions,Is.Empty);
            }
            if(!Application.isEditor)Screen.SetResolution(oldW,oldH,oldMode);
            Assert.That(Object.FindFirstObjectByType<WatcherGameOverView>().TryPresentCaught(GameOverCause.Watcher),Is.True);
            Assert.That(hints.OpenJournal(),Is.False);
            Object.FindFirstObjectByType<WatcherGameOverView>().RetryFromBeginning();
            double until=Time.realtimeSinceStartupAsDouble+12;
            while(game && Time.realtimeSinceStartupAsDouble<until)yield return null;
            yield return null;var fresh=Object.FindFirstObjectByType<GameProgressionManager>();
            Assert.That(fresh.Missions.RunId,Is.Not.EqualTo(initial));Assert.That(fresh.Hints.OpenJournal(),Is.True);
            Assert.That(Reader.text,Does.Contain("Chưa có"));Assert.That(fresh.Hints.Level,Is.EqualTo(1));Assert.That(fresh.Hints.Close(),Is.True);
        }

        internal static IEnumerator ArchiveAfterAnalysis(GameProgressionManager game)
        {
            int count=game.Missions.LearningActions.Count;
            Assert.That(game.Hints.OpenJournal(),Is.True);
            yield return Click("Records/Content/Record0");
            Assert.That(Reader.text,Does.Contain("101"));
            var scroll=Panel.Find("Records").GetComponent<ScrollRect>();
            var hit=Hit(scroll.transform);
            var wheel=new PointerEventData(EventSystem.current){scrollDelta=new Vector2(0,-30)};
            ExecuteEvents.ExecuteHierarchy(hit.gameObject,wheel,ExecuteEvents.scrollHandler);
            yield return null;
            Assert.That(scroll.verticalNormalizedPosition,Is.LessThan(.99f));
            yield return Click("Tab1");yield return Click("Tab0");
            for(int tab=0;tab<4;tab++)
            {
                yield return Click("Tab"+tab);
                if(tab==0)
                {
                    yield return Click("Records/Content/Record4");
                    Assert.That(Reader.text,Does.Contain("14/08/2014"));
                    var reader=Panel.Find("Reader").GetComponent<ScrollRect>();
                    if(reader.content.rect.height>reader.viewport.rect.height+1)
                    {
                        var target=Hit(reader.transform);
                        ExecuteEvents.ExecuteHierarchy(target.gameObject,wheel,ExecuteEvents.scrollHandler);
                        yield return null;
                        Assert.That(reader.verticalNormalizedPosition,Is.LessThan(.99f));
                        Debug.Log("JOURNAL015_READER scrolled actual patient record");
                        reader.verticalNormalizedPosition=1;
                    }
                    else Debug.Log("JOURNAL015_READER full patient record fits");
                }
                if(!Application.isEditor)
                {
                    yield return new WaitForEndOfFrame();
                    var tex=ScreenCapture.CaptureScreenshotAsTexture();
                    try
                    {
                        var path=Path.Combine(Application.temporaryCachePath,"Phase015_Tab"+tab+".png");
                        File.WriteAllBytes(path,tex.EncodeToPNG());Debug.Log("JOURNAL015_CAPTURE "+path);
                    }
                    finally{Object.Destroy(tex);}
                }
            }
            Assert.That(game.Missions.LearningActions.Count,Is.EqualTo(count));Assert.That(game.Hints.Close(),Is.True);
        }
    }
}
