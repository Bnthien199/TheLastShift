using System.Collections.Generic;
using TheLastShift.Interaction;
using TheLastShift.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    // Bản đồ mini 2D (phím M). Mặt bằng mỗi tầng được vẽ một lần lúc vào màn từ sàn và tường của
    // EnvironmentRoot/Hospital/Floor0N, nên không cần sửa scene hay thêm asset. Gắn vào lớp gameplay của HUD:
    // tự ẩn khi mở overlay, không tạo Canvas mới.
    [DisallowMultipleComponent]
    public sealed class MinimapView : MonoBehaviour
    {
        const float PixelsPerMeter = 5f;
        const float PanelWidth = 380f;
        static readonly Color32 Background = new Color32(8, 12, 14, 0);
        static readonly Color32 FloorColor = new Color32(58, 74, 78, 235);
        static readonly Color32 WallColor = new Color32(196, 214, 210, 255);
        static readonly Color32 DoorColor = new Color32(120, 170, 150, 255);
        static readonly Color LabelColor = new Color(.82f, .9f, .88f, .95f);
        static readonly Color ObjectiveColor = new Color(1f, .74f, .25f, 1f);
        static readonly Color PlayerColor = new Color(.35f, 1f, .62f, 1f);

        sealed class Floor
        {
            public int Index;
            public float BaseY;
            public Texture2D Texture;
            public readonly List<(string number, Vector3 position, Text label)> Rooms = new List<(string, Vector3, Text)>();
        }

        readonly List<Floor> floors = new List<Floor>();
        readonly List<float> bases = new List<float>();
        UIStateManager ui;
        MissionRun missions;
        Transform player;
        RectTransform panel, mapRect, dot, heading;
        RawImage map;
        Text title;
        Font font;
        float minX, minZ, width, height;
        int shownFloor = -1;
        string objectiveRoom;

        public bool IsOpen => panel != null && panel.gameObject.activeSelf;
        public int ShownFloor => shownFloor;
        public int FloorCount => floors.Count;

        public void Initialize(GameplayHUD hud, UIStateManager uiState, MissionRun run, Transform playerTransform)
        {
            ui = uiState;
            missions = run;
            player = playerTransform;
            if (hud == null || hud.GameplayLayer == null) { enabled = false; return; }
            font = hud.Font;
            if (!BuildFloors()) { enabled = false; return; }
            BuildPanel(hud.GameplayLayer);
            if (missions != null) missions.Changed += OnMissionChanged;
            OnMissionChanged();
            panel.gameObject.SetActive(false);
        }

        bool BuildFloors()
        {
            var roots = new List<(int index, Transform root)>();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                int index = MinimapMath.FloorIndex(t.name);
                if (index >= 0 && t.parent != null && t.parent.name == "Hospital") roots.Add((index, t));
            }
            if (roots.Count == 0) return false;
            roots.Sort((a, b) => a.index.CompareTo(b.index));

            // Khung chung cho mọi tầng để chấm người chơi không nhảy khi đổi tầng.
            var all = new Bounds();
            bool any = false;
            foreach (var (_, root) in roots)
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
                }
            if (!any) return false;
            minX = all.min.x - 1; minZ = all.min.z - 1;
            width = all.size.x + 2; height = all.size.z + 2;
            int w = Mathf.Clamp(Mathf.CeilToInt(width * PixelsPerMeter), 16, 1024);
            int h = Mathf.Clamp(Mathf.CeilToInt(height * PixelsPerMeter), 16, 1024);

            foreach (var (index, root) in roots)
            {
                var floor = new Floor { Index = index, BaseY = FloorBase(root) };
                floor.Texture = Rasterize(root, floor.BaseY, w, h);
                foreach (Transform child in root)
                {
                    string number = MinimapMath.RoomNumber(child.name);
                    if (number != null) floor.Rooms.Add((number, RoomCenter(child), null));
                }
                floors.Add(floor);
                bases.Add(floor.BaseY);
            }
            return true;
        }

        static float FloorBase(Transform root)
        {
            // Nhãn sàn của phòng nằm ngay trên mặt sàn; nếu không có thì lấy đáy các renderer.
            float best = float.MaxValue;
            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t.name == "RoomFloorLabel") best = Mathf.Min(best, t.position.y);
            if (best < float.MaxValue) return best - 0.02f;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) best = Mathf.Min(best, r.bounds.min.y);
            return best == float.MaxValue ? root.position.y : best;
        }

        static Vector3 RoomCenter(Transform room)
        {
            var label = room.Find("RoomFloorLabel");
            if (label != null) return label.position;
            var renderers = room.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return room.position;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b.center;
        }

        Texture2D Rasterize(Transform root, float baseY, int w, int h)
        {
            var pixels = new uint[w * h];
            uint Pack(Color32 c) => (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Pack(Background);
            var walls = new List<Bounds>();
            var doors = new List<Bounds>();
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is not MeshRenderer) continue;
                var b = r.bounds;
                bool door = r.GetComponentInParent<DoorController>() != null;
                if (b.size.y <= 0.4f && b.max.y >= baseY - 0.25f && b.max.y <= baseY + 0.35f && b.size.x * b.size.z >= 0.5f)
                    MinimapMath.FillRect(pixels, w, h, minX, minZ, PixelsPerMeter, b.min.x, b.min.z, b.max.x, b.max.z, Pack(FloorColor));
                else if (b.size.y >= 1.2f && b.min.y <= baseY + 1f && b.max.y >= baseY + 1f &&
                         Mathf.Min(b.size.x, b.size.z) <= 0.6f && Mathf.Max(b.size.x, b.size.z) >= 0.6f)
                    (door ? doors : walls).Add(b);
            }
            foreach (var b in walls)
                MinimapMath.FillRect(pixels, w, h, minX, minZ, PixelsPerMeter, b.min.x, b.min.z, b.max.x, b.max.z, Pack(WallColor));
            foreach (var b in doors)
                MinimapMath.FillRect(pixels, w, h, minX, minZ, PixelsPerMeter, b.min.x, b.min.z, b.max.x, b.max.z, Pack(DoorColor));
            var colors = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                uint p = pixels[i];
                colors[i] = new Color32((byte)p, (byte)(p >> 8), (byte)(p >> 16), (byte)(p >> 24));
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { name = "Minimap_Floor" + root.name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return texture;
        }

        void BuildPanel(Transform parent)
        {
            float mapHeight = PanelWidth * height / width;
            panel = NewRect("Minimap2D", parent, new Vector2(1, 1));
            panel.anchoredPosition = new Vector2(-24, -96);  // dưới hai nút Gợi ý [H] / Nhật ký [J]
            panel.sizeDelta = new Vector2(PanelWidth + 16, mapHeight + 48);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(.02f, .04f, .05f, .82f);
            bg.raycastTarget = false;

            title = NewText("Title", panel, 15, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0, 1); title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.pivot = new Vector2(.5f, 1);
            title.rectTransform.anchoredPosition = new Vector2(0, -6);
            title.rectTransform.sizeDelta = new Vector2(-16, 24);

            mapRect = NewRect("Map", panel, new Vector2(.5f, 0));
            mapRect.anchorMin = mapRect.anchorMax = new Vector2(.5f, 0);
            mapRect.anchoredPosition = new Vector2(0, 8);
            mapRect.sizeDelta = new Vector2(PanelWidth, mapHeight);
            map = mapRect.gameObject.AddComponent<RawImage>();
            map.raycastTarget = false;

            foreach (var floor in floors)
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var (number, position, _) = floor.Rooms[i];
                    var label = NewText("Room" + number, mapRect, 13, TextAnchor.MiddleCenter);
                    label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
                    label.rectTransform.sizeDelta = new Vector2(44, 18);
                    label.rectTransform.anchoredPosition = ToMap(position);
                    label.gameObject.SetActive(false);
                    floor.Rooms[i] = (number, position, label);
                }

            dot = NewRect("Player", mapRect, Vector2.one * .5f);
            dot.anchorMin = dot.anchorMax = Vector2.zero;
            dot.sizeDelta = new Vector2(9, 9);
            var dotImage = dot.gameObject.AddComponent<Image>();
            dotImage.color = PlayerColor; dotImage.raycastTarget = false;
            heading = NewRect("Heading", dot, new Vector2(.5f, 0));
            heading.anchorMin = heading.anchorMax = new Vector2(.5f, 1);
            heading.sizeDelta = new Vector2(3, 10);
            var headingImage = heading.gameObject.AddComponent<Image>();
            headingImage.color = PlayerColor; headingImage.raycastTarget = false;
        }

        RectTransform NewRect(string name, Transform parent, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = pivot;
            return rect;
        }

        Text NewText(string name, Transform parent, int size, TextAnchor anchor)
        {
            var rect = NewRect(name, parent, new Vector2(.5f, .5f));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size; text.alignment = anchor; text.color = LabelColor; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        Vector2 ToMap(Vector3 world)
        {
            float scale = PanelWidth / width;
            return new Vector2((world.x - minX) * scale, (world.z - minZ) * scale);
        }

        void OnMissionChanged()
        {
            objectiveRoom = missions != null ? MinimapMath.ObjectiveRoom(missions.Objective) : null;
            if (shownFloor >= 0) ShowFloor(shownFloor, true);
        }

        void ShowFloor(int index, bool force = false)
        {
            if (index < 0 || index >= floors.Count || index == shownFloor && !force) return;
            shownFloor = index;
            var floor = floors[index];
            map.texture = floor.Texture;
            foreach (var f in floors)
                foreach (var (number, _, label) in f.Rooms)
                {
                    if (label == null) continue;
                    label.gameObject.SetActive(f == floor);
                    bool target = number == objectiveRoom;
                    label.color = target ? ObjectiveColor : LabelColor;
                    label.text = target ? "[" + number + "]" : number;
                    label.fontStyle = target ? FontStyle.Bold : FontStyle.Normal;
                }
            title.text = $"TẦNG {floor.Index + 1} / {floors.Count}" +
                         (objectiveRoom != null ? $"   ·   MỤC TIÊU {objectiveRoom}" : "") + "      [M] đóng";
        }

        public void Toggle(bool open)
        {
            if (panel == null) return;
            panel.gameObject.SetActive(open);
            if (open) { panel.SetAsLastSibling(); LateUpdate(); }
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || panel == null) return;
            if (keyboard.mKey.wasPressedThisFrame && (ui == null || ui.State == UIState.Gameplay)) Toggle(!IsOpen);
        }

        void LateUpdate()
        {
            if (!IsOpen || player == null) return;
            ShowFloor(MinimapMath.FloorFor(player.position.y, bases));
            dot.anchoredPosition = ToMap(player.position);
            dot.localEulerAngles = new Vector3(0, 0, -player.eulerAngles.y);
        }

        void OnDestroy()
        {
            if (missions != null) missions.Changed -= OnMissionChanged;
            foreach (var floor in floors) if (floor.Texture != null) Destroy(floor.Texture);
        }
    }
}
