using System;
using UnityEngine;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.UI;
namespace TheLastShift.Progression
{
    public sealed class KeypadController : MonoBehaviour,IInteractable
    {
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private UIStateManager uiState;
        public event Func<PlayerInventory,bool> OpenRequested;
        public string LastFeedback {get;private set;}="";
        public string InteractionPrompt => "Bảng mã ECHO";
        public bool CanInteract(PlayerInventory inventory)=>isActiveAndEnabled&&uiState!=null&&uiState.State==UIState.Gameplay;
        public bool TryInteract(PlayerInventory inventory)=>CanInteract(inventory)&&(OpenRequested?.Invoke(inventory)??false);
        internal void RecordDateRule(){if(progression.Missions.Has("patient_echo_017") && progression.Missions.Has("keypad_solved")) progression.Missions.Observe("date_rule_verified");}
        public bool TrySubmit(string code)
        {
            if(code==null||code.Length!=4){LastFeedback="Vui lòng nhập đủ 4 chữ số.";return false;}
            for(int i=0;i<code.Length;i++)if(code[i]<'0'||code[i]>'9'){LastFeedback="Chỉ chấp nhận chữ số.";return false;}
            if(code!="1408"){LastFeedback="Mã không chính xác.";return false;}
            if(progression==null){LastFeedback="Bảng mã chưa kết nối.";return false;}
            if (!progression.IsFlagSet(GameProgressionManager.KeypadSolved) &&
                !progression.SetFlag(GameProgressionManager.KeypadSolved))
            {
                var run = progression.Missions;
                LastFeedback = run == null ? "Bảng mã đang khởi tạo." : "Mã đúng. Bước còn thiếu: " + run.Objective;
                return false;
            }
            LastFeedback="MÃ ĐÚNG. Đã mở khóa phòng điều khiển 204.";return true;
        }
    }
}