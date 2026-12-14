using UnityEngine;
namespace TheLastShift.AI
{
    [DisallowMultipleComponent]
    public sealed class WatcherPerception : MonoBehaviour
    {
        [SerializeField] private Transform detectionOrigin;
        [SerializeField] private CharacterController player;
        [SerializeField,Min(.1f)] private float range=11f;
        [SerializeField,Range(1,179)] private float horizontalFov=95f;
        [SerializeField,Min(.01f)] private float confirmationSeconds=.7f;
        [SerializeField] private LayerMask sightMask=~0;
        private readonly RaycastHit[] hits=new RaycastHit[16];
        private float visibleSeconds;
        // Người chơi đang ngồi: tầm nhìn còn 55% và cần nhìn lâu gấp đôi mới chắc chắn.
        [SerializeField,Range(.1f,1f)] private float crouchRangeScale=.55f;
        [SerializeField,Min(1f)] private float crouchConfirmationScale=2f;
        private TheLastShift.Player.FirstPersonController stance;
        private bool PlayerCrouching
        {
            get
            {
                if(player==null)return false;
                if(stance==null||stance.gameObject!=player.gameObject)stance=player.GetComponent<TheLastShift.Player.FirstPersonController>();
                return stance!=null&&stance.IsCrouching;
            }
        }
        public bool HasLineOfSight {get;private set;}
        public Vector3 LastSeenPoint {get;private set;}
        public Vector3 LastSeenGroundPosition {get;private set;}
        public float Range=>range;
        public float HorizontalFov=>horizontalFov;
        public bool CanSeePlayer(out Vector3 point)=>TracePlayer(true,out point);
        private bool TracePlayer(bool requireFov,out Vector3 point)
        {
            point=Vector3.zero;
            if(detectionOrigin==null||player==null||!player.enabled||!player.gameObject.activeInHierarchy)return false;
            point=player.bounds.center+Vector3.up*player.bounds.extents.y*.35f;
            var delta=point-detectionOrigin.position;
            float reach=range*(PlayerCrouching?crouchRangeScale:1f);
            if(delta.sqrMagnitude>reach*reach||delta.sqrMagnitude<.0001f)return false;
            var flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            var forward=Vector3.ProjectOnPlane(detectionOrigin.forward,Vector3.up);
            if(requireFov&&flat.sqrMagnitude>.0001f&&Vector3.Angle(forward,flat)>horizontalFov*.5f)return false;
            int count=Physics.RaycastNonAlloc(detectionOrigin.position,delta.normalized,hits,delta.magnitude+.05f,sightMask,QueryTriggerInteraction.Ignore);
            if(count==hits.Length)return false;
            float nearest=float.PositiveInfinity;Collider closest=null;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];if(hit.collider==null||hit.collider.transform.IsChildOf(transform))continue;
                if(hit.distance<nearest){nearest=hit.distance;closest=hit.collider;}
            }
            // An unobstructed segment to the known active target is visible even when its controller is not raycast-registered (Edit Mode).
            return closest==null||closest.transform.IsChildOf(player.transform);
        }
        public bool Observe(float deltaTime)
        {
            if(deltaTime<=0||float.IsNaN(deltaTime)||float.IsInfinity(deltaTime))return false;
            Vector3 point;HasLineOfSight=CanSeePlayer(out point);
            if(!HasLineOfSight){visibleSeconds=0;return false;}
            LastSeenPoint=point;LastSeenGroundPosition=player.transform.position;visibleSeconds+=Mathf.Min(deltaTime,1f);
            return visibleSeconds>=confirmationSeconds*(PlayerCrouching?crouchConfirmationScale:1f);
        }
        public bool CanCatch(float radius)
        {
            if(player==null||radius<=0||Vector3.Distance(transform.position,player.transform.position)>radius)return false;
            Vector3 point;return TracePlayer(false,out point);
        }
        public void ResetConfirmation(){visibleSeconds=0;HasLineOfSight=false;}
        private void OnDrawGizmosSelected()
        {
            if(detectionOrigin==null)return;
            Gizmos.color=new Color(.7f,.3f,.2f,.6f);Gizmos.DrawWireSphere(detectionOrigin.position,range);
            foreach(float sign in new[]{-1f,1f})Gizmos.DrawRay(detectionOrigin.position,Quaternion.AngleAxis(sign*horizontalFov*.5f,Vector3.up)*detectionOrigin.forward*range);
            if(Application.isPlaying&&HasLineOfSight){Gizmos.color=Color.yellow;Gizmos.DrawLine(detectionOrigin.position,LastSeenPoint);}
        }
    }
}
