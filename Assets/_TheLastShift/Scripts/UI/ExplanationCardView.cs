using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastShift.Progression;

namespace TheLastShift.UI
{
    // Hiện thẻ giải thích kiến thức sau khi giải xong câu đố. Thẻ chờ người chơi quay lại màn chơi,
    // tạm dừng game để đọc, đóng bằng nút, Enter, Space hoặc Esc.
    public sealed class ExplanationCardView : MonoBehaviour
    {
        public const float RevealDelay = 1.2f;
        // Test tự động tắt việc tự bật thẻ để kịch bản chơi nhanh không bị tạm dừng giữa chừng.
        public static bool AutoShow { get; set; } = true;
        private static readonly string Highlight = "#AFD3B8";
        private GameProgressionManager core;
        private UIStateManager ui;
        private SmartHintView hints;
        private RectTransform shield;
        private Text header, title, body, counter, buttonLabel;
        private Button next;
        private Font font;
        private float readyAt = -1;
        private bool pausedByCard;
        private System.Func<bool> previousCloseHint;
        public ExplanationQueue Queue { get; } = new ExplanationQueue();
        public bool IsOpen => shield != null && shield.gameObject.activeSelf;
        public ExplanationCard Displayed { get; private set; }

        internal void Initialize(GameProgressionManager owner, UIStateManager state, Transform overlay, SmartHintView hintView)
        {
            core = owner; ui = state; hints = hintView;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build(overlay);
            core.Missions.Evidence += OnEvidence;
            previousCloseHint = ui.CloseHint;
            ui.CloseHint = () => Dismiss() || (previousCloseHint != null && previousCloseHint());
        }

        private void Build(Transform overlay)
        {
            shield = EchoDossierLayout.Rect(overlay, "ExplanationCards", 1, 1, 0, 0);
            shield.anchorMin = Vector2.zero; shield.anchorMax = Vector2.one;
            shield.offsetMin = shield.offsetMax = Vector2.zero;
            var shade = shield.gameObject.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, .93f);   // che menu tạm dừng bên dưới và chặn click xuống nó

            const float W = 940, H = 600;
            var card = EchoDossierLayout.Block(shield, "ExplanationCard", EchoDossierLayout.Paper, W, H, 0, 0).rectTransform;
            EchoUIStyle.Frame(card);
            EchoDossierLayout.Block(card, "Tab", EchoUIStyle.Accent, 6, 76, -W * .5f + 40, H * .5f - 72);
            header = EchoDossierLayout.Label(card, font, "Header", "", 18, W - 120, 30, 10, H * .5f - 46, EchoDossierLayout.Muted);
            title = EchoDossierLayout.Label(card, font, "Title", "", 32, W - 120, 46, 10, H * .5f - 86, EchoUIStyle.Ink);
            title.fontStyle = FontStyle.Bold;
            EchoDossierLayout.Block(card, "Rule", EchoDossierLayout.Rule, W - 80, 2, 0, H * .5f - 122);
            body = EchoDossierLayout.Label(card, font, "Body", "", 21, W - 96, 370, 0, -14, EchoUIStyle.Ink, TextAnchor.UpperLeft);
            body.supportRichText = true;
            body.lineSpacing = 1.12f;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            counter = EchoDossierLayout.Label(card, font, "Counter", "", 18, 320, 40, -W * .5f + 208, -H * .5f + 44, EchoDossierLayout.Muted);

            var image = EchoDossierLayout.Block(card, "Next", Color.white, 260, 54, W * .5f - 172, -H * .5f + 46);
            image.raycastTarget = true;
            next = image.gameObject.AddComponent<Button>();
            next.targetGraphic = image;
            buttonLabel = EchoDossierLayout.Label(image.transform, font, "Text", "", 21, 248, 50, 0, 0, EchoUIStyle.Ink, TextAnchor.MiddleCenter);
            EchoUIStyle.Button(next, true);
            next.onClick.AddListener(() => Dismiss());
            shield.gameObject.SetActive(false);
        }

        private void OnEvidence(string fact)
        {
            if (Queue.Offer(fact) && !IsOpen) readyAt = -1;
        }

        private bool CanShow => ui != null && ui.State == UIState.Gameplay && !(hints != null && (hints.IsOpen || hints.JournalOpen));

        private void Update()
        {
            if (IsOpen)
            {
                var keyboard = Keyboard.current;
                bool selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == next.gameObject;
                // Khi nút đang được chọn, EventSystem tự xử lý Enter/Space; tránh đóng hai thẻ một lúc.
                if (keyboard != null && !selected && (keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) Dismiss();
                return;
            }
            if (!AutoShow || Queue.Count == 0 || !CanShow) { readyAt = -1; return; }
            if (readyAt < 0) { readyAt = Time.unscaledTime + RevealDelay; return; }
            if (Time.unscaledTime >= readyAt) Show();
        }

        public bool Show()
        {
            if (IsOpen || Queue.Count == 0 || !CanShow) return false;
            pausedByCard = ui.TryPause();
            shield.SetAsLastSibling();
            shield.gameObject.SetActive(true);
            Render();
            return true;
        }

        private void Render()
        {
            Queue.MarkShowing();
            var card = Displayed = Queue.Current;
            header.text = "GIẢI THÍCH KIẾN THỨC  ·  " + card.Criterion;
            title.text = card.Title;
            body.text = Section("BẠN VỪA LÀM", card.WhatYouDid) + "\n\n" +
                        Section("KIẾN THỨC", card.Concept) + "\n\n" +
                        Section("ỨNG DỤNG THỰC TẾ", card.RealWorld);
            bool more = Queue.Count > 1;
            counter.text = more ? "Còn " + (Queue.Count - 1) + " thẻ nữa" : "";
            buttonLabel.text = more ? "Tiếp theo  [Enter]" : "Đã hiểu  [Enter]";
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(next.gameObject);
        }

        private static string Section(string label, string text) =>
            "<color=" + Highlight + "><b>" + label + "</b></color>\n" + text;

        // Đóng thẻ đang hiện; nếu còn thẻ thì chuyển sang thẻ kế tiếp.
        public bool Dismiss()
        {
            if (!IsOpen) return false;
            if (Queue.Advance() != null) { Render(); return true; }
            Displayed = null;
            shield.gameObject.SetActive(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            bool resume = pausedByCard; pausedByCard = false;
            if (resume && ui.State == UIState.Paused) ui.Resume();
            readyAt = -1;
            return true;
        }

        private void OnDestroy()
        {
            if (core != null && core.Missions != null) core.Missions.Evidence -= OnEvidence;
            if (ui != null) ui.CloseHint = previousCloseHint;
            if (shield) Destroy(shield.gameObject);
        }
    }
}
