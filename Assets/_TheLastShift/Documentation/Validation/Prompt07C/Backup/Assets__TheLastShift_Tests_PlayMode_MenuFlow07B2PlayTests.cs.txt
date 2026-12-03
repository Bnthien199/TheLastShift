using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using TheLastShift.UI;
using TheLastShift.AI;
using TheLastShift.Inventory;
using TheLastShift.Progression;
namespace TheLastShift.Tests
{
 public sealed class MenuFlow07B2PlayTests
 {
  [UnitySetUp]public IEnumerator Menu(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/MainMenu.unity");yield return null;}
  [UnityTearDown]public IEnumerator Reset(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");}
  [UnityTest]public IEnumerator HelpOpensClosesAndBlocksUnderlyingButtons(){var m=Object.FindAnyObjectByType<MainMenuView>();m.HelpButton.onClick.Invoke();yield return null;Assert.That(m.HelpVisible,Is.True);Assert.That(m.StartButton.interactable,Is.False);m.StartNewGame();Assert.That(m.IsLoading,Is.False);m.CloseHelpButton.onClick.Invoke();Assert.That(m.HelpVisible,Is.False);Assert.That(m.StartButton.interactable,Is.True);}
  [UnityTest]public IEnumerator EditorQuitProvidesSafeFeedback(){var m=Object.FindAnyObjectByType<MainMenuView>();m.QuitButton.onClick.Invoke();yield return null;Assert.That(m.EditorQuitRequested,Is.True);Assert.That(Application.isPlaying,Is.True);Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));}
  [UnityTest]public IEnumerator ActualStartButtonLoadsOneFreshHospital(){int loads=0;UnityEngine.Events.UnityAction<Scene,LoadSceneMode> loaded=(s,mode)=>{if(s.name=="HospitalLevel")loads++;};SceneManager.sceneLoaded+=loaded;try{var m=Object.FindAnyObjectByType<MainMenuView>();Time.timeScale=0;m.StartButton.onClick.Invoke();m.StartButton.onClick.Invoke();float end=Time.realtimeSinceStartup+10;while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<end)yield return null;yield return null;Assert.That(loads,Is.EqualTo(1));Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(Object.FindAnyObjectByType<PlayerInventory>().Items,Is.Empty);Assert.That(Object.FindAnyObjectByType<WatcherAI>().State,Is.EqualTo(WatcherState.Dormant));Assert.That(Object.FindAnyObjectByType<GameProgressionManager>().ExitReady,Is.False);Assert.That(Object.FindAnyObjectByType<UIStateManager>().State,Is.EqualTo(UIState.Gameplay));Assert.That(Object.FindAnyObjectByType<LevelCompletionView>().IsCompleted,Is.False);Assert.That(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length,Is.EqualTo(1));Assert.That(Object.FindAnyObjectByType<WatcherContactAnimator>().IsInitialized,Is.True);}finally{SceneManager.sceneLoaded-=loaded;}}
 }
}
