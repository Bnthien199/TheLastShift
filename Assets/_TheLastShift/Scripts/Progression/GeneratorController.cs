using UnityEngine;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.UI;
namespace TheLastShift.Progression
{
    public sealed class GeneratorController : MonoBehaviour,IInteractable
    {
        [SerializeField] private FuseBoxController fuseBox;
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private UIStateManager uiState;
        [SerializeField] private GameplayHUD hud;
        [SerializeField] private Light poweredIndicator;
        public string InteractionPrompt => progression!=null && progression.IsFlagSet(GameProgressionManager.PowerRestored)?"Máy phát đang hoạt động":"Khởi động máy phát";
        public bool CanInteract(PlayerInventory inventory) => isActiveAndEnabled && uiState!=null && uiState.State==UIState.Gameplay;
        private void Start(){RefreshIndicator();if(progression!=null) progression.FlagChanged+=OnFlag;}
        private void OnDestroy(){if(progression!=null) progression.FlagChanged-=OnFlag;}
        private void OnFlag(string id){if(id==GameProgressionManager.PowerRestored)RefreshIndicator();}
        private void RefreshIndicator(){if(poweredIndicator!=null)poweredIndicator.enabled=progression!=null&&progression.IsFlagSet(GameProgressionManager.PowerRestored);}
        public bool TryInteract(PlayerInventory inventory)
        {
            if(!CanInteract(inventory)||progression==null||fuseBox==null)return false;
            if(!fuseBox.BothInstalled){hud?.ShowNotification("Cần lắp đủ hai cầu chì trước khi khởi động.");return false;}
            if(!fuseBox.Sealed){hud?.ShowNotification("Kiểm tra và đóng nắp tủ trước khi khởi động.");return false;}
            if(!progression.SetFlag(GameProgressionManager.PowerRestored)){hud?.ShowNotification("Máy phát đang hoạt động.");return false;}
            RefreshIndicator();hud?.ShowNotification("ĐÃ KHÔI PHỤC ĐIỆN. Lối cầu thang đã được cấp nguồn.");return true;
        }
    }
}