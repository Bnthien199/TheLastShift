using UnityEngine;
using TheLastShift.UI;

namespace TheLastShift.AI
{
    public enum Subject017NoiseLevel { Stationary, Walking, Sprinting }
    /// <summary>Observes actual player displacement, never microphone or invented movement inputs.</summary>
    [DefaultExecutionOrder(100),DisallowMultipleComponent]
    public sealed class Subject017PlayerNoise:MonoBehaviour
    {
        [SerializeField] CharacterController player;
        [SerializeField] UIStateManager ui;
        Vector3 previous;bool initialized;
        public float Speed{get;private set;}
        public Vector3 Position{get;private set;}
        public bool ValidPhysicalSample{get;private set;}
        // Ngồi trốn di chuyển gần như không có tiếng bước chân.
        public Subject017NoiseLevel Level=>Speed<.08f||Crouching?Subject017NoiseLevel.Stationary:Speed>=3.4f?Subject017NoiseLevel.Sprinting:Subject017NoiseLevel.Walking;
        TheLastShift.Player.FirstPersonController stance;
        bool Crouching{get{if(player==null)return false;if(stance==null||stance.gameObject!=player.gameObject)stance=player.GetComponent<TheLastShift.Player.FirstPersonController>();return stance!=null&&stance.IsCrouching;}}
        public CharacterController Player=>player;
        public void Configure(CharacterController value,UIStateManager manager){player=value;ui=manager;initialized=false;}
        void LateUpdate()
        {
            if(player==null)return;Position=player.transform.position;var delta=Position-previous;previous=Position;
            if(!initialized){initialized=true;return;}
            ValidPhysicalSample=false;Speed=0;
            if(Time.deltaTime<=0||!player.enabled||ui==null||ui.State!=UIState.Gameplay)return;
            // Reject scene relocation/teleport as evidence. Horizontal movement must be physically plausible.
            if(Mathf.Abs(delta.y)>.45f)return;
            delta.y=0;if(delta.magnitude>6*Time.deltaTime+.035f)return;
            Speed=delta.magnitude/Time.deltaTime;ValidPhysicalSample=delta.sqrMagnitude>.00000001f;
        }
    }
}
