using UnityEngine;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.UI;
namespace TheLastShift.Progression
{
    public sealed class IsolationConsole : MonoBehaviour,IInteractable
    {
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private UIStateManager uiState;
        [SerializeField] private GameplayHUD hud;
        public string InteractionPrompt=>"Mở khóa khu cách ly";
        public bool CanInteract(PlayerInventory inventory)=>isActiveAndEnabled&&uiState!=null&&uiState.State==UIState.Gameplay;
        public bool TryInteract(PlayerInventory inventory)
        {
            if(!CanInteract(inventory)||progression==null)return false;
            if(!progression.IsFlagSet(GameProgressionManager.KeypadSolved)){hud?.ShowNotification("Cần quyền truy cập phòng điều khiển 204.");return false;}
            if(!progression.SetFlag(GameProgressionManager.IsolationUnlocked)){hud?.ShowNotification("Khu cách ly đã được mở khóa.");return false;}
            hud?.ShowNotification("HỆ THỐNG ECHO: ĐÃ MỞ KHÓA KHU CÁCH LY.");return true;
        }
    }
}