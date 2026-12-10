using UnityEngine;
using TheLastShift.Interaction;
using TheLastShift.Inspect;
using TheLastShift.Inventory;
using TheLastShift.Player;
using TheLastShift.Progression;
using TheLastShift.UI;

namespace TheLastShift.AI
{
    // Biến thao tác của người chơi thành tiếng động và báo cho quái vật cùng tầng.
    // Watcher (tầng 2) nghe được thì đi tới nguồn tiếng để lùng sục; Subject 017 (tầng 3) nghe thêm tiếng thao tác,
    // còn tiếng bước chân tầng 3 vẫn do Subject017PlayerNoise xử lý.
    [DisallowMultipleComponent]
    public sealed class HospitalNoiseDirector : MonoBehaviour
    {
        // Test tự động cũ tắt kênh này để kịch bản chơi nhanh không đánh thức quái vật sớm.
        public static bool Enabled { get; set; } = true;
        public const float WalkStepInterval = .5f, SprintStepInterval = .32f, NoticeCooldown = 10f;

        GameProgressionManager core;
        UIStateManager ui;
        GameplayHUD hud;
        PlayerInventory inventory;
        FirstPersonController player;
        DocumentInteractable[] documents;
        DoorController[] doors;
        WatcherAI[] watchers;
        Subject017Encounter[] subjects;
        float stepTimer, lastNotice = -999;
        readonly RaycastHit[] hits = new RaycastHit[16];
        public int WatcherResponses { get; private set; }
        public int SubjectResponses { get; private set; }

        internal void Initialize(GameProgressionManager owner, UIStateManager state, GameplayHUD view, PlayerInventory items)
        {
            core = owner; ui = state; hud = view; inventory = items;
            player = FindFirstObjectByType<FirstPersonController>();
            watchers = FindObjectsByType<WatcherAI>(FindObjectsInactive.Include);
            subjects = FindObjectsByType<Subject017Encounter>(FindObjectsInactive.Include);
            documents = FindObjectsByType<DocumentInteractable>(FindObjectsInactive.Include);
            doors = FindObjectsByType<DoorController>(FindObjectsInactive.Include);
            if (inventory != null) inventory.ItemAdded += OnItem;
            foreach (var doc in documents) if (doc != null) doc.FirstRead += OnDocument;
            foreach (var door in doors) if (door != null) door.StateChanged += OnDoor;
            if (core != null && core.Missions != null) core.Missions.Evidence += OnEvidence;
            if (player != null) player.CrouchChanged += OnCrouch;
            HospitalNoise.Emitted += OnNoise;
            hud?.ShowStance(player != null && player.IsCrouching);
        }

        Vector3 PlayerFeet => player != null ? player.transform.position : transform.position;
        bool Playing => Enabled && ui != null && ui.State == UIState.Gameplay && Time.timeScale > 0;

        void Update()
        {
            if (!Playing || player == null) { stepTimer = 0; return; }
            var kind = HospitalNoise.FootstepFor(player.CurrentSpeed, player.IsCrouching);
            if (kind == null) { stepTimer = 0; return; }
            stepTimer += Time.deltaTime;
            if (stepTimer < (kind == NoiseKind.Sprint ? SprintStepInterval : WalkStepInterval)) return;
            stepTimer = 0;
            HospitalNoise.Emit(PlayerFeet, kind.Value);
        }

        void OnItem(ItemDefinition item) { if (Enabled && item != null) HospitalNoise.Emit(PlayerFeet, NoiseKind.Pickup); }
        void OnDocument(DocumentDefinition document) { if (Enabled) HospitalNoise.Emit(PlayerFeet, NoiseKind.Document); }
        void OnDoor(DoorState state)
        {
            if (!Enabled || state != DoorState.Opening) return;
            // Cửa nào vừa mở: chọn cửa gần người chơi nhất đang ở trạng thái mở.
            DoorController nearest = null; float best = float.MaxValue;
            foreach (var door in doors)
            {
                if (door == null || door.State != DoorState.Opening) continue;
                float d = (door.transform.position - PlayerFeet).sqrMagnitude;
                if (d < best) { best = d; nearest = door; }
            }
            HospitalNoise.Emit(nearest != null ? nearest.transform.position : PlayerFeet, NoiseKind.Door);
        }
        void OnEvidence(string fact)
        {
            if (!Enabled) return;
            if (fact == "keypad_solved") HospitalNoise.Emit(PlayerFeet, NoiseKind.Keypad);
            else if (fact == "power_restored") HospitalNoise.Emit(PlayerFeet, NoiseKind.Machine);
        }
        void OnCrouch(bool crouching) => hud?.ShowStance(crouching);

        void OnNoise(NoiseEvent noise)
        {
            if (!Enabled) return;
            bool heard = false;
            foreach (var watcher in watchers)
            {
                if (watcher == null || !watcher.isActiveAndEnabled) continue;
                var ear = watcher.transform.position + Vector3.up * 1.5f;
                if (!HospitalNoise.Audible(ear, noise, Occluded(ear, noise.Position + Vector3.up * .8f, watcher.transform))) continue;
                var before = watcher.State;
                if (before == WatcherState.Dormant)
                {
                    // Chỉ thức dậy khi điện đã có lại, đúng mạch truyện.
                    if (core == null || !core.IsFlagSet(GameProgressionManager.PowerRestored) || !watcher.TryActivate()) continue;
                }
                if (!watcher.HearNoise(noise.Position)) continue;
                WatcherResponses++;
                if (before == WatcherState.Dormant || before == WatcherState.Patrol) heard = true;
            }
            if (noise.Kind != NoiseKind.Footstep && noise.Kind != NoiseKind.Sprint)
                foreach (var subject in subjects)
                {
                    if (subject == null || !subject.isActiveAndEnabled) continue;
                    var before = subject.State;
                    if (!subject.HearNoise(noise.Position, noise.Radius)) continue;
                    SubjectResponses++;
                    if (before == Subject017State.Patrol || before == Subject017State.Return) heard = true;
                }
            if (heard && Time.unscaledTime - lastNotice >= NoticeCooldown)
            {
                lastNotice = Time.unscaledTime;
                hud?.ShowNotification("Có thứ gì đó đã nghe thấy bạn…  [C] ngồi trốn", 3.5f);
            }
        }

        bool Occluded(Vector3 ear, Vector3 source, Transform listener)
        {
            var delta = source - ear;
            int count = Physics.RaycastNonAlloc(ear, delta.normalized, hits, delta.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var t = hits[i].transform;
                if (t == null || t.IsChildOf(listener) || (player != null && t.IsChildOf(player.transform))) continue;
                return true;
            }
            return false;
        }

        void OnDestroy()
        {
            HospitalNoise.Emitted -= OnNoise;
            if (inventory != null) inventory.ItemAdded -= OnItem;
            if (documents != null) foreach (var doc in documents) if (doc != null) doc.FirstRead -= OnDocument;
            if (doors != null) foreach (var door in doors) if (door != null) door.StateChanged -= OnDoor;
            if (core != null && core.Missions != null) core.Missions.Evidence -= OnEvidence;
            if (player != null) player.CrouchChanged -= OnCrouch;
        }
    }
}
