using UnityEngine;
using UnityEngine.UI;

namespace TheLastShift.UI
{
    [DisallowMultipleComponent]
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text label;
        public bool IsVisible => panel != null && panel.activeInHierarchy;
        public string DisplayedText => label != null ? label.text : string.Empty;

        private void Awake() => Hide();
        public void Show(string prompt)
        {
            if (panel == null || label == null || string.IsNullOrWhiteSpace(prompt))
            {
                Hide();
                return;
            }
            string text = "<color=#AFD3B8>[E]</color> " + prompt;
            if (label.text != text) label.text = text;
            if (!panel.activeSelf) panel.SetActive(true);
        }
        public void Hide()
        {
            if (panel != null && panel.activeSelf) panel.SetActive(false);
        }
        private void OnDisable() => Hide();
    }
}
