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
