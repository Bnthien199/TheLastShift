using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TheLastShift.AI;
namespace TheLastShift.UI
{
    public enum GameOverCause { Watcher, Subject017 }

    [DisallowMultipleComponent]
    public sealed class WatcherGameOverView : MonoBehaviour
    {
        [SerializeField] private WatcherAI watcher;
        [SerializeField] private UIStateManager uiState;
        [SerializeField] private GameObject gameOverRoot,chaseRoot;
        [SerializeField] private Button retryButton,menuButton;
        [SerializeField] private string hospitalScenePath="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
        [SerializeField] private string menuScenePath="Assets/_TheLastShift/Scenes/MainMenu.unity";
        private const string Subject017Message="Bạn đã bị Subject 017 bắt.\nThử lại sẽ bắt đầu bệnh viện từ đầu.";
        private Text gameOverBody;
        private string watcherMessage;
        private bool loading;
        public bool IsLoading=>loading;
        private void Awake()
        {
            foreach (var label in gameOverRoot.GetComponentsInChildren<Text>(true))
            {
                if (label.name != "GameOverBody") continue;
                gameOverBody = label;
                watcherMessage = label.text;
                break;
            }
            gameOverRoot.SetActive(false);chaseRoot.SetActive(false);
            retryButton.onClick.AddListener(RetryFromBeginning);menuButton.onClick.AddListener(ReturnToMenu);
        }
        private void OnEnable(){if(watcher!=null)watcher.StateChanged+=OnState;}
        private void OnDisable(){if(watcher!=null)watcher.StateChanged-=OnState;}
        private void OnDestroy(){if(retryButton!=null)retryButton.onClick.RemoveListener(RetryFromBeginning);if(menuButton!=null)menuButton.onClick.RemoveListener(ReturnToMenu);}
        private void OnState(WatcherState state)
        {
            if(chaseRoot!=null)chaseRoot.SetActive(state==WatcherState.Chase);
            if(state==WatcherState.Caught)TryPresentCaught(GameOverCause.Watcher);
        }
        public int PresentedCatchCount{get;private set;}
        public bool TryPresentCaught(GameOverCause cause, System.Action accepted=null)
        {
            if (uiState == null || !uiState.TryOpenGameOver(gameOverRoot, retryButton.gameObject, () =>
                {
                    if (gameOverBody != null)
                        gameOverBody.text = cause == GameOverCause.Subject017 ? Subject017Message : watcherMessage;
                    accepted?.Invoke();
                })) return false;
            if(chaseRoot!=null)chaseRoot.SetActive(false);PresentedCatchCount++;return true;
        }
        public int RetryBuildIndex=>SceneUtility.GetBuildIndexByScenePath(hospitalScenePath);
        public int MenuBuildIndex=>SceneUtility.GetBuildIndexByScenePath(menuScenePath);
        public void RetryFromBeginning()=>RequestScene(RetryBuildIndex);
        public void ReturnToMenu()=>RequestScene(MenuBuildIndex);
        private void RequestScene(int buildIndex)
        {
            if(loading||uiState==null||uiState.State!=UIState.GameOver||buildIndex<0||!Application.isPlaying)return;
            loading=true;retryButton.interactable=false;menuButton.interactable=false;Time.timeScale=1;
            if(SceneManager.LoadSceneAsync(buildIndex,LoadSceneMode.Single)==null)
            {loading=false;retryButton.interactable=true;menuButton.interactable=true;}
        }
    }
}