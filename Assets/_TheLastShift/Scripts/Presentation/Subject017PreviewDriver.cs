using UnityEngine;

namespace TheLastShift.Presentation
{
    // Isolated presentation controls only. This component is not on the creature prefab.
    public sealed class Subject017PreviewDriver : MonoBehaviour
    {
        public Animator actor;
        public Camera previewCamera;
        public bool autoCycle = true;
        public bool showControls = true;
        public string CurrentState { get; private set; } = "Idle";
        public float StateTime { get; private set; }
        public int StateChanges { get; private set; }
        public static readonly string[] States = { "Idle", "Crawl", "FastCrawl", "Investigate", "Reveal", "Attack" };
        Vector3 cameraOffset;
        float cycleTime, currentSpeed;
        int index;
        void Start()
        {
            if (actor == null) { enabled = false; return; }
            if (previewCamera != null) cameraOffset = previewCamera.transform.position - actor.transform.position;
            SetState("Idle", true);
        }
        public void SetState(string state, bool immediate = false)
        {
            if (actor == null || System.Array.IndexOf(States, state) < 0) return;
            CurrentState = state; StateTime = 0; cycleTime = 0; StateChanges++;
            index = System.Array.IndexOf(States, state);
            if (immediate) actor.Play(state, 0, 0);
            else actor.CrossFadeInFixedTime(state, .32f, 0, 0);
        }
        void Update()
        {
            if (actor == null) return;
            StateTime += Time.deltaTime; cycleTime += Time.deltaTime;
            // Matches the baked stance trajectories, for demonstration only; no gameplay speed authority.
            float target = CurrentState == "Crawl" ? .48f / 2.6f : CurrentState == "FastCrawl" ? .72f / 1.35f : 0;
            currentSpeed = Mathf.MoveTowards(currentSpeed, target, Time.deltaTime * 1.8f);
            actor.transform.position += actor.transform.forward * (currentSpeed * Time.deltaTime);
            if (autoCycle && cycleTime >= 4.5f) SetState(States[(index + 1) % States.Length]);
        }
        void LateUpdate()
        {
            if (previewCamera != null && actor != null)
                previewCamera.transform.position = actor.transform.position + cameraOffset;
        }
        void OnGUI()
        {
            if (!showControls) return;
            GUILayout.BeginArea(new Rect(20, 20, 720, 112), GUI.skin.box);
            GUILayout.Label("SUBJECT 017 / ISOLATED CHARACTER PREVIEW / " + CurrentState);
            GUILayout.BeginHorizontal();
            foreach (var state in States) if (GUILayout.Button(state, GUILayout.Height(30))) { autoCycle = false; SetState(state); }
            GUILayout.EndHorizontal();
            autoCycle = GUILayout.Toggle(autoCycle, "Cycle states (4.5 seconds each)");
            GUILayout.Label("Model: Lesser Cyclops Variant Rig / DM-913 / CC BY 4.0 — adapted skeletal motion and material");
            GUILayout.EndArea();
        }
    }
}
