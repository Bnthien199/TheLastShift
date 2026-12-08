using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.UI;
namespace TheLastShift.Progression
{
    public sealed class FuseBoxController : MonoBehaviour,IInteractable
    {
        [SerializeField] private UIStateManager uiState;
        private readonly HashSet<string> installed=new HashSet<string>(StringComparer.Ordinal);
        public event Func<PlayerInventory,bool> OpenRequested;
        public event Action Changed;
        public string LastFeedback {get;private set;}="";
        public string InteractionPrompt => "Lắp cầu chì";
        public bool MaintenanceRead {get;private set;}
        public bool Isolated {get;private set;}
        public bool Sealed {get;private set;}
        internal void ReadMaintenance()=>MaintenanceRead=true;
        internal void Isolate(){if(MaintenanceRead && !Sealed) Isolated=true;}
        internal bool Seal(){if(!BothInstalled || !Isolated) return false; Sealed=true;return true;}
        public bool BothInstalled => IsInstalled("fuse_01") && IsInstalled("fuse_02");
        public bool IsInstalled(string id) => id!=null && installed.Contains(id);
        public bool CanInteract(PlayerInventory inventory) => isActiveAndEnabled && uiState!=null && uiState.State==UIState.Gameplay;
        public bool TryInteract(PlayerInventory inventory) => CanInteract(inventory) && (OpenRequested?.Invoke(inventory) ?? false);
        public bool TryInstall(string id,PlayerInventory inventory)
        {
            if(!Isolated || Sealed){LastFeedback="Kiểm tra phiếu bảo trì và ngắt tủ trước khi lắp.";return false;}
            if(id!="fuse_01" && id!="fuse_02") return false;
            if(IsInstalled(id)){LastFeedback="Cầu chì đã được lắp.";return false;}
            if(inventory==null || !inventory.HasItem(id)){LastFeedback="Chưa tìm thấy cầu chì cần thiết.";return false;}
            installed.Add(id);LastFeedback=BothInstalled?"Đã lắp đủ hai cầu chì. Hãy khởi động máy phát.":"Đã lắp cầu chì.";
            Changed?.Invoke();return true;
        }
    }
}