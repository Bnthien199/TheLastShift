using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    internal static class EchoHospitalDossier
    {
        private static RectTransform Find(Transform root, string name)
        {
            return root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == name);
        }

        private static void Text(Transform root, string name, int size, float w, float h, float x, float y,
            FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft, string content = null)
        {
            var rect = Find(root, name);
            if (rect == null || !rect.TryGetComponent<Text>(out var label)) return;
            EchoDossierLayout.Place(rect, w, h, x, y);
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = align;
            if (content != null) label.text = content;
        }

        private static void Tint(RectTransform rect, Color color)
        {
            if (rect != null && rect.TryGetComponent<Image>(out var image)) image.color = color;
        }

        public static void Apply(Transform root, Font font)
        {
            if (font == null) return;
            Hud(root, font);
            Inventory(root, font);
            Inspect(root);
            GameOver(root, font);
        }

        private static void Hud(Transform root, Font font)
        {
            var canvas = Find(root, "GameplayCanvas");
            var prompt = Find(root, "InteractionPrompt");
            if (canvas == null || prompt == null) return;
            EchoDossierLayout.Anchor(prompt, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(620, 105), new Vector2(0, 122));
            Tint(prompt, new Color32(15, 23, 21, 242));
            EchoDossierLayout.Label(prompt, font, "D9_InteractionHeading", "TƯƠNG TÁC   /   CA TRỰC", 21, 556, 31, 0, 28, EchoUIStyle.Accent);
            EchoDossierLayout.Block(prompt, "D9_InteractionRule", EchoDossierLayout.Rule, 556, 1, 0, 10);
            Text(prompt, "PromptText", 30, 556, 52, 0, -19, FontStyle.Bold);
            var message = Find(root, "PickupNotification");
            if (message != null)
            {
                EchoDossierLayout.Anchor(message, Vector2.zero, Vector2.zero, new Vector2(550, 69), new Vector2(50, 103));
                Tint(message, new Color32(22, 35, 30, 239));
                EchoDossierLayout.Block(message, "D9_MessageRail", EchoUIStyle.Accent, 4, 56, -269, 0);
                var label = message.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    EchoDossierLayout.Place(label.rectTransform, 498, 61, 6, 0);
                    label.fontSize = 26;
                    label.alignment = TextAnchor.MiddleLeft;
                }
            }

            var shortcut = EchoDossierLayout.Label(canvas, font, "D9_InventoryShortcut", "TAB   /   TÚI ĐỒ", 26, 260, 48, 0, 0, EchoUIStyle.Ink);
            EchoDossierLayout.Anchor(shortcut.rectTransform, Vector2.zero, new Vector2(0,.5f), new Vector2(260,48), new Vector2(50,44));
            AddHudTextShadow(shortcut);
            var shortcutRule = EchoDossierLayout.Block(canvas, "D9_InventoryRule", EchoDossierLayout.Rule, 32, 2, 0, 0);
            EchoDossierLayout.Anchor(shortcutRule.rectTransform, Vector2.zero, new Vector2(0,.5f), new Vector2(32,2), new Vector2(50,71));

            var warning = Find(root, "ChaseWarning");
            if (warning == null) return;
            var oldPlate = warning.Find("D3_ChasePlate");
            if (oldPlate != null) oldPlate.gameObject.SetActive(false);
            EchoDossierLayout.Anchor(warning, new Vector2(.5f,1), new Vector2(.5f,1),
                new Vector2(560,54), new Vector2(0,-32));
            Tint(warning, new Color32(43, 23, 22, 247));
            EchoDossierLayout.Block(warning, "D9_AlertRule", EchoDossierLayout.Rust, 560, 3, 0, 26);
            Text(warning, "ChaseWarningText", 27, 510, 50, 7, 0, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        internal static void AddHudTextShadow(Text label)
        {
            var shadow = label.GetComponent<Shadow>();
            if (shadow == null) shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(0, 0, 0, 242);
            shadow.effectDistance = new Vector2(2, -2);
        }

        private static void Inventory(Transform root, Font font)
        {
            var panel = Find(root, "InventoryPanel");
            if (panel == null) return;
            EchoDossierLayout.Place(panel, 1480, 860, 0, 0);
            Tint(panel, EchoModernUI.Panel);
            var legacyGradient = panel.GetComponent<EchoPanelGradient>();
            if (legacyGradient != null) legacyGradient.enabled = false;
            Tint(Find(panel.parent, "BackgroundOverlay"), new Color32(4, 6, 10, 210));
            EchoModernUI.HideLegacyFrame(panel);
            Text(panel, "Header", 56, 950, 80, -215, 312, FontStyle.Bold, content: "TÚI ĐỒ");
            Text(panel, "Subtitle", 23, 950, 42, -215, 248, content: "Vật phẩm đã thu thập trong ca trực.");
            Text(panel, "CloseHint", 22, 540, 40, 420, -375, align: TextAnchor.MiddleRight, content: "TAB / ESC    QUAY LẠI");
            Text(panel, "ItemCount", 23, 500, 40, -440, -375);
            EchoModernUI.Action(Find(panel, "CloseButton").GetComponent<Button>(), 170, 60, 605, 313);
            Find(panel, "CloseButton").GetComponentInChildren<Text>(true).text = "ĐÓNG";
            foreach (string name in new[] { "HeaderRule", "DetailsRule" })
            {
                var old = Find(panel, name);
                if (old != null) old.gameObject.SetActive(false);
            }
            EchoDossierLayout.Block(panel, "M15_InventoryAccent", EchoModernUI.Accent, 48, 4, -666, 378);
            EchoDossierLayout.Block(panel, "M15_InventoryDivider", EchoModernUI.Rule, 1, 530, 0, -58);
            EchoDossierLayout.Block(panel, "M15_InventoryFooter", EchoModernUI.Rule, 1380, 1, 0, -341);
            EchoDossierLayout.Block(panel, "M15_DetailCard", EchoModernUI.Background, 650, 530, 350, -52, true);
            EchoDossierLayout.Label(panel, font, "M15_InventoryIndex", "VẬT PHẨM", 21, 650, 32, -350, 190, EchoModernUI.Muted);
            Text(panel, "DetailCategory", 21, 554, 32, 350, 171, content: "ĐANG XEM");
            var iconRect = EchoDossierLayout.Rect(panel, "M15_ItemIcon", 108, 108, 350, 83);
            var icon = iconRect.GetComponent<Image>(); if (icon == null) icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true; icon.raycastTarget = false;
            var symbol = EchoDossierLayout.Label(panel, font, "M15_ItemSymbol", "—", 48, 180, 108, 350, 83, EchoModernUI.Text, TextAnchor.MiddleCenter);
            Text(panel, "DetailName", 42, 554, 104, 350, -39, FontStyle.Bold);
            Text(panel, "DetailDescription", 29, 554, 180, 350, -195, align: TextAnchor.UpperLeft);
            Text(panel, "EmptyState", 22, 650, 32, -350, -319, content: "Chưa thu thập vật phẩm.");
            var controller = root.GetComponentInChildren<InventoryPanel>(true);
            if (controller != null) controller.ConfigurePreview(icon, symbol);
            var grid = Find(panel, "InventoryGrid");
            const float rowWidth = 650, rowHeight = 68, rowGap = 12, gridHeight = 482;
            const float gridX = -350, gridY = -69;
            EchoDossierLayout.Place(grid, rowWidth, gridHeight, gridX, gridY);
            var layout = grid.GetComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; layout.constraintCount = 1;
            layout.childAlignment = TextAnchor.UpperLeft; layout.cellSize = new Vector2(rowWidth, rowHeight);
            layout.spacing = new Vector2(0, rowGap);
            for (int i = 0; i < grid.childCount; i++)
            {
                string index = (i + 1).ToString("00");
                float rowY = gridY + (gridHeight - rowHeight) * .5f - i * (rowHeight + rowGap);
                var empty = EchoDossierLayout.Block(panel, "D10_EmptySlot" + index, new Color32(25, 28, 35, 255), rowWidth, rowHeight, gridX, rowY);
                empty.transform.SetSiblingIndex(grid.GetSiblingIndex());
                EchoDossierLayout.Label(empty.transform, font, "D10_EmptyIndex", index, 20, 44, 64, -293, 0, EchoModernUI.Muted);
                EchoDossierLayout.Label(empty.transform, font, "D10_EmptyMark", "—", 23, 470, 61, 48, 0, EchoModernUI.Muted);
                var slot = (RectTransform)grid.GetChild(i);
                EchoDossierLayout.Label(slot, font, "D9_SlotIndex", index, 20, 44, 64, -293, 0, EchoModernUI.Muted);
                EchoDossierLayout.Block(slot, "D9_SlotRule", EchoModernUI.Rule, 1, 40, -262, 0);
                var slotIcon = Find(slot, "Icon");
                if (slotIcon != null) EchoDossierLayout.Place(slotIcon, 52, 48, -222, 0);
                Text(slot, "Fallback", 24, 72, 56, -222, 0, FontStyle.Bold, TextAnchor.MiddleCenter);
                Text(slot, "ItemName", 27, 470, 61, 48, 0, FontStyle.Bold);
                var outline = slot.GetComponent<Outline>();
                if (outline != null) { outline.effectColor = EchoModernUI.Focus; outline.effectDistance = new Vector2(2, -2); }
                var button = slot.GetComponent<Button>(); var colors = button.colors;
                colors.normalColor = Color.white; colors.highlightedColor = new Color(1.28f, 1.28f, 1.28f, 1);
                colors.selectedColor = new Color(1.55f, 1.45f, 1.45f, 1); colors.pressedColor = new Color(.80f, .80f, .80f, 1);
                colors.colorMultiplier = 1; button.colors = colors; button.transition = Selectable.Transition.ColorTint;
            }
            foreach (var label in panel.GetComponentsInChildren<Text>(true))
                label.color = label.name == "Subtitle" || label.name == "CloseHint" || label.name == "ItemCount" || label.name == "DetailCategory" || label.name == "EmptyState" || label.name.Contains("Index") || label.name == "D10_EmptyMark" ? EchoModernUI.Muted : EchoModernUI.Text;
        }

        private static void Inspect(Transform root)
        {
            var panel = Find(root, "DocumentPanel");
            if (panel == null) return;
            EchoDossierLayout.Place(panel, 1340, 880, 0, 0);
            Tint(panel, new Color32(25,35,31,252));
            Text(panel, "DocumentIdentifier", 23, 880, 40, -164, 391);
            Text(panel, "Confidential", 22, 285, 40, 478, 391, FontStyle.Bold, TextAnchor.MiddleRight);
            Text(panel, "DocumentTitle", 47, 1210, 81, -1, 308, FontStyle.Bold);
            var rule=Find(panel, "TitleRule");
            if(rule!=null)EchoDossierLayout.Place(rule,1180,2,0,240);
            var body = Find(panel, "DocumentContent")?.GetComponent<Text>();
            if (body != null) { body.fontSize=29;body.lineSpacing=1.12f; }
            var close=Find(panel,"CloseButton").GetComponent<Button>();
            EchoDossierLayout.Action(close,322,68,-448,-352,false,"ESC");
            Text(panel,"EscapeHint",22,410,44,402,-352,align:TextAnchor.MiddleRight,content:"ESC  /  ĐÓNG TÀI LIỆU");
        }

        private static void GameOver(Transform root, Font font)
        {
            var panel = Find(root,"GameOverRoot");
            if (panel == null) return;
            EchoDossierLayout.Place(panel, 1350, 570, 0, 0);
            Tint(panel, new Color32(20,26,25,255));
            EchoDossierLayout.Header(panel,font,"AN BÌNH   /   BIÊN BẢN SỰ CỐ",1350,227,EchoDossierLayout.Rust);
            EchoDossierLayout.Block(panel,"D9_TerminalDivider",EchoDossierLayout.Rule,2,355,137,-3);
            EchoDossierLayout.Block(panel,"D9_TerminalActions",EchoDossierLayout.Deep,447,354,386,-4,true);
            EchoDossierLayout.Label(panel,font,"D9_TerminalTag","CA TRỰC   /   BỊ GIÁN ĐOẠN",21,696,35,-278,140,EchoDossierLayout.Rust);
            Text(panel,"GameOverTitle",62,696,90,-278,54,FontStyle.Bold);
            Text(panel,"GameOverBody",30,696,135,-278,-68);
            EchoDossierLayout.Label(panel,font,"D9_TerminalIndex","PHƯƠNG ÁN   /   KHÔI PHỤC",20,386,40,386,120,EchoUIStyle.Accent);
            var retry=Find(panel,"RetryHospital").GetComponent<Button>();
            var menu=Find(panel,"ReturnMainMenu").GetComponent<Button>();
            EchoDossierLayout.Action(retry,386,74,386,42,true,"01");
            EchoDossierLayout.Action(menu,386,74,386,-52,false,"02");
            EchoDossierLayout.LinkVertical(retry,menu);
            EchoDossierLayout.Block(panel,"D9_TerminalFooterRule",EchoDossierLayout.Rule,1250,1,0,-213);
            EchoDossierLayout.Label(panel,font,"D9_TerminalFooter","ECHO–017   /   NHẬT KÝ CA ĐÊM",18,1250,34,0,-247,EchoDossierLayout.Muted);
        }
    }
}
