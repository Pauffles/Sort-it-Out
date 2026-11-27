using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Displays the current collected trash item in the Sorting Minigame
    /// and supports drag-and-drop onto any SortingBinUI (while also allowing one-click bin sorting).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class DraggableTrashCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private TextMeshProUGUI itemNameText;
        [SerializeField] private TextMeshProUGUI itemDescriptionText;
        [SerializeField] private Canvas parentCanvas;

        public TrashItemData CurrentItem { get; private set; }
        public bool IsDragging { get; private set; }

        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;
        private Vector2 homeAnchoredPosition;
        private bool homeCaptured;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
            CaptureHomePosition();
        }

        private void CaptureHomePosition()
        {
            if (rectTransform != null && !homeCaptured)
            {
                homeAnchoredPosition = rectTransform.anchoredPosition;
                homeCaptured = true;
            }
        }

        public void SetItem(TrashItemData item)
        {
            CurrentItem = item;
            ResetToHome();

            bool hasItem = item != null;
            gameObject.SetActive(hasItem);
            if (!hasItem) return;

            if (iconImage != null)
            {
                iconImage.enabled = item.icon != null;
                iconImage.sprite = item.icon;
                iconImage.preserveAspect = true;
            }

            if (itemNameText != null)
            {
                itemNameText.text = item.itemName;
            }

            if (itemDescriptionText != null)
            {
                itemDescriptionText.text = string.IsNullOrWhiteSpace(item.description)
                    ? "Drag into the matching bin or click a bin below"
                    : item.description;
            }
        }

        public void ResetToHome()
        {
            IsDragging = false;
            CaptureHomePosition();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = homeAnchoredPosition;
                rectTransform.localScale = Vector3.one;
            }
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.alpha = 1f;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (CurrentItem == null) return;

            CaptureHomePosition();
            IsDragging = true;

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.alpha = 0.92f;
            }

            if (rectTransform != null)
            {
                rectTransform.localScale = Vector3.one * 1.06f;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsDragging || rectTransform == null) return;

            float scaleFactor = parentCanvas != null && parentCanvas.scaleFactor > 0.001f
                ? parentCanvas.scaleFactor
                : 1f;
            rectTransform.anchoredPosition += eventData.delta / scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            ResetToHome();
        }
    }
}
