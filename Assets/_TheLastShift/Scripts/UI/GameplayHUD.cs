using UnityEngine;
using UnityEngine.UI;
using TheLastShift.Inventory;

namespace TheLastShift.UI
{
    public sealed class GameplayHUD : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameObject gameplayGraphics;
        [SerializeField] private GameObject notificationPanel;
        [SerializeField] private Text notificationText;
        private float notificationUntil;
        private Text objective;
        // Lớp chỉ hiện khi đang chơi; UIStateManager ẩn nó khi mở overlay. Bản đồ mini gắn vào đây.
        public Transform GameplayLayer => gameplayGraphics != null ? gameplayGraphics.transform : null;
        public Font Font => notificationText != null ? notificationText.font : null;
        public void ShowObjective(string message)
        {
            if (!gameplayGraphics || !notificationText) return;
            if (!objective)
            {
                var label = new GameObject("MissionObjective", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(gameplayGraphics.transform, false);
                objective = label.GetComponent<Text>();
                objective.font = notificationText.font;
                objective.fontSize = 19;
                objective.color = notificationText.color;
                objective.raycastTarget = false;
                objective.alignment = TextAnchor.UpperLeft;
                var rect = objective.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(24, -68);
                rect.sizeDelta = new Vector2(490, 82);
            }
            objective.text = message;
        }
        private void OnEnable() { if (inventory != null) inventory.ItemAdded += OnItemAdded; }
        private void OnDisable() { if (inventory != null) inventory.ItemAdded -= OnItemAdded; }
        private void OnItemAdded(ItemDefinition item)
        {
            if (notificationPanel == null || notificationText == null || item == null) return;
            ShowNotification("ĐÃ THU THẬP  /  " + item.DisplayName);
        }
        public string LastNotification => notificationText != null ? notificationText.text : string.Empty;
        public void ShowNotification(string message, float duration = 3f)
        {
            if (notificationPanel == null || notificationText == null || string.IsNullOrWhiteSpace(message)) return;
            notificationText.text = message;
            notificationPanel.SetActive(true);
            notificationUntil = Time.unscaledTime + Mathf.Max(.1f, duration);
        }
        private void Update()
        {
            if (notificationPanel != null && notificationPanel.activeSelf && Time.unscaledTime >= notificationUntil)
                notificationPanel.SetActive(false);
        }
        public void SetGameplayVisible(bool visible)
        {
            if (gameplayGraphics != null) gameplayGraphics.SetActive(visible);
        }
    }
}
