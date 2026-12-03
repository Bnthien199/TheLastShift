using UnityEngine;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    // Presentation only; views retain ownership of input and game state.
    public static class EchoModernUI
    {
        public static readonly Color Background = new Color32(11, 13, 17, 255);
        public static readonly Color Panel = new Color32(20, 23, 29, 253);
        public static readonly Color Surface = new Color32(31, 35, 43, 255);
        public static readonly Color Text = new Color32(241, 239, 235, 255);
        public static readonly Color Muted = new Color32(172, 178, 188, 255);
        public static readonly Color Rule = new Color32(73, 79, 90, 180);
        public static readonly Color Accent = new Color32(190, 62, 72, 255);
        public static readonly Color Focus = new Color32(239, 148, 152, 255);
        public static readonly Color Selection = new Color32(77, 37, 44, 255);

        public static void Action(Button button, float width, float height, float x, float y, bool primary = false)
        {
            EchoDossierLayout.Place((RectTransform)button.transform, width, height, x, y);
            var image = button.targetGraphic as Image;
            if (image != null) image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = primary ? Accent : Surface;
            colors.highlightedColor = primary ? new Color32(218, 81, 91, 255) : new Color32(58, 63, 74, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary ? new Color32(139, 39, 48, 255) : new Color32(76, 45, 53, 255);
            colors.disabledColor = new Color32(45, 47, 54, 180);
            colors.fadeDuration = .12f;
            colors.colorMultiplier = 1;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                if (label.name.StartsWith("D9_")) { label.gameObject.SetActive(false); continue; }
                EchoDossierLayout.Place(label.rectTransform, width - 64, height, 0, 0);
                label.color = Text;
                label.fontSize = 26;
                label.fontStyle = primary ? FontStyle.Bold : FontStyle.Normal;
                label.alignment = TextAnchor.MiddleLeft;
                label.raycastTarget = false;
            }
            foreach (Transform child in button.transform)
                if (child.name.StartsWith("D9_Action")) child.gameObject.SetActive(false);
        }

        public static void HideLegacyFrame(Transform root)
        {
            foreach (Transform child in root)
                if (child.name == "D3_FrameTop" || child.name == "D3_FrameBottom") child.gameObject.SetActive(false);
        }
    }
}
