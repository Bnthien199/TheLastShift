using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TheLastShift.Progression;
using TheLastShift.UI;

namespace TheLastShift.Tests
{
    public class SmartHintViewTests
    {
        [UnityTest] public IEnumerator HintControlsLayoutAndOwnership()
        {
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            var core=Object.FindFirstObjectByType<GameProgressionManager>();
            var ui=Object.FindFirstObjectByType<UIStateManager>(); var hint=core.Hints;
            int oldWidth=Screen.width, oldHeight=Screen.height;
            var mode=Screen.fullScreenMode;
            foreach(int width in new[]{1280,1600,1920})
            {
                int height=width*9/16;
                if(!Application.isEditor)
                {
                    Screen.SetResolution(width,height,FullScreenMode.Windowed);
                    double until=Time.realtimeSinceStartupAsDouble+4;
                    while((Screen.width!=width || Screen.height!=height) && Time.realtimeSinceStartupAsDouble<until)yield return null;
                    Assert.That(new Vector2Int(Screen.width,Screen.height),Is.EqualTo(new Vector2Int(width,height)));
                }
                var actions=core.Missions.LearningActions.Count;
                double start=Time.realtimeSinceStartupAsDouble;
                bool opened=hint.Open();
                double openMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
                Debug.Log(System.FormattableString.Invariant($"HINT014 open {Screen.width}x{Screen.height} ms={openMs:F2}"));
                Assert.That(opened,Is.True);Assert.That(hint.Level,Is.EqualTo(1));
                Assert.That(Time.timeScale,Is.Zero); Assert.That(ui.State,Is.EqualTo(UIState.Paused));
                int token=hint.RequestId;
                yield return Survival013Tests.Sample("hint-visible-"+width,40);
                Assert.That(hint.Step(token,1) && hint.Step(token,1),Is.True);
                Assert.That(hint.Step(token,1),Is.False);
                Assert.That(hint.Step(token,-1),Is.True);
                Canvas.ForceUpdateCanvases();
                var card=GameObject.Find("SmartHints").transform.Find("Dossier");
                var buttons=card.GetComponentsInChildren<Button>();
                var corners=new Vector3[4];
                float right=-1;
                foreach(var button in buttons)
                {
                    ((RectTransform)button.transform).GetWorldCorners(corners);
                    var canvas=button.GetComponentInParent<Canvas>();
                    Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                    var a=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);
                    var b=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
                    Assert.That(a.x,Is.GreaterThan(right));Assert.That(b.x,Is.LessThanOrEqualTo(Screen.width));
                    Assert.That(a.y,Is.GreaterThanOrEqualTo(0));Assert.That(b.y,Is.LessThanOrEqualTo(Screen.height));
                    right=b.x;
                    var es=UnityEngine.EventSystems.EventSystem.current;
                    var pointer=new UnityEngine.EventSystems.PointerEventData(es){position=(a+b)/2};
                    var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    es.RaycastAll(pointer,hits);
                    Assert.That(hits.Count,Is.Positive);
                    Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.SameAs(button));
                }
                // Measure wrapping of the whole offline catalog with the production font and text rectangle.
                var text=card.Find("Content").GetComponent<Text>();
                var entries=(System.Collections.Generic.Dictionary<string,HintEntry>)typeof(SmartHintCatalog)
                    .GetField("entries",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
                foreach(var entry in entries.Values)
                    for(int level=1;level<=3;level++)
                    {
                        text.text=entry.Content(level);
                        Assert.That(text.preferredHeight,Is.LessThanOrEqualTo(text.rectTransform.rect.height+1),entry.HintId(level));
                    }
                text.text=hint.Current.Content(hint.Level);
                foreach(var label in card.GetComponentsInChildren<Text>())
                    Assert.That(label.preferredHeight,Is.LessThanOrEqualTo(label.rectTransform.rect.height+1),label.name);
                Assert.That(core.Missions.LearningActions.Count,Is.EqualTo(actions));
                Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Assert.That(Time.timeScale,Is.EqualTo(1));
                Assert.That(ui.TryPause(),Is.True);Assert.That(hint.Open(),Is.True);Assert.That(hint.Step(token,1),Is.False);
                Assert.That(hint.Level,Is.EqualTo(2));
                Assert.That(hint.Step(hint.RequestId,-1),Is.True);
                Assert.That(hint.Close(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Paused));
                Assert.That(ui.OpenPauseSettings(),Is.True);Assert.That(hint.Open(),Is.False);
                Assert.That(ui.ClosePauseSettings() && ui.Resume(),Is.True);
            }
            if(!Application.isEditor)Screen.SetResolution(oldWidth,oldHeight,mode);
        }
    }
}
