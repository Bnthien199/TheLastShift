using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
namespace TheLastShift.Progression
{
    [DisallowMultipleComponent]
    public sealed class GameProgressionManager : MonoBehaviour, IGameFlagProvider
    {
        public const string PowerRestored="POWER_RESTORED", KeypadSolved="KEYPAD_SOLVED", IsolationUnlocked="ISOLATION_UNLOCKED";
        [SerializeField] private DoorController[] flagDoors;
        [SerializeField] private DoorController exitDoor;
        [SerializeField] private PlayerInventory inventory;
        private readonly HashSet<string> flags=new HashSet<string>(StringComparer.Ordinal);
        public event Action<string> FlagChanged;
        public event Action ExitReadyChanged;
        public bool ExitReady { get; private set; }
        public bool IsFlagSet(string id) => id!=null && flags.Contains(id);
        public bool SetFlag(string id)
        {
            if (id!=PowerRestored && id!=KeypadSolved && id!=IsolationUnlocked) return false;
            if (!flags.Add(id)) return false;
            FlagChanged?.Invoke(id); return true;
        }
        private void Start()
        {
            // All DoorController.Awake calls have completed before dependency injection.
            if(flagDoors!=null) foreach(var door in flagDoors) if(door!=null) door.SetGameFlagProvider(this);
        }
        private void OnEnable(){ if(exitDoor!=null) exitDoor.StateChanged+=OnExitState; }
        private void OnDisable(){ if(exitDoor!=null) exitDoor.StateChanged-=OnExitState; }
        private void OnExitState(DoorState state)
        {
            if(state!=DoorState.Open || ExitReady || inventory==null || !inventory.HasItem("escape_key")) return;
            ExitReady=true; ExitReadyChanged?.Invoke();
        }
    }
}