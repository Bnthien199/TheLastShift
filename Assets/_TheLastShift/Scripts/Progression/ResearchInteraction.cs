using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.UI;
using UnityEngine;

namespace TheLastShift.Progression
{
    public sealed class ResearchInteraction : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private bool station;
        [SerializeField] private bool observation;
        public string InteractionPrompt => observation ? "Đọc sổ quan sát 302" : station ? "Tra cứu tại trạm 301" : "303 · Kiểm tra nhãn trên đai giường";
        public bool CanInteract(PlayerInventory inventory) => isActiveAndEnabled && inventory != null && progression != null &&
            progression.IsFlagSet(GameProgressionManager.PowerRestored) &&
            (observation || (station ? progression.Missions.Authorized301 && !progression.Missions.Has("analysis_verified") : !progression.Missions.Has("evidence_303")));
        public bool TryInteract(PlayerInventory inventory)
        {
            if (!CanInteract(inventory)) return false;
            if (observation)
            {
                progression.Notify("302 · Ghi chép quan sát phân biệt ký ức được kể lại với dấu vết trên thiết bị.");
                progression.Missions.Observe("observation_302");return true;
            }
            if (station) return progression.Workstation && progression.Workstation.OpenResearch();
            progression.Missions.Observe("evidence_303");
            progression.Notify("Đã lưu nhãn trên đai giường. " + progression.Missions.Objective);
            return true;
        }
    }
}
