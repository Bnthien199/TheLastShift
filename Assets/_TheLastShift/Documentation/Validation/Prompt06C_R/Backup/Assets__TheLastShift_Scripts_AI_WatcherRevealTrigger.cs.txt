using System.Collections.Generic;
using UnityEngine;
using TheLastShift.Progression;
namespace TheLastShift.AI
{
    [DisallowMultipleComponent,RequireComponent(typeof(BoxCollider))]
    public sealed class WatcherRevealTrigger : MonoBehaviour
    {
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private CharacterController player;
        [SerializeField] private WatcherAI watcher;
        private readonly HashSet<Collider> occupants=new HashSet<Collider>();
        public bool HasActivated=>watcher!=null&&watcher.State!=WatcherState.Dormant;
        private void OnEnable(){if(progression!=null)progression.FlagChanged+=OnFlag;}
        private void OnDisable(){if(progression!=null)progression.FlagChanged-=OnFlag;occupants.Clear();}
        private void OnFlag(string id){if(id==GameProgressionManager.PowerRestored)TryActivateInside();}
        private void OnTriggerEnter(Collider other)=>ObserveEntry(other);
        private void OnTriggerStay(Collider other)=>ObserveEntry(other);
        private void OnTriggerExit(Collider other)=>ObserveExit(other);
        public bool ObserveEntry(Collider other)
        {
            if(!isActiveAndEnabled||player==null||other!=player)return false;
            occupants.Add(other);return TryActivateInside();
        }
        public void ObserveExit(Collider other){if(other!=null)occupants.Remove(other);}
        private bool TryActivateInside()=>occupants.Count>0&&progression!=null&&progression.IsFlagSet(GameProgressionManager.PowerRestored)&&watcher!=null&&watcher.TryActivate();
        private void OnDrawGizmosSelected(){var box=GetComponent<BoxCollider>();if(box==null)return;Gizmos.color=new Color(.6f,.2f,.2f,.5f);Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawWireCube(box.center,box.size);}
    }
}