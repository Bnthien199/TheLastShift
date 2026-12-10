using System.Collections.Generic;
using UnityEngine;

namespace TheLastShift.Progression
{
    // Thay các khối greybox ở điểm tương tác (tủ cầu chì 104, máy phát 104, bàn phím 203, thiết bị ECHO 204)
    // bằng mô hình gắn đúng vào tường/mặt bàn. Collider tương tác giữ nguyên vị trí, chỉ tắt phần hiển thị.
    // Số đo lấy từ scene: tường đông 104 ở x = 22.75, đường ống chạy dọc z 5.05–5.45; tường tây 203 ở x = 1.25;
    // mặt bàn 204 cao y = 4.95, màn hình phía sau ở z = 12.1; mặt trước thân máy phát ở z = 8.0, nóc y = 1.5.
    [DisallowMultipleComponent]
    public sealed class PuzzleFixtures : MonoBehaviour
    {
        public static readonly string[] GreyboxRenderers =
            { "FuseBox_104_Interaction", "FuseBoxProxy", "Generator_104_Interaction", "Keypad_203_Interaction", "IsolationConsole_204_Interaction" };

        MissionRun run;
        Transform root;
        Font font;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly List<Material> owned = new List<Material>();
        Renderer fuseLamp, generatorLamp, keypadLamp, echoLamp;
        TextMesh echoScreen;
        Material red, green, amber;
        public Transform Root => root;

        internal void Initialize(MissionRun missions)
        {
            run = missions;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            CollectSceneMaterials();
            red = Tinted("Lamp_Red", new Color(.75f, .08f, .06f), new Color(1.4f, .12f, .08f));
            green = Tinted("Lamp_Green", new Color(.1f, .7f, .3f), new Color(.15f, 1.4f, .45f));
            amber = Tinted("Lamp_Amber", new Color(.85f, .55f, .1f), new Color(1.3f, .75f, .1f));
            root = new GameObject("PuzzleFixtures").transform;
            HideGreybox();
            BuildFuseCabinet();
            BuildGeneratorPanel();
            BuildKeypad();
            BuildEchoDevice();
            if (run != null) { run.Evidence += OnEvidence; run.Changed += Refresh; }
            Refresh();
        }

        public static int HideGreybox()
        {
            int hidden = 0;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                if (System.Array.IndexOf(GreyboxRenderers, r.name) >= 0 && r.enabled) { r.enabled = false; hidden++; }
            return hidden;
        }

        void CollectSceneMaterials()
        {
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                foreach (var m in r.sharedMaterials)
                    if (m != null && !materials.ContainsKey(m.name)) materials[m.name] = m;
        }

        Material Scene(string name, Color fallback)
        {
            Material m;
            if (materials.TryGetValue(name, out m)) return m;
            return Tinted(name + "_Fallback", fallback, Color.black);
        }

        Material Tinted(string name, Color color, Color emission)
        {
            Material source;
            materials.TryGetValue("Metal_Dark", out source);
            var m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = name;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .35f);
            if (emission.maxColorComponent > 0 && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            owned.Add(m);
            return m;
        }

        Transform Group(string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return t;
        }

        // Khối trang trí không có collider để không chặn tia tương tác hay NavMesh.
        Renderer Box(Transform parent, string name, Vector3 local, Vector3 size, Material material, PrimitiveType type = PrimitiveType.Cube, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>(); if (col != null) DestroyImmediate(col);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return r;
        }

        TextMesh Label(Transform parent, string name, string text, Vector3 local, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = font; mesh.text = text; mesh.fontSize = 64; mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter; mesh.alignment = TextAlignment.Center; mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return mesh;
        }

        // Trục cục bộ của mọi nhóm: +z hướng vào tường/thiết bị, -z hướng về phía người chơi.
        void BuildFuseCabinet()
        {
            var steel = Scene("RailAndFixtureMetal", new Color(.4f, .44f, .44f));
            var dark = Scene("Metal_Dark", new Color(.23f, .28f, .29f));
            var rubber = Scene("Cable_Rubber", new Color(.04f, .05f, .05f));
            // Tủ đúng chỗ thiết kế gốc: mặt cánh ở x = 22.45, z 4.55–5.45; tờ phiếu bảo trì có sẵn nằm trên cánh tủ.
            var g = Group("FuseCabinet_104", new Vector3(22.6f, 1.4f, 5f), 90);
            Box(g, "Body", Vector3.zero, new Vector3(.9f, .8f, .3f), steel);
            Box(g, "DoorSeamTop", new Vector3(0, .37f, -.152f), new Vector3(.84f, .012f, .006f), dark);
            Box(g, "DoorSeamBottom", new Vector3(0, -.37f, -.152f), new Vector3(.84f, .012f, .006f), dark);
            Box(g, "DoorSeamLeft", new Vector3(-.42f, 0, -.152f), new Vector3(.012f, .75f, .006f), dark);
            Box(g, "DoorSeamRight", new Vector3(.42f, 0, -.152f), new Vector3(.012f, .75f, .006f), dark);
            Box(g, "Handle", new Vector3(.38f, -.05f, -.17f), new Vector3(.025f, .16f, .03f), dark);
            Box(g, "HingeTop", new Vector3(-.44f, .28f, -.13f), new Vector3(.02f, .08f, .04f), dark);
            Box(g, "HingeBottom", new Vector3(-.44f, -.28f, -.13f), new Vector3(.02f, .08f, .04f), dark);
            fuseLamp = Box(g, "StatusLamp", new Vector3(.36f, .31f, -.16f), new Vector3(.035f, .035f, .02f), red, PrimitiveType.Sphere);
            Label(g, "Plate", "TỦ ĐIỆN 104  ·  F01 ĐÈN  ·  F02 ĐIỀU KHIỂN", new Vector3(0, .31f, -.156f), .0036f, new Color(.92f, .9f, .82f));
            // Ống luồn dây từ nóc tủ lên trần, bám tường, nằm bên phải để tránh ba ống đứng.
            Box(g, "Conduit", new Vector3(.3f, 1.245f, .05f), new Vector3(.05f, .85f, .05f), rubber, PrimitiveType.Cylinder);
            Box(g, "ConduitClamp", new Vector3(.3f, .62f, .05f), new Vector3(.08f, .025f, .08f), dark);

            // Ba ống đứng có sẵn trong scene (x = 22.37; z = 5.10 / 5.22 / 5.34; y 0.2–2.9) lơ lửng hai đầu:
            // thêm khuỷu quay vào tường ở trên, hộp nối dưới sàn và hai giá đỡ bắt vào tường.
            var pipes = Group("ConduitSupports_104", Vector3.zero, 0);
            foreach (float z in new[] { 5.10f, 5.22f, 5.34f })
            {
                Box(pipes, "Elbow" + z, new Vector3(22.56f, 2.9f, z), new Vector3(.045f, .19f, .045f), rubber, PrimitiveType.Cylinder, new Vector3(0, 0, 90));
                Box(pipes, "ElbowJoint" + z, new Vector3(22.37f, 2.9f, z), new Vector3(.055f, .055f, .055f), dark, PrimitiveType.Sphere);
                Box(pipes, "WallFlange" + z, new Vector3(22.735f, 2.9f, z), new Vector3(.03f, .08f, .08f), dark);
            }
            Box(pipes, "FloorJunction", new Vector3(22.42f, .11f, 5.22f), new Vector3(.2f, .22f, .38f), dark);
            foreach (float y in new[] { .62f, 2.25f })
            {
                Box(pipes, "Strap" + y, new Vector3(22.345f, y, 5.22f), new Vector3(.02f, .035f, .38f), dark);
                Box(pipes, "ArmA" + y, new Vector3(22.55f, y, 5.03f), new Vector3(.4f, .025f, .025f), dark);
                Box(pipes, "ArmB" + y, new Vector3(22.55f, y, 5.41f), new Vector3(.4f, .025f, .025f), dark);
            }
        }

        void BuildGeneratorPanel()
        {
            var dark = Scene("Metal_Dark", new Color(.23f, .28f, .29f));
            var steel = Scene("RailAndFixtureMetal", new Color(.4f, .44f, .44f));
            var dial = Scene("Ceramic_DialFace", new Color(.68f, .7f, .61f));
            // Hộp điều khiển ngồi trên nóc thân máy, sát mép trước.
            var g = Group("GeneratorPanel_104", new Vector3(19f, 1.66f, 8.14f), 0);
            Box(g, "Housing", Vector3.zero, new Vector3(.5f, .32f, .22f), dark);
            Box(g, "Face", new Vector3(0, 0, -.112f), new Vector3(.46f, .28f, .006f), steel);
            Box(g, "GaugeLeft", new Vector3(-.13f, .04f, -.118f), new Vector3(.09f, .006f, .09f), dial, PrimitiveType.Cylinder, new Vector3(90, 0, 0));
            Box(g, "GaugeRight", new Vector3(.01f, .04f, -.118f), new Vector3(.09f, .006f, .09f), dial, PrimitiveType.Cylinder, new Vector3(90, 0, 0));
            Box(g, "StartButton", new Vector3(.15f, -.06f, -.12f), new Vector3(.06f, .012f, .06f), red, PrimitiveType.Cylinder, new Vector3(90, 0, 0));
            generatorLamp = Box(g, "RunLamp", new Vector3(.15f, .07f, -.12f), new Vector3(.03f, .03f, .02f), amber, PrimitiveType.Sphere);
            Label(g, "Plate", "MÁY PHÁT DỰ PHÒNG", new Vector3(-.06f, -.085f, -.118f), .0035f, new Color(.95f, .92f, .82f));
        }

        void BuildKeypad()
        {
            var dark = Scene("Metal_Dark", new Color(.23f, .28f, .29f));
            var steel = Scene("RailAndFixtureMetal", new Color(.4f, .44f, .44f));
            var screen = Scene("Screen", new Color(.13f, .42f, .44f));
            // Bảng mã gắn phẳng trên tường tây 203 (mặt tường x = 1.25), cao ngang tầm tay.
            var g = Group("Keypad_203", new Vector3(1.27f, 5.42f, 4.5f), -90);
            Box(g, "Plate", Vector3.zero, new Vector3(.2f, .3f, .04f), steel);
            Box(g, "Display", new Vector3(0, .095f, -.022f), new Vector3(.15f, .05f, .006f), screen);
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 3; col++)
                    Box(g, "Key" + row + col, new Vector3(-.05f + col * .05f, .035f - row * .045f, -.024f), new Vector3(.036f, .032f, .012f), dark);
            keypadLamp = Box(g, "Lamp", new Vector3(.075f, .13f, -.024f), new Vector3(.018f, .018f, .012f), red, PrimitiveType.Sphere);
            Label(g, "Caption", "ECHO · 203", new Vector3(0, -.135f, -.022f), .0026f, new Color(.92f, .9f, .82f));
        }

        void BuildEchoDevice()
        {
            var dark = Scene("Metal_Dark", new Color(.23f, .28f, .29f));
            var shell = Scene("Plastic_Yellowed", new Color(.9f, .86f, .74f));
            var screen = Scene("Screen", new Color(.13f, .42f, .44f));
            var rubber = Scene("Cable_Rubber", new Color(.04f, .05f, .05f));
            var copper = Tinted("Contact_Copper", new Color(.72f, .45f, .2f), Color.black);
            // Thiết bị ngồi trên mặt bàn (y = 4.95), lùi sát màn hình phía sau.
            var g = Group("EchoScannerDevice_204", new Vector3(15.5f, 4.95f, 11.86f), 0);
            Box(g, "Case", new Vector3(0, .07f, 0), new Vector3(.58f, .14f, .36f), shell);
            Box(g, "Bumper", new Vector3(0, .015f, 0), new Vector3(.6f, .03f, .38f), dark);
            // Màn hình nghiêng ở phía sau.
            var hood = new GameObject("ScreenHood").transform;
            hood.SetParent(g, false); hood.localPosition = new Vector3(0, .2f, .1f); hood.localRotation = Quaternion.Euler(-20, 0, 0);
            Box(hood, "Bezel", Vector3.zero, new Vector3(.4f, .18f, .03f), dark);
            Box(hood, "Glass", new Vector3(0, 0, -.017f), new Vector3(.36f, .145f, .004f), screen);
            echoScreen = Label(hood, "ScreenText", "", new Vector3(0, 0, -.021f), .0034f, new Color(.6f, 1f, .95f));
            // Marker AR in trên nắp: điện thoại ECHO Scanner quét để dựng bảng mạch AR.
            Box(g, "MarkerPlate", new Vector3(-.17f, .142f, -.06f), new Vector3(.17f, .004f, .17f), MarkerMaterial());
            Label(g, "MarkerCaption", "MARKER AR", new Vector3(-.17f, .145f, -.165f), .0022f, new Color(.15f, .15f, .15f))
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            // Khoang pin hở với hai tiếp điểm đồng.
            Box(g, "BatteryBay", new Vector3(.14f, .141f, -.07f), new Vector3(.16f, .006f, .07f), rubber);
            Box(g, "ContactPlus", new Vector3(.07f, .148f, -.07f), new Vector3(.008f, .014f, .04f), copper);
            Box(g, "ContactMinus", new Vector3(.21f, .148f, -.07f), new Vector3(.008f, .014f, .04f), copper);
            Label(g, "BayCaption", "+  1,5 V  −", new Vector3(.14f, .145f, -.125f), .0022f, new Color(.15f, .15f, .15f))
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            // Giá đỡ điện thoại phía trước, gợi ý dùng ECHO Scanner.
            var cradle = new GameObject("PhoneCradle").transform;
            cradle.SetParent(g, false); cradle.localPosition = new Vector3(.245f, .2f, .03f); cradle.localRotation = Quaternion.Euler(-15, 0, 0);
            Box(cradle, "Phone", Vector3.zero, new Vector3(.075f, .15f, .009f), dark);
            Box(cradle, "PhoneScreen", new Vector3(0, .005f, -.0055f), new Vector3(.066f, .128f, .002f), screen);
            echoLamp = Box(g, "LinkLamp", new Vector3(.26f, .142f, .13f), new Vector3(.02f, .02f, .02f), amber, PrimitiveType.Sphere);
            Box(g, "Cable", new Vector3(-.3f, .03f, .12f), new Vector3(.03f, .14f, .03f), rubber, PrimitiveType.Cylinder, new Vector3(0, 0, 90));
        }

        // Marker kiểu fiducial vuông: viền đen, lưới 6×6 cố định (chỉ để trang trí trong game).
        Material MarkerMaterial()
        {
            const int cells = 8, px = 8;
            var tex = new Texture2D(cells * px, cells * px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "EchoMarker204" };
            uint seed = 0x2041u;
            var pixels = new Color32[cells * px * cells * px];
            for (int cy = 0; cy < cells; cy++)
                for (int cx = 0; cx < cells; cx++)
                {
                    bool border = cx == 0 || cy == 0 || cx == cells - 1 || cy == cells - 1;
                    seed = seed * 1664525u + 1013904223u;
                    bool black = border || (seed >> 28) % 2 == 0 || (cx == 1 && cy == 1);
                    var c = black ? new Color32(18, 18, 18, 255) : new Color32(236, 236, 230, 255);
                    for (int y = 0; y < px; y++) for (int x = 0; x < px; x++) pixels[(cy * px + y) * cells * px + cx * px + x] = c;
                }
            tex.SetPixels32(pixels); tex.Apply(false, true);
            var m = Tinted("EchoMarker204", Color.white, Color.black);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .1f);
            return m;
        }

        void OnEvidence(string fact) => Refresh();

        void Refresh()
        {
            if (run == null) return;
            bool power = run.Has("power_restored"), keypad = run.Has("keypad_solved"), device = run.Has("device_restored");
            bool fusesIn = run.Has("fuse_01") && run.Has("fuse_02");
            if (fuseLamp) fuseLamp.sharedMaterial = power ? green : fusesIn ? amber : red;
            if (generatorLamp) generatorLamp.sharedMaterial = power ? green : amber;
            if (keypadLamp) keypadLamp.sharedMaterial = keypad ? green : power ? amber : red;
            if (echoLamp) echoLamp.sharedMaterial = device ? green : amber;
            if (echoScreen)
                echoScreen.text = device ? "ECHO · ĐÃ KHÔI PHỤC" :
                    !power ? "ECHO · MẤT NGUỒN" :
                    run.Mode == RecoveryMode.PCScanner ? "ECHO SCANNER\nGHÉP ĐIỆN THOẠI (AR)" :
                    run.Mode == RecoveryMode.AndroidTechnology ? "ECHO · CHỜ CAMERA AR" : "ECHO · BÀN SỬA PC";
        }

        void OnDestroy()
        {
            if (run != null) { run.Evidence -= OnEvidence; run.Changed -= Refresh; }
            foreach (var m in owned) if (m != null) { var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null; if (t != null && t.name == "EchoMarker204") Destroy(t); Destroy(m); }
            if (root) Destroy(root.gameObject);
        }
    }
}
