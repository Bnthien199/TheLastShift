using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TheLastShift.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastShift.AR
{
    /// <summary>
    /// Thiết bị ECHO 204 dựng 3D trên marker, cùng bố cục và luật với bàn sửa PC (RepairCircuit).
    /// Khay chỉ có cục pin vừa quét. Người chơi kéo pin vào khoang nguồn, chạm pin để đảo chiều,
    /// kéo đầu dây P và OUT tới cọc đích, chạm cần gạt để đóng công tắc rồi kiểm tra thiết bị.
    /// Ứng dụng chỉ gửi circuit.completed khi RepairCircuit không còn lỗi.
    /// </summary>
    public sealed class EchoCircuitARBoard : MonoBehaviour
    {
        // Thiết bị rộng 3 đơn vị (giống BenchModel); 0,05 m mỗi đơn vị → khoảng 15 cm, vừa tờ marker 16 cm.
        const float MetersPerUnit = .05f;
        // Vật liệu nằm trong Resources để shader URP Lit luôn có trong bản build Scanner (thiếu shader thì hiện màu hồng).
        const string DeviceMaterial = "EchoDeviceLit";
        const float DragHeight = .42f, SnapRadius = .3f;
        const string TechnicalSheet = "Phiếu kỹ thuật · Khoang nguồn dùng một pin 1,5 V (AA hoặc AAA). Cực + hướng về tiếp điểm đồng. " +
                                      "Dây cấp nối P→IN, dây hồi nối OUT→R. Đóng công tắc rồi kiểm tra đèn báo phân cực.";

        static readonly Vector3 TrayRest = new(0, .17f, -1.25f);
        static readonly Vector3 BayCenter = new(-.75f, .23f, .35f);
        static readonly Vector3 DataPortCenter = new(-.75f, .1f, -.35f);
        static readonly Vector3 TerminalP = new(.05f, .1f, .35f), TerminalIn = new(.5f, .1f, .35f);
        static readonly Vector3 TerminalOut = new(1.25f, .1f, -.35f), TerminalR = new(.05f, .1f, -.35f);
        static readonly Vector3 SupplyRest = new(.3f, .3f, .05f), ReturnRest = new(1.0f, .3f, -.05f);

        string batteryClass;
        EchoScannerTcpClient client;
        RepairCircuit circuit;
        Transform rig, cell, lever, supplyHandle, returnHandle;
        LineRenderer supplyWire, returnWire;
        Renderer lamp;
        Material lampIdle, lampReady;
        readonly List<Material> materials = new();
        GameObject screenPanel;
        Text stateLine, feedback;
        Button testButton, resetButton;
        float started;
        int attempts;
        bool submitted, tracking;

        /// <summary>Gốc của thiết bị 3D; bộ điều khiển hủy đối tượng này khi đóng phiên.</summary>
        public GameObject CanvasObject => rig != null ? rig.gameObject : null;
        public RepairCircuit Circuit => circuit;
        public string Feedback => feedback != null ? feedback.text : null;
        public bool Submitted => submitted;

        public void Initialize(Transform marker, Camera arCamera, string recognizedBattery, EchoScannerTcpClient session)
        {
            batteryClass = recognizedBattery;
            client = session;
            started = Time.realtimeSinceStartup;
            circuit = new RepairCircuit();
            circuit.Select(batteryClass);

            if (arCamera != null && arCamera.GetComponent<PhysicsRaycaster>() == null) arCamera.gameObject.AddComponent<PhysicsRaycaster>();
            BuildRig(marker);
            BuildScreenPanel();
            Refresh("Kéo " + ScannerLabels.DisplayName(batteryClass) + " từ khay vào khoang phù hợp.");
        }

        // ---------- Luồng giống bàn PC ----------

        internal void DropBattery(Vector3 local)
        {
            if (submitted) return;
            if (Near(local, BayCenter, .65f, .3f))
            {
                if (!circuit.Fit(true)) { feedback.text = "Mở công tắc trước khi chỉnh."; }
                else feedback.text = "Đối chiếu dấu + trên pin và tiếp điểm đồng. Chạm vào pin để đảo chiều.";
            }
            else if (Near(local, DataPortCenter, .55f, .3f))
            {
                if (circuit.Closed) feedback.text = "Mở công tắc trước khi chỉnh.";
                else { circuit.Fit(false); feedback.text = "Cổng dữ liệu không có cặp tiếp điểm nguồn."; }
            }
            Refresh(null);
        }

        internal void TapBattery()
        {
            if (submitted) return;
            if (!circuit.InSupplyBay) { feedback.text = "Kéo pin vào khoang trước khi đảo chiều."; return; }
            feedback.text = circuit.Rotate() ? "Đã đảo pin." : "Mở công tắc trước khi chỉnh.";
            Refresh(null);
        }

        internal void TapSwitch()
        {
            if (submitted) return;
            circuit.ToggleSwitch();
            feedback.text = circuit.Closed ? "Công tắc đóng." : "Công tắc mở. Có thể chỉnh mạch.";
            Refresh(null);
        }

        internal void DropLead(bool supply, Vector3 local)
        {
            if (submitted) return;
            bool onIn = Flat(local - TerminalIn) <= SnapRadius, onR = Flat(local - TerminalR) <= SnapRadius;
            if (onIn || onR)
                feedback.text = circuit.Connect(supply, supply == onIn) ? "Đã nối dây." : "Đấu nối chưa hợp lệ. Kiểm tra sơ đồ và mở công tắc.";
            Refresh(null);
        }

        void TestDevice()
        {
            if (submitted) return;
            attempts = Math.Min(999, attempts + 1);
            string fault = circuit.Fault();
            if (fault != null) { feedback.text = fault; return; }
            if (client == null) { feedback.text = "Chưa kết nối PC. Ghép lại bằng QR ở phòng 204."; return; }
            submitted = true;
            var payload = new JObject
            {
                ["markerId"] = ScannerSession.Marker, ["componentClassId"] = batteryClass,
                ["polarityCorrect"] = circuit.PositiveAligned, ["supplyLead"] = circuit.SupplyLead,
                ["returnLead"] = circuit.ReturnLead, ["switchClosed"] = circuit.Closed,
                ["attempts"] = Math.Max(1, attempts),
                ["durationMs"] = Math.Max(0, Math.Min(600000, (int)((Time.realtimeSinceStartup - started) * 1000)))
            };
            if (!client.Send("circuit.completed", payload))
            {
                submitted = false;
                feedback.text = "PC mất kết nối. Giữ marker trong khung hình rồi thử lại.";
                return;
            }
            lamp.sharedMaterial = lampReady;
            Refresh("Đèn kiểm tra sáng ổn định. Đang gửi xác nhận về PC…");
        }

        void ResetCircuit()
        {
            if (submitted) return;
            circuit = new RepairCircuit();
            circuit.Select(batteryClass);
            Refresh("Đã ngắt và tháo mạch.");
        }

        public void SetTracking(bool visible)
        {
            tracking = visible;
            bool phase = client == null || client.LatestSnapshot != null &&
                (string)client.LatestSnapshot["phase"] is "CircuitReady" or "CircuitSolved";
            if (rig != null) rig.gameObject.SetActive(visible && phase);
            if (screenPanel != null) screenPanel.SetActive(phase);
            if (testButton != null) testButton.interactable = visible && !submitted;
            if (resetButton != null) resetButton.interactable = visible && !submitted;
        }

        /// <summary>Đặt mọi chi tiết 3D theo trạng thái RepairCircuit và cập nhật dòng trạng thái như bàn PC.</summary>
        void Refresh(string message)
        {
            if (message != null) feedback.text = message;
            cell.localPosition = circuit.InSupplyBay ? BayCenter : TrayRest;
            cell.localRotation = Quaternion.Euler(0, circuit.PositiveAligned ? 0 : 180, 0);
            lever.localRotation = Quaternion.Euler(circuit.Closed ? 38 : -38, 0, 0);
            supplyHandle.localPosition = circuit.SupplyLead ? TerminalIn + Vector3.up * .12f : SupplyRest;
            returnHandle.localPosition = circuit.ReturnLead ? TerminalR + Vector3.up * .12f : ReturnRest;
            UpdateWires();
            stateLine.text = "P → IN   /   OUT → R\n" +
                             (circuit.InSupplyBay ? (circuit.PositiveAligned ? "Pin: + hướng tiếp điểm đồng." : "Pin: − hướng tiếp điểm đồng.") : "Pin: đang ở khay.") +
                             (circuit.Closed ? "   Công tắc đóng." : "   Công tắc mở.");
            SetTracking(tracking);
        }

        void UpdateWires()
        {
            SetWire(supplyWire, TerminalP + Vector3.up * .12f, supplyHandle.localPosition);
            SetWire(returnWire, TerminalOut + Vector3.up * .12f, returnHandle.localPosition);
        }

        static void SetWire(LineRenderer wire, Vector3 from, Vector3 to)
        {
            var mid = (from + to) * .5f + Vector3.up * .18f;
            wire.positionCount = 3;
            wire.SetPosition(0, from); wire.SetPosition(1, mid); wire.SetPosition(2, to);
        }

        static bool Near(Vector3 p, Vector3 center, float halfX, float halfZ) =>
            Mathf.Abs(p.x - center.x) <= halfX && Mathf.Abs(p.z - center.z) <= halfZ;

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ---------- Kéo thả ----------

        internal bool CanDrag => !submitted && rig != null && rig.gameObject.activeInHierarchy;

        internal Vector3? ProjectToBoard(PointerEventData eventData)
        {
            var cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;
            if (cam == null) return null;
            var plane = new Plane(rig.up, rig.TransformPoint(Vector3.up * DragHeight));
            var ray = cam.ScreenPointToRay(eventData.position);
            if (!plane.Raycast(ray, out float distance)) return null;
            var local = rig.InverseTransformPoint(ray.GetPoint(distance));
            local.y = DragHeight;
            return local;
        }

        internal void DragVisual(EchoBoardPart.Kind kind, Vector3 local)
        {
            switch (kind)
            {
                case EchoBoardPart.Kind.Battery: cell.localPosition = local; break;
                case EchoBoardPart.Kind.SupplyLead: supplyHandle.localPosition = local; UpdateWires(); break;
                case EchoBoardPart.Kind.ReturnLead: returnHandle.localPosition = local; UpdateWires(); break;
            }
        }

        internal void EndDrag(EchoBoardPart.Kind kind, Vector3 local)
        {
            switch (kind)
            {
                case EchoBoardPart.Kind.Battery: DropBattery(local); break;
                case EchoBoardPart.Kind.SupplyLead: DropLead(true, local); break;
                case EchoBoardPart.Kind.ReturnLead: DropLead(false, local); break;
            }
        }

        internal void Tap(EchoBoardPart.Kind kind)
        {
            if (kind == EchoBoardPart.Kind.Battery) TapBattery();
            else if (kind == EchoBoardPart.Kind.Switch) TapSwitch();
        }

        // ---------- Dựng thiết bị 3D (theo BenchModel của PC) ----------

        void BuildRig(Transform marker)
        {
            rig = new GameObject("ECHO 204 AR Device").transform;
            rig.SetParent(marker, false);
            // Vuforia đặt image target trên mặt phẳng XZ, +Y hướng ra khỏi tờ giấy, giống trục của BenchModel.
            float markerScale = Mathf.Abs(marker.lossyScale.x) > 1e-5f ? Mathf.Abs(marker.lossyScale.x) : 1f;
            rig.localScale = Vector3.one * (MetersPerUnit / markerScale);
            // Đáy vỏ máy (y = −0,36) chạm mặt giấy.
            rig.localPosition = Vector3.up * (.36f * MetersPerUnit / markerScale);

            var steel = Finish("687D79"); var black = Finish("293538"); var copper = Finish("BA804E");
            var red = Finish("A44C42"); var tray = Finish("1C2629"); var port = Finish("11181A");
            lampIdle = Finish("6E2C27"); lampReady = Finish("93D795");

            Part("Case", PrimitiveType.Cube, new Vector3(0, -.18f, 0), new Vector3(3, .36f, 1.55f), steel);
            Part("Tray", PrimitiveType.Cube, new Vector3(0, -.03f, -1.25f), new Vector3(1.6f, .06f, .55f), tray);

            // Khoang nguồn: tiếp điểm đồng (+) bên phải, lò xo (−) bên trái.
            Part("Battery cradle", PrimitiveType.Cube, new Vector3(-.75f, .05f, .35f), new Vector3(1.15f, .1f, .43f), black);
            Part("Positive contact", PrimitiveType.Cube, new Vector3(-.13f, .18f, .35f), new Vector3(.08f, .28f, .4f), copper);
            Part("Negative spring", PrimitiveType.Cylinder, new Vector3(-1.37f, .2f, .35f), new Vector3(.18f, .05f, .18f), steel)
                .localRotation = Quaternion.Euler(0, 0, 90);
            // Cổng dữ liệu: khe đen không có cặp tiếp điểm nguồn.
            Part("Data port", PrimitiveType.Cube, DataPortCenter, new Vector3(.9f, .1f, .32f), port);
            Part("Data pins", PrimitiveType.Cube, DataPortCenter + Vector3.up * .06f, new Vector3(.6f, .02f, .08f), steel);

            // Đường mạch cố định: + → P, IN → công tắc → đèn → OUT, R → lò xo (−).
            Trace(new Vector3(-.13f, .02f, .35f), TerminalP, copper);
            Trace(TerminalIn, new Vector3(1.25f, .1f, .35f), copper);
            Trace(new Vector3(1.25f, .1f, .35f), TerminalOut, copper);
            Trace(TerminalR, new Vector3(-1.37f, .1f, -.35f), copper);
            Trace(new Vector3(-1.37f, .1f, -.35f), new Vector3(-1.37f, .1f, .35f), copper);

            foreach (var t in new[] { TerminalP, TerminalIn, TerminalOut, TerminalR })
                Part("Terminal", PrimitiveType.Cylinder, t, new Vector3(.16f, .09f, .16f), copper);

            var switchBase = Part("Switch base", PrimitiveType.Cube, new Vector3(.88f, .07f, .35f), new Vector3(.32f, .14f, .3f), black);
            lever = Part("Toggle", PrimitiveType.Cube, new Vector3(.88f, .22f, .35f), new Vector3(.12f, .42f, .12f), red);
            Interactive(lever, EchoBoardPart.Kind.Switch, new Vector3(2.4f, 1.2f, 2.4f));
            Interactive(switchBase, EchoBoardPart.Kind.Switch, Vector3.one);
            lamp = Part("Polarized indicator", PrimitiveType.Sphere, new Vector3(1.25f, .14f, .35f), Vector3.one * .26f, lampIdle).GetComponent<Renderer>();

            // Pin vừa quét: AAA ngắn và mảnh hơn AA.
            bool aaa = batteryClass == ScannerLabels.BatteryAAA;
            cell = new GameObject(aaa ? "AAA" : "AA").transform; cell.SetParent(rig, false);
            float length = aaa ? .36f : .43f, girth = aaa ? .21f : .27f;
            Part("Jacket", PrimitiveType.Cylinder, Vector3.zero, new Vector3(girth, length, girth), copper, cell).localRotation = Quaternion.Euler(0, 0, 90);
            Part("Positive terminal", PrimitiveType.Cylinder, new Vector3(length + .03f, 0, 0), new Vector3(.11f, .05f, .11f), steel, cell)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Part("Negative cap", PrimitiveType.Cylinder, new Vector3(-length - .01f, 0, 0), new Vector3(girth * .9f, .02f, girth * .9f), steel, cell)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Interactive(cell, EchoBoardPart.Kind.Battery, Vector3.one).gameObject.AddComponent<BoxCollider>().size = new Vector3(1.1f, .45f, .45f);

            supplyWire = Wire("Supply lead", red);
            returnWire = Wire("Return lead", black);
            supplyHandle = Part("P lead end", PrimitiveType.Sphere, SupplyRest, Vector3.one * .16f, red);
            returnHandle = Part("OUT lead end", PrimitiveType.Sphere, ReturnRest, Vector3.one * .16f, black);
            Interactive(supplyHandle, EchoBoardPart.Kind.SupplyLead, Vector3.one * 2.2f);
            Interactive(returnHandle, EchoBoardPart.Kind.ReturnLead, Vector3.one * 2.2f);

            BuildLabels();
        }

        Transform Part(string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
        {
            var obj = GameObject.CreatePrimitive(shape); obj.name = name;
            obj.transform.SetParent(parent != null ? parent : rig, false);
            obj.transform.localPosition = pos; obj.transform.localScale = scale;
            // Bản build Scanner có thể lược bỏ CapsuleCollider (scene không dùng), nên primitive trụ không có collider.
            // Chỉ các chi tiết tương tác mới cần collider; Interactive() tự thêm collider khi cần.
            // Gọi GetComponent<CapsuleCollider> tường minh để bản build giữ lớp này: CreatePrimitive(Cylinder) cần nó, thiếu thì ghi lỗi.
            foreach (var capsule in obj.GetComponents<CapsuleCollider>()) Destroy(capsule);
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            return obj.transform;
        }

        void Trace(Vector3 from, Vector3 to, Material mat)
        {
            from.y = to.y = .01f;
            var strip = Part("Trace", PrimitiveType.Cube, (from + to) * .5f, new Vector3(.05f, .02f, Flat(to - from) + .05f), mat);
            if (Flat(to - from) > 1e-4f) strip.localRotation = Quaternion.LookRotation(new Vector3(to.x - from.x, 0, to.z - from.z));
        }

        EchoBoardPart Interactive(Transform target, EchoBoardPart.Kind kind, Vector3 colliderScale)
        {
            // Thêm collider tường minh (BoxCollider/SphereCollider được tham chiếu trong code nên không bị lược khỏi bản build).
            if (target.name.EndsWith("lead end", StringComparison.Ordinal))
                target.gameObject.AddComponent<SphereCollider>().radius = .5f * colliderScale.x;
            else if (target.GetComponent<MeshFilter>() != null)
                target.gameObject.AddComponent<BoxCollider>().size = colliderScale;
            var part = target.gameObject.AddComponent<EchoBoardPart>();
            part.Initialize(this, kind);
            return part;
        }

        LineRenderer Wire(string name, Material mat)
        {
            var wire = new GameObject(name).AddComponent<LineRenderer>();
            wire.transform.SetParent(rig, false);
            wire.useWorldSpace = false;
            wire.sharedMaterial = mat;
            wire.widthMultiplier = .05f * MetersPerUnit;
            wire.numCapVertices = 4;
            // Vật liệu Lit cần pháp tuyến, nếu không dây đỏ bị tối gần như đen.
            wire.generateLightingData = true;
            wire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return wire;
        }

        Material baseMaterial;

        Material Finish(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            if (baseMaterial == null) baseMaterial = Resources.Load<Material>(DeviceMaterial);
            Material source = baseMaterial;
            GameObject probe = null;
            if (source == null)
            {
                Debug.LogWarning("ECHO AR: thiếu Resources/" + DeviceMaterial + ", dùng vật liệu mặc định của primitive.");
                probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                source = probe.GetComponent<Renderer>().sharedMaterial;
            }
            var material = new Material(source) { color = color };
            if (probe != null) Destroy(probe);
            materials.Add(material);
            return material;
        }

        void BuildLabels()
        {
            var canvasObject = new GameObject("Device labels", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(rig, false);
            canvasObject.transform.localPosition = Vector3.up * .012f;
            canvasObject.transform.localRotation = Quaternion.Euler(90, 0, 0);
            canvasObject.transform.localScale = Vector3.one * .01f;
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 10;
            ((RectTransform)canvasObject.transform).sizeDelta = new Vector2(300, 300);
            var root = canvasObject.transform;
            var dim = new Color(.86f, .9f, .88f);
            Label(root, "KHOANG NGUỒN", new Vector3(-.75f, 0, .66f), 9, dim);
            Label(root, "+", new Vector3(-.13f, 0, .66f), 14, new Color(.93f, .7f, .45f));
            Label(root, "−", new Vector3(-1.37f, 0, .66f), 14, dim);
            Label(root, "CỔNG DỮ LIỆU", new Vector3(-.75f, 0, -.62f), 9, dim);
            // Nhãn đặt phía trước cọc (phía người cầm máy) để cọc không che chữ.
            Label(root, "P", TerminalP + new Vector3(0, 0, -.22f), 12, Color.white);
            Label(root, "IN", TerminalIn + new Vector3(0, 0, -.22f), 12, Color.white);
            Label(root, "OUT", TerminalOut + new Vector3(0, 0, -.2f), 12, Color.white);
            Label(root, "R", TerminalR + new Vector3(0, 0, -.2f), 12, Color.white);
            Label(root, "CÔNG TẮC", new Vector3(.88f, 0, .12f), 8, dim);
            Label(root, "ĐÈN BÁO", new Vector3(1.25f, 0, .66f), 8, dim);
            Label(root, "KHAY · " + ScannerLabels.DisplayName(batteryClass).ToUpperInvariant(), new Vector3(0, 0, -1.6f), 9, dim);
        }

        static void Label(Transform canvas, string value, Vector3 rigPosition, int size, Color color)
        {
            var rect = new GameObject("Label " + value, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(canvas, false);
            rect.sizeDelta = new Vector2(70, 14);
            rect.anchoredPosition = new Vector2(rigPosition.x * 100, rigPosition.z * 100);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value; text.fontSize = size; text.color = color; text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ---------- Bảng trên màn hình (giống bảng 204 của PC) ----------

        void BuildScreenPanel()
        {
            screenPanel = new GameObject("ECHO 204 Device Panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = screenPanel.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5;
            var scaler = screenPanel.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .45f;

            var panel = Rect(screenPanel.transform, "Panel", new Vector2(1040, 560), new Vector2(0, 300));
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0);
            panel.gameObject.AddComponent<Image>().color = new Color(.035f, .05f, .055f, .9f);
            Text(panel, "Title", "204   /   THIẾT BỊ NGHIÊN CỨU ECHO", 34, new Vector2(980, 56), new Vector2(0, 238), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Text(panel, "Sheet", TechnicalSheet, 23, new Vector2(980, 110), new Vector2(0, 150), new Color(.85f, .9f, .88f), FontStyle.Normal, TextAnchor.UpperLeft);
            stateLine = Text(panel, "State", "", 24, new Vector2(980, 70), new Vector2(0, 55), new Color(.62f, .86f, .66f), FontStyle.Bold, TextAnchor.MiddleLeft);
            feedback = Text(panel, "Feedback", "", 24, new Vector2(980, 70), new Vector2(0, -25), new Color(.95f, .82f, .6f), FontStyle.Normal, TextAnchor.MiddleLeft);
            Text(panel, "Hint", "Kéo pin và đầu dây bằng ngón tay · chạm pin để đảo chiều · chạm cần gạt để đóng/mở công tắc", 19,
                new Vector2(980, 50), new Vector2(0, -88), new Color(.6f, .68f, .68f), FontStyle.Italic, TextAnchor.MiddleLeft);
            testButton = Button(panel, "TestDevice", "KIỂM TRA THIẾT BỊ", new Vector2(-250, -195), new Vector2(470, 90), TestDevice, new Color(.24f, .43f, .33f));
            resetButton = Button(panel, "Reset", "THÁO MẠCH VÀ LÀM LẠI", new Vector2(250, -195), new Vector2(470, 90), ResetCircuit, new Color(.17f, .21f, .22f));
        }

        static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }

        static Text Text(Transform parent, string name, string value, int size, Vector2 rectSize, Vector2 position, Color color, FontStyle style, TextAnchor anchor)
        {
            var rect = Rect(parent, name, rectSize, position); var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text = value; text.fontSize = size;
            text.color = color; text.alignment = anchor; text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; text.raycastTarget = false;
            return text;
        }

        static Button Button(Transform parent, string name, string title, Vector2 position, Vector2 size, Action onClick, Color color)
        {
            var rect = Rect(parent, name, size, position); var image = rect.gameObject.AddComponent<Image>(); image.color = color;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            Text(rect, "Label", title, 26, size - new Vector2(10, 8), Vector2.zero, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            button.onClick.AddListener(() => onClick());
            return button;
        }

        void OnDestroy()
        {
            if (rig != null) Destroy(rig.gameObject);
            if (screenPanel != null) Destroy(screenPanel);
            foreach (var material in materials) if (material != null) Destroy(material);
        }
    }

    /// <summary>Chi tiết chạm/kéo được trên thiết bị AR. Chạm và kéo dùng chung EventSystem với giao diện.</summary>
    public sealed class EchoBoardPart : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public enum Kind { Battery, Switch, SupplyLead, ReturnLead }
        EchoCircuitARBoard owner;
        Kind kind;
        bool dragging;
        Vector3 last;

        internal void Initialize(EchoCircuitARBoard board, Kind partKind) { owner = board; kind = partKind; }

        bool Draggable => kind != Kind.Switch;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragging || eventData.dragging) return;
            owner.Tap(kind);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!Draggable || !owner.CanDrag) return;
            dragging = true;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            var local = owner.ProjectToBoard(eventData);
            if (!local.HasValue) return;
            last = local.Value;
            owner.DragVisual(kind, last);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            dragging = false;
            owner.EndDrag(kind, last);
        }
    }
}
