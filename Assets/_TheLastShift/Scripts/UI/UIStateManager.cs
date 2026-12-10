using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastShift.Player;
using TheLastShift.Interaction;
using TheLastShift.Inspect;

namespace TheLastShift.UI
{
    // UIStateManager owns every overlay transition and gameplay input gate.
    public enum UIState { Gameplay, Inventory, Inspect, Puzzle, GameOver, Completion, Paused, AudioSettings }

    [DefaultExecutionOrder(-200), DisallowMultipleComponent]
    public sealed class UIStateManager : MonoBehaviour
    {
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private FlashlightController flashlight;
        [SerializeField] private InventoryPanel inventoryPanel;
        [SerializeField] private InspectPanel inspectPanel;
        [SerializeField] private GameplayHUD gameplayHUD;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private UnityEngine.EventSystems.EventSystem eventSystem;
        private GameObject activePuzzleRoot;
        private GameObject pauseRoot;
        internal Func<bool> DeferPuzzleClose {get;set;}
        internal bool ModuleInteraction {get;set;}
        internal Func<bool> CloseHint {get;set;}
        public Func<bool> DismissPauseDialog {get;set;}
        public bool IsPaused => State==UIState.Paused || State==UIState.AudioSettings;
        public void ConfigurePause(GameObject root){pauseRoot=root;}
        public bool TryPause(){if(!isActiveAndEnabled||State!=UIState.Gameplay||pauseRoot==null)return false;BeginOverlay(UIState.Paused);pauseRoot.SetActive(true);Time.timeScale=0;Cursor.visible=true;Cursor.lockState=CursorLockMode.None;return true;}
        public bool Resume(){if(!IsPaused)return false;Time.timeScale=1;return CloseOverlay();}
        public bool OpenPauseSettings(){if(State!=UIState.Paused)return false;State=UIState.AudioSettings;StateChanged?.Invoke(State);return true;}
        public bool ClosePauseSettings(){if(State!=UIState.AudioSettings)return false;State=UIState.Paused;StateChanged?.Invoke(State);return true;}
        private InputAction inventoryAction, cancelAction;
        private bool restoreMovement, restoreInteraction, restoreFlashlight;
        public UIState State { get; private set; } = UIState.Gameplay;
        public event Action<UIState> StateChanged;

        private void Awake()
        {
            inventoryAction = inputActions != null ? inputActions.FindAction("UI/Inventory")?.Clone() : null;
            cancelAction = inputActions != null ? inputActions.FindAction("UI/Cancel")?.Clone() : null;
            if (inventoryPanel != null && inventoryPanel.CloseButton != null)
                inventoryPanel.CloseButton.onClick.AddListener(CloseFromButton);
            if (inspectPanel != null && inspectPanel.CloseButton != null)
                inspectPanel.CloseButton.onClick.AddListener(CloseFromButton);
            if (inventoryPanel != null) inventoryPanel.Hide();
            if (inspectPanel != null) inspectPanel.Hide();
        }
        private void OnEnable() { inventoryAction?.Enable(); cancelAction?.Enable(); }
        private void OnDisable()
        {
            inventoryAction?.Disable(); cancelAction?.Disable();
            if (State != UIState.Gameplay) CloseOverlay();
        }
        private void OnDestroy() { inventoryAction?.Dispose(); cancelAction?.Dispose(); }
        private void Update()
        {
            if (cancelAction != null && cancelAction.WasPressedThisFrame() && HandleCancel()) return;
            if (inventoryAction != null && inventoryAction.WasPressedThisFrame()) HandleTab();
        }
        private void CloseFromButton() => CloseOverlay();
        public bool HandleTab()
        {
            if (State != UIState.Gameplay && State != UIState.Inventory) return false;
            return State == UIState.Inventory ? CloseOverlay() : TryOpenInventory();
        }
        public bool HandleCancel(){if(CloseHint?.Invoke()==true)return true;if(IsTerminal)return false;if(State==UIState.AudioSettings)return ClosePauseSettings();if(State==UIState.Paused){if(DismissPauseDialog!=null&&DismissPauseDialog())return true;return Resume();}return State==UIState.Gameplay?TryPause():CloseOverlay();}
        public bool TryOpenInventory()
        {
            if (!isActiveAndEnabled || State != UIState.Gameplay || inventoryPanel == null) return false;
            BeginOverlay(UIState.Inventory);
            inventoryPanel.Show();
            if (eventSystem != null) eventSystem.SetSelectedGameObject(inventoryPanel.CloseButton.gameObject);
            return true;
        }
        public bool TryOpenInspect(DocumentDefinition document)
        {
            if (!isActiveAndEnabled || State != UIState.Gameplay || inspectPanel == null ||
                document == null || !document.IsValid) return false;
            BeginOverlay(UIState.Inspect);
            inspectPanel.Show(document);
            if (eventSystem != null) eventSystem.SetSelectedGameObject(inspectPanel.CloseButton.gameObject);
            return true;
        }
        public bool TryOpenPuzzle(GameObject root, GameObject firstSelection=null)
        {
            if(!isActiveAndEnabled || State!=UIState.Gameplay || root==null || root==gameObject || !root.transform.IsChildOf(transform))return false;
            activePuzzleRoot=root;BeginOverlay(UIState.Puzzle);root.SetActive(true);
            if(eventSystem!=null)eventSystem.SetSelectedGameObject(firstSelection);
            return true;
        }
        public bool IsTerminal => State == UIState.GameOver || State == UIState.Completion;
        public bool TryOpenCompletion(GameObject root, GameObject firstSelection=null)
        {
            if(!isActiveAndEnabled || IsTerminal || root==null || root==gameObject || !root.transform.IsChildOf(transform)) return false;
            if(ModuleInteraction)return false;
            if(State!=UIState.Gameplay) CloseOverlay();
            activePuzzleRoot=root; BeginOverlay(UIState.Completion); root.SetActive(true);
            if(eventSystem!=null) eventSystem.SetSelectedGameObject(firstSelection);
            return true;
        }
        public bool TryOpenGameOver(GameObject root,GameObject firstSelection=null,Action accepted=null)
        {
            if(!isActiveAndEnabled||IsTerminal||root==null||root==gameObject||!root.transform.IsChildOf(transform))return false;
            if(IsPaused || (State==UIState.Puzzle && Time.timeScale==0)) return false;
            if(State!=UIState.Gameplay)CloseOverlay();
            activePuzzleRoot=root;BeginOverlay(UIState.GameOver,accepted);root.SetActive(true);
            if(eventSystem!=null)eventSystem.SetSelectedGameObject(firstSelection);
            return true;
        }
        private void BeginOverlay(UIState state,Action accepted=null)
        {
            restoreMovement = firstPersonController != null && firstPersonController.GameplayInputEnabled;
            restoreInteraction = interaction != null && interaction.enabled;
            restoreFlashlight = flashlight != null && flashlight.enabled;
            State = state;
            if (firstPersonController != null) firstPersonController.SetGameplayInputEnabled(false);
            if (interaction != null) interaction.enabled = false;
            if (flashlight != null) flashlight.enabled = false;
            if (gameplayHUD != null) gameplayHUD.SetGameplayVisible(false);
            accepted?.Invoke();
            StateChanged?.Invoke(State);
        }
        public bool CloseOverlay()
        {
            if (State == UIState.Gameplay || IsTerminal) return false;
            if(State==UIState.Puzzle && DeferPuzzleClose?.Invoke()==true)return false;
            if(IsPaused){Time.timeScale=1;if(pauseRoot!=null)pauseRoot.SetActive(false);}
            if (inventoryPanel != null) inventoryPanel.Hide();
            if (inspectPanel != null) inspectPanel.Hide();
            if(activePuzzleRoot!=null)activePuzzleRoot.SetActive(false);
            activePuzzleRoot=null;
            State = UIState.Gameplay;
            if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
            if (firstPersonController != null) firstPersonController.SetGameplayInputEnabled(restoreMovement);
            if (interaction != null) interaction.enabled = restoreInteraction;
            if (flashlight != null) flashlight.enabled = restoreFlashlight;
            if (gameplayHUD != null) gameplayHUD.SetGameplayVisible(true);
            StateChanged?.Invoke(State);
            return true;
        }
    }
}

