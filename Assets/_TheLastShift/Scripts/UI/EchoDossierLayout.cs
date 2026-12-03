using UnityEngine;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    // Geometry and typography only. Existing views still own their input and events.
    public static class EchoDossierLayout
    {
        public static readonly Color Paper = new Color32(20, 29, 27, 250);
        public static readonly Color Deep = new Color32(13, 18, 18, 255);
        public static readonly Color Field = new Color32(35, 48, 43, 255);
        public static readonly Color Muted = new Color32(162, 184, 174, 255);
        public static readonly Color Rule = new Color32(108, 145, 126, 170);
        public static readonly Color Rust = new Color32(218, 132, 118, 255);

        public static void Place(RectTransform r, float width, float height, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(width, height);
            r.anchoredPosition = new Vector2(x, y);
        }

        public static void Anchor(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 offset)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.sizeDelta = size;
            r.anchoredPosition = offset;
        }

        public static RectTransform Rect(Transform parent, string name, float width, float height, float x, float y)
        {
            var existing = parent.Find(name) as RectTransform;
            var rect = existing != null ? existing : new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (existing == null) rect.SetParent(parent, false);
            Place(rect, width, height, x, y);
            return rect;
        }

        public static Text Label(Transform parent, Font font, string name, string content, int size,
            float width, float height, float x, float y, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rect = Rect(parent, name, width, height, x, y);
            var label = rect.GetComponent<Text>();
            if (label == null) label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = content;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            return label;
        }

        public static Image Block(Transform parent, string name, Color color,
            float width, float height, float x, float y, bool behind = false)
        {
            var rect = Rect(parent, name, width, height, x, y);
            var image = rect.GetComponent<Image>();
            if (image == null) image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (behind) rect.SetAsFirstSibling();
            return image;
        }

        public static void Header(RectTransform panel, Font font, string record, float width, float y, Color color)
        {
            Label(panel, font, "D9_RecordHeader", record, 19, width - 96, 34, 0, y, color);
            Block(panel, "D9_RecordRule", Rule, width - 96, 2, 0, y - 24);
            Block(panel, "D9_RecordTab", color, 72, 4, -width * .5f + 84, y - 24);
        }

        public static void Action(Button button, float width, float height, float x, float y,
            bool primary = false, string index = null)
        {
            var rect = (RectTransform)button.transform;
            Place(rect, width, height, x, y);
            EchoUIStyle.Button(button, primary);
            var colors = button.colors;
            colors.normalColor = primary ? new Color32(57, 84, 69, 255) : new Color32(38, 50, 46, 255);
            colors.highlightedColor = new Color32(83, 111, 94, 255);
            colors.selectedColor = new Color32(69, 100, 84, 255);
            colors.pressedColor = new Color32(32, 57, 47, 255);
            colors.disabledColor = new Color32(49, 55, 53, 170);
            button.transition = Selectable.Transition.ColorTint;
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>(true);
            if (label == null) return;
            Place(label.rectTransform, width - (index == null ? 32 : 124), height, index == null ? 0 : 8, 0);
            label.alignment = index == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.fontStyle = primary ? FontStyle.Bold : FontStyle.Normal;
            label.fontSize = height < 62 ? 22 : 26;
            if (index == null) return;
            Label(rect, label.font, "D9_ActionIndex", index, 18, 40, height, -width * .5f + 32, 0, EchoUIStyle.Accent);
            Label(rect, label.font, "D9_ActionMarker", "›", 26, 26, height, width * .5f - 28, 0, EchoUIStyle.Ink);
            Block(rect, "D9_ActionEdge", primary ? EchoUIStyle.Accent : Rule, primary ? 5 : 2, height - 10, -width * .5f + 4, 0);
        }

        public static void LinkVertical(params Selectable[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var nav = items[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnUp = i == 0 ? items[items.Length - 1] : items[i - 1];
                nav.selectOnDown = i == items.Length - 1 ? items[0] : items[i + 1];
                items[i].navigation = nav;
            }
        }
    }
}
