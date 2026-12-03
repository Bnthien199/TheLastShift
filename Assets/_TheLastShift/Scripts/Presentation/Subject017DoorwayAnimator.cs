using UnityEngine;

namespace TheLastShift.Presentation
{
    /// <summary>Animation selection only. The caller retains all movement/turning authority.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class Subject017DoorwayAnimator : MonoBehaviour
    {
        public const float BlendSeconds = .32f;
        public const float PrepareDistance = 3.0f;
        public const float LastSafeRegistrationDistance = 2.7f;
        public const float NearPlaneHeadingLimit = 5f;
        public const float ReleaseDistance = 1.25f;
        Animator animator;
        Vector3 plane, direction;
        bool registered, fast, selectedDoorway, locomotionEnabled, narrowApproach;
        string selected;
        float blendAge;
        public string SelectedState => selected;
        public bool DoorwayActive => selectedDoorway;
        public bool HasDoorwayContext => registered;
        public float SignedProgress => registered ? Vector3.Dot(transform.position - plane, direction) : float.NegativeInfinity;
        public bool PoseReady => !selectedDoorway || blendAge >= BlendSeconds;
        public bool RequiresMovementHold => registered && SignedProgress > -2.25f && SignedProgress < .95f &&
            (!PoseReady || Vector3.Angle(Vector3.ProjectOnPlane(transform.forward, Vector3.up), direction) > NearPlaneHeadingLimit + .05f);
        void Awake() { animator = GetComponent<Animator>(); animator.applyRootMotion = false; }
        // Navigation callers can prepare the narrow pose before reaching the real registration waypoint.
        public void PrepareNarrowApproach(bool value) { narrowApproach=value; Select(); }
        public void SetLocomotion(bool fastCrawl, float playbackRate = 1)
        {
            if (animator == null) animator = GetComponent<Animator>();
            fast = fastCrawl; locomotionEnabled = true;
            animator.speed = float.IsNaN(playbackRate) || float.IsInfinity(playbackRate) ? 1 : Mathf.Clamp(playbackRate, 0, 3);
            Select();
        }
        public bool TryPrepareDoorway(Vector3 pointOnPlane, Vector3 travelDirection)
        {
            travelDirection = Vector3.ProjectOnPlane(travelDirection, Vector3.up);
            if (travelDirection.sqrMagnitude < .5f || Vector3.Dot(transform.position - pointOnPlane, travelDirection.normalized) > -LastSafeRegistrationDistance) return false;
            plane = pointOnPlane; direction = travelDirection.normalized; registered = true; Select(); return true;
        }
        public void ResetPresentation()
        {
            registered = false; selectedDoorway = false; selected = null; blendAge = 0; locomotionEnabled = false; narrowApproach=false;
        }
        void Update() { blendAge += Time.deltaTime; Select(); }
        void Select()
        {
            if (!locomotionEnabled || animator == null || animator.runtimeAnimatorController == null) return;
            float progress = SignedProgress;
            bool doorway = narrowApproach || (registered && progress >= -PrepareDistance && progress <= ReleaseDistance);
            if (registered && progress > ReleaseDistance) registered = false;
            string next = fast ? (doorway ? "FastCrawl_Doorway" : "FastCrawl") : (doorway ? "Crawl_Doorway" : "Crawl");
            if (next == selected) return;
            float phase = 0;
            if (animator.isInitialized)
            {
                var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                phase = Mathf.Repeat(state.normalizedTime, 1);
                foreach(var parameter in animator.parameters)if(parameter.name=="SubjectGaitPhase"){phase=animator.GetFloat("SubjectGaitPhase");break;}
            }
            selected = next; selectedDoorway = doorway; blendAge = 0;
            // Duration is fixed, but destination phase follows the moving gait. No root displacement.
            animator.CrossFadeInFixedTime(next, BlendSeconds, 0, phase * (fast ? 1.35f : 2.6f));
        }
    }
}
