using UnityEngine;
using TheLastShift.Inventory;

namespace TheLastShift.Inspect
{
    public enum DocumentType { Notice, Research, PatientRecord, Photograph }
    [CreateAssetMenu(menuName = "The Last Shift/Document Definition")]
    public sealed class DocumentDefinition : ScriptableObject
    {
        [SerializeField] private string documentId;
        [SerializeField] private string title;
        [SerializeField, TextArea(8, 30)] private string body;
        [SerializeField] private DocumentType documentType;
        [SerializeField] private Sprite illustration;
        [SerializeField] private ItemDefinition relatedItem;
        public string Id => documentId;
        public string Title => title;
        public string Body => body;
        public DocumentType Type => documentType;
        public Sprite Illustration => illustration;
        public ItemDefinition RelatedItem => relatedItem;
        public bool IsValid => !string.IsNullOrWhiteSpace(documentId) &&
            !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(body);
    }
}
