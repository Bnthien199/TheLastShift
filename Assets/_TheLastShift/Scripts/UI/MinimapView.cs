using System.Collections.Generic;
using TheLastShift.Interaction;
using TheLastShift.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    // Bản đồ mini 2D (phím M). Lúc vào màn, mỗi tầng được vẽ một lần thành ảnh mặt bằng từ hình học thật của scene:
    // sàn hành lang, sàn phòng, cầu thang, đồ đạc, tường và cửa. Không sửa scene, không thêm asset, không tạo Canvas:
    // gắn vào lớp gameplay của HUD nên tự ẩn khi mở overlay.
    [DisallowMultipleComponent]
    public sealed class MinimapView : MonoBehaviour
    {
        const float PixelsPerMeter = 10f;
        const float MapWidth = 520f;
        const float HeaderHeight = 60f, FooterHeight = 26f, Pad = 12f;

        static readonly Color32 Background = new Color32(6, 10, 12, 0);
        static readonly Color32 CorridorColor = new Color32(38, 52, 56, 255);
        static readonly Color32 RoomColor = new Color32(52, 72, 76, 255);
        static readonly Color32 StairColor = new Color32(70, 92, 104, 255);
        static readonly Color32 StairLine = new Color32(110, 136, 148, 255);
        static readonly Color32 PropColor = new Color32(84, 104, 106, 255);
        static readonly Color32 WallColor = new Color32(206, 222, 216, 255);
        static readonly Color32 DoorColor = new Color32(120, 200, 170, 255);
        static readonly Color PanelColor = new Color(.02f, .045f, .05f, .9f);
        static readonly Color FrameColor = new Color(.35f, .8f, .7f, .55f);
        static readonly Color TextColor = new Color(.84f, .92f, .9f, 1f);
        static readonly Color DimText = new Color(.6f, .7f, .7f, 1f);
        static readonly Color ObjectiveColor = new Color(1f, .74f, .25f, 1f);
        static readonly Color PlayerColor = new Color(.35f, 1f, .62f, 1f);

        // Không vẽ trần, mái, mặt ngoài, đèn, biển chữ, marker và nhân vật.
        static readonly string[] Excluded =
        {
            "ceiling", "roof", "facade", "exterior", "marker", "prompt02generated", "lighting", "lamp", "sign",
            "plate", "label", "text", "enemies", "player", "document", "incident", "graphics", "decal", "sky"
        };

        sealed class Room
        {
            public string Number, Title;
            public Rect Area;            // mặt bằng thế giới (x, z)
            public Text Label;
            public Image Highlight;
        }

        sealed class Floor
        {
            public int Index;
            public float BaseY;
            public Texture2D Texture;
            public readonly List<Room> Rooms = new List<Room>();
        }

        sealed class Layers
        {
            public readonly List<Bounds> Floors = new List<Bounds>(), Stairs = new List<Bounds>(), Props = new List<Bounds>(),
                Walls = new List<Bounds>(), Doors = new List<Bounds>();
        }

        readonly List<Floor> floors = new List<Floor>();
        readonly List<float> bases = new List<float>();
        readonly List<Image> floorPips = new List<Image>();
        readonly List<Text> floorPipLabels = new List<Text>();
        UIStateManager ui;
        MissionRun missions;
        Transform player;
        RectTransform panel, mapRect, arrow, halo;
        RawImage map;
        Text title, objectiveText;
        Font font;
        float minX, minZ, width, height;
        int shownFloor = -1;
        string objectiveRoom;
        Sprite arrowSprite, circleSprite;

        public bool IsOpen => panel != null && panel.gameObject.activeSelf;
        public int ShownFloor => shownFloor;
        public int FloorCount => floors.Count;

        public void Initialize(GameplayHUD hud, UIStateManager uiState, MissionRun run, Transform playerTransform)
        {
            ui = uiState;
            missions = run;
            player = playerTransform;
            if (hud == null || hud.GameplayLayer == null) { enabled = false; return; }
            font = hud.Font != null ? hud.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!BuildFloors()) { enabled = false; return; }
            arrowSprite = MakeSprite(32, (x, y) => y >= 4 && Mathf.Abs(x - 15.5f) <= (28 - y) * 0.42f);
            circleSprite = MakeSprite(32, (x, y) => (x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f) <= 15f * 15f);
            BuildPanel(hud.GameplayLayer);
            if (missions != null) missions.Changed += OnMissionChanged;
            panel.gameObject.SetActive(false);
            ShowFloor(0, true);
            OnMissionChanged();
        }

        // ---------- Dựng mặt bằng ----------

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

            // Cao độ sàn mỗi tầng = mặt phẳng mỏng có tổng diện tích lớn nhất. Khung chung cho mọi tầng
            // để mũi tên người chơi không nhảy khi đổi tầng.
            var all = new Bounds();
            bool any = false;
            foreach (var (index, root) in roots)
            {
                var flats = new List<(float, float)>();
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var b = r.bounds;
                    if (!any) { all = b; any = true; } else all.Encapsulate(b);
                    if (b.size.y <= 0.4f && b.size.x * b.size.z >= 2f) flats.Add((b.max.y, b.size.x * b.size.z));
                }
                var floor = new Floor { Index = index, BaseY = MinimapMath.DominantHeight(flats, root.position.y) };
                floors.Add(floor);
                bases.Add(floor.BaseY);
            }
            if (!any) return false;
            minX = all.min.x - 1.5f; minZ = all.min.z - 1.5f;
            width = all.size.x + 3f; height = all.size.z + 3f;
            int w = Mathf.Clamp(Mathf.CeilToInt(width * PixelsPerMeter), 16, 2048);
            int h = Mathf.Clamp(Mathf.CeilToInt(height * PixelsPerMeter), 16, 2048);

            // Phòng: mặt bằng lấy từ sàn của chính phòng đó.
            for (int i = 0; i < roots.Count; i++)
                foreach (Transform child in roots[i].root)
                {
                    string number = MinimapMath.RoomNumber(child.name);
                    if (number == null) continue;
                    var area = RoomArea(child, floors[i].BaseY);
                    if (area.width > 0.5f)
                        floors[i].Rooms.Add(new Room { Number = number, Title = MinimapMath.RoomTitle(child.name), Area = area });
                }

            // Phân loại mọi MeshRenderer của scene theo tầng, kể cả hình học nằm ngoài Floor0N
            // (ArchitectureRefinement, CentralStaircase, các nhóm trang trí phòng).
            var layers = new List<Layers>();
            for (int i = 0; i < floors.Count; i++) layers.Add(new Layers());
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || IsExcluded(r.transform)) continue;
                var b = r.bounds;
                int f = MinimapMath.FloorForObject(b.min.y, bases);
                if (f < 0) continue;
                float baseY = bases[f];
                float area = b.size.x * b.size.z;
                bool door = r.GetComponentInParent<DoorController>() != null;
                bool stair = PathContains(r.transform, "stair");
                var layer = layers[f];
                if (door && b.size.y >= 1f) layer.Doors.Add(b);
                else if (b.size.y <= 0.4f && Mathf.Abs(b.max.y - baseY) <= 0.4f && area >= 0.5f) layer.Floors.Add(b);
                else if (stair && b.max.y <= baseY + 4.2f && area >= 0.3f) layer.Stairs.Add(b);
                else if (b.size.y >= 1.2f && b.min.y <= baseY + 1f && b.max.y >= baseY + 1.5f &&
                         Mathf.Min(b.size.x, b.size.z) <= 0.8f && Mathf.Max(b.size.x, b.size.z) >= 0.5f) layer.Walls.Add(b);
                else if (b.min.y >= baseY - 0.1f && b.max.y <= baseY + 2.4f && b.size.y >= 0.15f && area >= 0.08f && area <= 8f)
                    layer.Props.Add(b);
            }

            for (int i = 0; i < floors.Count; i++)
                floors[i].Texture = Rasterize(floors[i], layers[i], w, h);
            return true;
        }

        static bool IsExcluded(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                string n = p.name.ToLowerInvariant();
                foreach (var token in Excluded) if (n.Contains(token)) return true;
            }
            return false;
        }

        static bool PathContains(Transform t, string token)
        {
            for (var p = t; p != null; p = p.parent) if (p.name.ToLowerInvariant().Contains(token)) return true;
            return false;
        }

        static Rect RoomArea(Transform room, float baseY)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>())
            {
                var rb = r.bounds;
                if (rb.size.y > 0.4f || Mathf.Abs(rb.max.y - baseY) > 0.4f || rb.size.x * rb.size.z < 1f) continue;
                if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
            }
            if (!any)
                foreach (var r in room.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
            return any ? Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z) : Rect.zero;
        }

        Texture2D Rasterize(Floor floor, Layers layer, int w, int h)
        {
            var pixels = new uint[w * h];
            uint bg = Pack(Background);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
            void Fill(float x0, float z0, float x1, float z1, Color32 c, float minMeters = 0)
            {
                if (minMeters > 0)
                {
                    float gx = Mathf.Max(0, minMeters - (x1 - x0)) * .5f, gz = Mathf.Max(0, minMeters - (z1 - z0)) * .5f;
                    x0 -= gx; x1 += gx; z0 -= gz; z1 += gz;
                }
                MinimapMath.FillRect(pixels, w, h, minX, minZ, PixelsPerMeter, x0, z0, x1, z1, Pack(c));
            }

            foreach (var b in layer.Floors) Fill(b.min.x, b.min.z, b.max.x, b.max.z, CorridorColor);
            foreach (var room in floor.Rooms) Fill(room.Area.xMin, room.Area.yMin, room.Area.xMax, room.Area.yMax, RoomColor);
            foreach (var b in layer.Stairs)
            {
                Fill(b.min.x, b.min.z, b.max.x, b.max.z, StairColor);
                // Vạch bậc thang theo chiều dài của mảnh.
                bool alongZ = b.size.z >= b.size.x;
                float len = alongZ ? b.size.z : b.size.x;
                for (float s = 0.3f; s < len; s += 0.3f)
                    if (alongZ) Fill(b.min.x, b.min.z + s, b.max.x, b.min.z + s + 0.04f, StairLine);
                    else Fill(b.min.x + s, b.min.z, b.min.x + s + 0.04f, b.max.z, StairLine);
            }
            // Tủ, kệ cao đứng hẳn bên trong phòng (cách mép phòng hơn 0,6 m) là đồ đạc, không phải tường.
            var walls = new List<Bounds>();
            foreach (var b in layer.Walls)
            {
                bool inside = false;
                foreach (var room in floor.Rooms)
                {
                    var core = Rect.MinMaxRect(room.Area.xMin + .6f, room.Area.yMin + .6f, room.Area.xMax - .6f, room.Area.yMax - .6f);
                    if (core.width > 0 && core.height > 0 && core.Contains(new Vector2(b.min.x, b.min.z)) &&
                        core.Contains(new Vector2(b.max.x, b.max.z))) { inside = true; break; }
                }
                if (inside) layer.Props.Add(b); else walls.Add(b);
            }
            foreach (var b in layer.Props) Fill(b.min.x, b.min.z, b.max.x, b.max.z, PropColor);
            foreach (var b in walls) Fill(b.min.x, b.min.z, b.max.x, b.max.z, WallColor, 0.22f);
            foreach (var b in layer.Doors) Fill(b.min.x, b.min.z, b.max.x, b.max.z, DoorColor, 0.3f);

            var colors = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                uint p = pixels[i];
                colors[i] = new Color32((byte)p, (byte)(p >> 8), (byte)(p >> 16), (byte)(p >> 24));
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { name = "Minimap_Floor" + (floor.Index + 1), filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return texture;
        }

        static uint Pack(Color32 c) => (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24);

        static Sprite MakeSprite(int size, System.Func<int, int, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = inside(x, y) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
        }

        // ---------- Giao diện ----------

        void BuildPanel(Transform parent)
        {
            float mapHeight = MapWidth * height / width;
            panel = NewRect("Minimap2D", parent);
            Place(panel, new Vector2(1, 1), new Vector2(-24, -96), // dưới hai nút Gợi ý [H] / Nhật ký [J]
                new Vector2(MapWidth + Pad * 2, mapHeight + HeaderHeight + FooterHeight + Pad));
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = PanelColor; bg.raycastTarget = false;
            Border(panel, FrameColor, 1.5f);

            title = NewText("Title", panel, 19, TextAnchor.UpperLeft, TextColor);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(Pad, -8), new Vector2(280, 24));
            objectiveText = NewText("Objective", panel, 15, TextAnchor.UpperLeft, ObjectiveColor);
            Place(objectiveText.rectTransform, new Vector2(0, 1), new Vector2(Pad, -34), new Vector2(MapWidth - 90, 20));
            var hint = NewText("CloseHint", panel, 13, TextAnchor.UpperRight, DimText);
            hint.text = "[M] đóng";
            Place(hint.rectTransform, new Vector2(1, 1), new Vector2(-Pad, -36), new Vector2(80, 18));

            // Ô tầng: tầng đang đứng được tô sáng.
            for (int i = 0; i < floors.Count; i++)
            {
                var pip = NewRect("FloorPip" + (i + 1), panel);
                Place(pip, new Vector2(1, 1), new Vector2(-Pad - (floors.Count - 1 - i) * 34, -9), new Vector2(30, 22));
                var img = pip.gameObject.AddComponent<Image>(); img.raycastTarget = false;
                var label = NewText("Label", pip, 13, TextAnchor.MiddleCenter, TextColor);
                label.text = "T" + (floors[i].Index + 1);
                Stretch(label.rectTransform);
                floorPips.Add(img); floorPipLabels.Add(label);
            }

            mapRect = NewRect("Map", panel);
            Place(mapRect, new Vector2(0, 1), new Vector2(Pad, -HeaderHeight), new Vector2(MapWidth, mapHeight));
            map = mapRect.gameObject.AddComponent<RawImage>();
            map.raycastTarget = false;
            Border(mapRect, new Color(1, 1, 1, .06f), 1f);

            foreach (var floor in floors)
                foreach (var room in floor.Rooms)
                {
                    var min = ToMap(new Vector3(room.Area.xMin, 0, room.Area.yMin));
                    var max = ToMap(new Vector3(room.Area.xMax, 0, room.Area.yMax));
                    var hl = NewRect("Target" + room.Number, mapRect);
                    Place(hl, Vector2.zero, min, max - min);
                    room.Highlight = hl.gameObject.AddComponent<Image>();
                    room.Highlight.color = new Color(ObjectiveColor.r, ObjectiveColor.g, ObjectiveColor.b, .18f);
                    room.Highlight.raycastTarget = false;
                    Border(hl, ObjectiveColor, 2f);
                    hl.gameObject.SetActive(false);

                    room.Label = NewText("Room" + room.Number, mapRect, 15, TextAnchor.MiddleCenter, TextColor);
                    room.Label.supportRichText = true;
                    var center = ToMap(new Vector3(room.Area.center.x, 0, room.Area.center.y));
                    Place(room.Label.rectTransform, Vector2.zero, center, new Vector2(Mathf.Max(80, max.x - min.x), 38), new Vector2(.5f, .5f));
                    var shadow = room.Label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0, 0, 0, .85f); shadow.effectDistance = new Vector2(1, -1);
                    room.Label.gameObject.SetActive(false);
                }

            halo = NewRect("PlayerHalo", mapRect);
            Place(halo, Vector2.zero, Vector2.zero, new Vector2(30, 30), new Vector2(.5f, .5f));
            var haloImg = halo.gameObject.AddComponent<Image>();
            haloImg.sprite = circleSprite; haloImg.raycastTarget = false;
            haloImg.color = new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, .25f);
            arrow = NewRect("Player", mapRect);
            Place(arrow, Vector2.zero, Vector2.zero, new Vector2(19, 19), new Vector2(.5f, .5f));
            var arrowImg = arrow.gameObject.AddComponent<Image>();
            arrowImg.sprite = arrowSprite; arrowImg.color = PlayerColor; arrowImg.raycastTarget = false;
            var arrowShadow = arrow.gameObject.AddComponent<Shadow>();
            arrowShadow.effectColor = new Color(0, 0, 0, .9f); arrowShadow.effectDistance = new Vector2(1, -1);

            BuildLegend();
        }

        void BuildLegend()
        {
            var items = new (string text, Color color)[]
            {
                ("Phòng", RoomColor), ("Hành lang", CorridorColor), ("Cầu thang", StairColor),
                ("Cửa", DoorColor), ("Bạn", PlayerColor), ("Mục tiêu", ObjectiveColor)
            };
            float x = Pad;
            foreach (var (text, color) in items)
            {
                var swatch = NewRect("Legend_" + text, panel);
                Place(swatch, Vector2.zero, new Vector2(x, 9), new Vector2(11, 11));
                var img = swatch.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
                var label = NewText("LegendText_" + text, panel, 13, TextAnchor.MiddleLeft, DimText);
                label.text = text;
                Place(label.rectTransform, Vector2.zero, new Vector2(x + 16, 5), new Vector2(80, 18));
                x += 16 + text.Length * 7.5f + 16;
            }
        }

        // Viền thật bằng 4 dải mảnh. (Component Outline của Unity vẽ lại cả hình theo màu viền nên không dùng.)
        static void Border(RectTransform target, Color color, float thickness)
        {
            void Edge(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
            {
                var edge = NewRect(name, target);
                edge.anchorMin = anchorMin; edge.anchorMax = anchorMax; edge.pivot = new Vector2(.5f, .5f);
                edge.anchoredPosition = Vector2.zero; edge.sizeDelta = size;
                var img = edge.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
            }
            Edge("BorderTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, thickness));
            Edge("BorderBottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, thickness));
            Edge("BorderLeft", new Vector2(0, 0), new Vector2(0, 1), new Vector2(thickness, 0));
            Edge("BorderRight", new Vector2(1, 0), new Vector2(1, 1), new Vector2(thickness, 0));
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Neo và pivot trùng nhau (trừ khi chỉ định pivot riêng), vị trí tính từ điểm neo.
        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        Text NewText(string name, Transform parent, int size, TextAnchor anchor, Color color)
        {
            var rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size; text.alignment = anchor; text.color = color; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        Vector2 ToMap(Vector3 world)
        {
            float scale = MapWidth / width;
            return new Vector2((world.x - minX) * scale, (world.z - minZ) * scale);
        }

        // ---------- Trạng thái ----------

        void OnMissionChanged()
        {
            objectiveRoom = missions != null ? MinimapMath.ObjectiveRoom(missions.Objective) : null;
            if (shownFloor >= 0) ShowFloor(shownFloor, true);
        }

        (Floor floor, Room room) FindRoom(string number)
        {
            if (number == null) return (null, null);
            foreach (var f in floors) foreach (var r in f.Rooms) if (r.Number == number) return (f, r);
            return (null, null);
        }

        void ShowFloor(int index, bool force = false)
        {
            if (index < 0 || index >= floors.Count || index == shownFloor && !force) return;
            shownFloor = index;
            var floor = floors[index];
            map.texture = floor.Texture;
            foreach (var f in floors)
                foreach (var room in f.Rooms)
                {
                    if (room.Label == null) continue;
                    bool here = f == floor, target = room.Number == objectiveRoom;
                    room.Label.gameObject.SetActive(here);
                    room.Highlight.gameObject.SetActive(here && target);
                    string name = string.IsNullOrEmpty(room.Title) ? "" : $"\n<size=12>{room.Title}</size>";
                    room.Label.text = $"<b>{room.Number}</b>{name}";
                    room.Label.color = target ? ObjectiveColor : TextColor;
                }
            for (int i = 0; i < floorPips.Count; i++)
            {
                bool on = i == index;
                floorPips[i].color = on ? new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, .85f) : new Color(1, 1, 1, .08f);
                floorPipLabels[i].color = on ? new Color(.02f, .08f, .06f, 1f) : DimText;
            }
            title.text = $"BẢN ĐỒ · TẦNG {floor.Index + 1}";
            var (targetFloor, targetRoom) = FindRoom(objectiveRoom);
            if (targetRoom == null) objectiveText.text = objectiveRoom != null ? $"Mục tiêu: phòng {objectiveRoom}" : "";
            else
            {
                string where = targetFloor == floor ? "" :
                    targetFloor.Index > floor.Index ? $"  ↑ lên tầng {targetFloor.Index + 1}" : $"  ↓ xuống tầng {targetFloor.Index + 1}";
                string name = string.IsNullOrEmpty(targetRoom.Title) ? "" : " · " + targetRoom.Title;
                objectiveText.text = $"Mục tiêu: {targetRoom.Number}{name}{where}";
            }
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
            if (!IsOpen) return;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4f);
            if (shownFloor >= 0)
                foreach (var room in floors[shownFloor].Rooms)
                    if (room.Highlight != null && room.Highlight.gameObject.activeSelf)
                        room.Highlight.color = new Color(ObjectiveColor.r, ObjectiveColor.g, ObjectiveColor.b, .12f + .18f * pulse);
            bool hasPlayer = player != null;
            arrow.gameObject.SetActive(hasPlayer); halo.gameObject.SetActive(hasPlayer);
            if (!hasPlayer) return;
            ShowFloor(MinimapMath.FloorFor(player.position.y, bases));
            var p = ToMap(player.position);
            arrow.anchoredPosition = halo.anchoredPosition = p;
            arrow.localEulerAngles = new Vector3(0, 0, -player.eulerAngles.y);
            halo.localScale = Vector3.one * (0.85f + 0.3f * pulse);
        }

        void OnDestroy()
        {
            if (missions != null) missions.Changed -= OnMissionChanged;
            foreach (var floor in floors) if (floor.Texture != null) Destroy(floor.Texture);
            if (arrowSprite != null) { Destroy(arrowSprite.texture); Destroy(arrowSprite); }
            if (circleSprite != null) { Destroy(circleSprite.texture); Destroy(circleSprite); }
        }
    }
}
