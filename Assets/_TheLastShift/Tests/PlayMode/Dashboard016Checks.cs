using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Progression;
using TheLastShift.UI;

namespace TheLastShift.Tests
{
    public class Dashboard016Checks
    {
        private static Transform Card=>GameObject.Find("LearningDashboard").transform.Find("Report");
        private static IEnumerator Click(Button button)
        {
            yield return null;Canvas.ForceUpdateCanvases();Assert.That(button && button.interactable,Is.True);
            var canvas=button.GetComponentInParent<Canvas>();var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,button.transform.position);
            var pointer=new PointerEventData(EventSystem.current){position=point};var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);Assert.That(hits,Is.Not.Empty);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.SameAs(button),button.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
        internal static IEnumerator CheckCompletedRun(GameProgressionManager game)
        {
            var r=game.Reports.Snapshot;string path=game.Reports.Store.PathFor(r.runId);
            Assert.That(File.Exists(path),Is.True);
            Assert.That(r.competencies[0].earnedPoints,Is.EqualTo(80));Assert.That(r.competencies[0].coveragePercent,Is.EqualTo(80));
            Assert.That(r.competencies[1].earnedPoints,Is.EqualTo(100));
            if (game.Missions.Mode == RecoveryMode.PCScanner)
            {
                Assert.That(r.competencies[2].earnedPoints, Is.EqualTo(50));
                Assert.That(r.competencies[2].coveragePercent, Is.EqualTo(50));
                Assert.That(r.modelVersion, Is.EqualTo("integration-fixture"));
                Assert.That(r.evidence.Any(x => x.eventId == "ar_clue_discovered"), Is.True);
                Assert.That(r.evidence.Any(x => x.eventId == "ar_circuit_verified"), Is.False);
            }
            else
            {
                Assert.That(r.competencies[2].earnedPoints, Is.Null);
                Assert.That(r.competencies[2].coveragePercent, Is.Zero);
                Assert.That(r.modelVersion, Is.Null);
            }
            string original=File.ReadAllText(path);game.Reports.Save();Assert.That(File.ReadAllText(path),Is.EqualTo(original));
            Debug.Log("REPORT016_JSON "+path);
            var ending=Object.FindFirstObjectByType<LevelCompletionView>();
            yield return Click(ending.MenuButton);Assert.That(ending.DashboardVisible,Is.True);
            int w=Screen.width,h=Screen.height;var mode=Screen.fullScreenMode;
            foreach(int width in new[]{1280,1600,1920})
            {
                if(!Application.isEditor)
                {
                    Screen.SetResolution(width,width*9/16,FullScreenMode.Windowed);
                    double until=Time.realtimeSinceStartupAsDouble+5;
                    while((Screen.width!=width || Screen.height!=width*9/16) && Time.realtimeSinceStartupAsDouble<until)yield return null;
                    Assert.That(Screen.width,Is.EqualTo(width));Assert.That(Screen.height,Is.EqualTo(width*9/16));
                }
                for(int i=0;i<3;i++)
                {
                    yield return Click(Card.Find("Tab"+i).GetComponent<Button>());
                    var reader=Card.Find("Reader").GetComponent<ScrollRect>();var body=reader.GetComponentInChildren<Text>().text;
                    Assert.That(body,Does.Contain(i==0?"80/80":i==1?"Not Assessed":"Lượt yêu cầu gợi ý"));
                    if(i==1)
                    {
                        Assert.That(reader.content.rect.height,Is.GreaterThan(reader.viewport.rect.height));
                        ExecuteEvents.Execute(reader.gameObject,new PointerEventData(EventSystem.current){scrollDelta=new Vector2(0,-14)},ExecuteEvents.scrollHandler);
                        yield return null;Assert.That(reader.verticalNormalizedPosition,Is.LessThan(.99f));reader.verticalNormalizedPosition=1;
                    }
                    if(!Application.isEditor && width==1920)
                    {
                        yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();
                        try{string image=Path.Combine(Application.temporaryCachePath,"Phase016_Tab"+i+".png");File.WriteAllBytes(image,texture.EncodeToPNG());Debug.Log("REPORT016_IMAGE "+image);}
                        finally{Object.Destroy(texture);}
                    }
                }
            }
            if(!Application.isEditor)Screen.SetResolution(w,h,mode);
            yield return Click(Card.Find("Menu").GetComponent<Button>());
        }
        internal static IEnumerator PlayAgainFromSavedReport()
        {
            yield return Click(GameObject.Find("LatestLearningReport").GetComponent<Button>());
            yield return Click(Card.Find("NewRun").GetComponent<Button>());
        }
        [UnityTest] public IEnumerator PreviouslySavedRunOpensAfterPlayerLaunch()
        {
            var store=LearningReportStore.ForPlayer();
            if(store.Latest(out _)==null)yield return new MissionV2PlayTests().VerifiedBenchAndEnding();
            var prior=store.Latest(out _);Assert.That(prior,Is.Not.Null);
            yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
            yield return Click(GameObject.Find("LatestLearningReport").GetComponent<Button>());
            Assert.That(Card.Find("Reader/Content/Text").GetComponent<Text>().text,Does.Contain(prior.executionMode));
            yield return Click(Card.Find("NewRun").GetComponent<Button>());
            double until=Time.realtimeSinceStartupAsDouble+12;
            while(!Object.FindFirstObjectByType<GameProgressionManager>() && Time.realtimeSinceStartupAsDouble<until)yield return null;
            yield return null;Assert.That(Object.FindFirstObjectByType<GameProgressionManager>().Missions.RunId,Is.Not.EqualTo(prior.runId));
            Assert.That(store.Read(prior.runId).completedUtc,Is.EqualTo(prior.completedUtc));Debug.Log("REPORT016_REOPEN "+prior.runId);
        }
    }
}
