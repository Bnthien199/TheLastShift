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
        public event System.Action<RecoveryRequest> RecoveryRequested;
        public string InteractionPrompt => progression != null && progression.Missions != null &&
            progression.Missions.State(MissionStage.Recovery) != MissionState.Locked &&
            !progression.Missions.Authorized301 ? "Khôi phục thiết bị ECHO" : "Mở khóa khu cách ly";
        public bool CanInteract(PlayerInventory inventory)=>isActiveAndEnabled&&uiState!=null&&uiState.State==UIState.Gameplay;
        public bool TryInteract(PlayerInventory inventory)
        {
            if(!CanInteract(inventory)||progression==null)return false;
            if(!progression.IsFlagSet(GameProgressionManager.KeypadSolved)){hud?.ShowNotification("Cần quyền truy cập phòng điều khiển 204.");return false;}
            if (!progression.Missions.Authorized301 && RecoveryRequested != null)
            {
                var request = progression.Missions.BeginRecovery();
                if (request == null) return false;
                RecoveryRequested(request);
                return true;
            }
            if (!progression.Missions.CanOpen205)
            {
                hud?.ShowNotification(progression.Missions.Authorized301 ? "Cần hoàn tất điều tra Subject 017." :
                    "Trạm ECHO đang chờ phục hồi thiết bị.");
                return false;
            }
            if(!progression.SetFlag(GameProgressionManager.IsolationUnlocked)){hud?.ShowNotification("Khu cách ly đã được mở khóa.");return false;}
            hud?.ShowNotification("HỆ THỐNG ECHO: ĐÃ MỞ KHÓA KHU CÁCH LY.");return true;
        }
    }
}