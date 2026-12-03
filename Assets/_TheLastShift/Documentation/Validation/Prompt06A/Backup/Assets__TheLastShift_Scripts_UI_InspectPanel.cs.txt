using UnityEngine;
using UnityEngine.UI;
using TheLastShift.Inspect;

namespace TheLastShift.UI
{
    public sealed class InspectPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Text title;
        [SerializeField] private Text body;
        [SerializeField] private Text documentIdentifier;
        [SerializeField] private GameObject confidentialLabel;
        [SerializeField] private Image illustration;
        [SerializeField] private GameObject photographPlaceholder;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform bodyViewport;
        public Button CloseButton => closeButton;
        public bool IsVisible => root != null && root.activeSelf;
        public string DisplayedTitle => title != null ? title.text : "";
        public string DisplayedBody => body != null ? body.text : "";
        public DocumentDefinition CurrentDocument { get; private set; }
        public void Show(DocumentDefinition document)
        {
            if (document == null || !document.IsValid) return;
            CurrentDocument = document;
            title.text = document.Title;
            body.text = document.Body;
            documentIdentifier.text = "AN BÌNH  /  " + document.Id.ToUpperInvariant();
            confidentialLabel.SetActive(document.Type != DocumentType.Notice);
            bool hasImage = document.Illustration != null;
            illustration.sprite = document.Illustration;
            illustration.gameObject.SetActive(hasImage);
            photographPlaceholder.SetActive(document.Type == DocumentType.Photograph && !hasImage);
            if (bodyViewport != null) bodyViewport.anchorMax = new Vector2(document.Type == DocumentType.Photograph ? .64f : .94f, .76f);
            root.SetActive(true);
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
        public void Hide() { if (root != null) root.SetActive(false); CurrentDocument = null; }
    }
}
