using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Interactive waste sorting bin (Nabubulok Green, Di-Nabubulok Blue, Recyclable Red, Special Waste Black).
    /// Supports both direct click sorting and drag-and-drop from DraggableTrashCard.
    /// </summary>
    public class SortingBinUI : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Bin Configuration")]
        [SerializeField] private TrashCategory binCategory;

        [Header("UI References")]
        [SerializeField] private UnityEngine.UI.Button binButton;
        [SerializeField] private UnityEngine.UI.Image panelBackground;
        [SerializeField] private UnityEngine.UI.Image binSpriteImage;
        [SerializeField] private UnityEngine.UI.Image highlightBorder;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI sortedCountText;

        public TrashCategory BinCategory => binCategory;

        private Action<TrashCategory, SortingBinUI> onSortRequested;
        private int itemsPlacedHere;
        private Coroutine feedbackRoutine;
        private Color baseBgColor;

        private void Awake()
        {
            if (panelBackground != null) baseBgColor = panelBackground.color;
            if (highlightBorder != null) highlightBorder.enabled = false;

            if (binButton != null)
            {
                binButton.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (binButton != null)
            {
                binButton.onClick.RemoveListener(HandleClicked);
            }
        }

        public void Initialize(Action<TrashCategory, SortingBinUI> sortCallback)
        {
            onSortRequested = sortCallback;
            itemsPlacedHere = 0;
            RefreshCountText();

            if (titleText != null)
            {
                titleText.text = TrashCategoryUtility.GetDisplayName(binCategory).ToUpper();
            }

            if (subtitleText != null)
            {
                subtitleText.text = TrashCategoryUtility.GetBinName(binCategory);
            }
        }

        private void HandleClicked()
        {
            onSortRequested?.Invoke(binCategory, this);
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerDrag == null) return;

            DraggableTrashCard card = eventData.pointerDrag.GetComponent<DraggableTrashCard>();
            if (card != null && card.CurrentItem != null)
            {
                card.ResetToHome();
                if (highlightBorder != null) highlightBorder.enabled = false;
                transform.localScale = Vector3.one;
                onSortRequested?.Invoke(binCategory, this);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (highlightBorder != null) highlightBorder.enabled = true;
            transform.localScale = Vector3.one * 1.04f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (highlightBorder != null) highlightBorder.enabled = false;
            transform.localScale = Vector3.one;
        }

        public void RecordPlacement(bool isCorrect)
        {
            itemsPlacedHere++;
            RefreshCountText();

            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(FlashFeedbackRoutine(isCorrect));
        }

        private void RefreshCountText()
        {
            if (sortedCountText != null)
            {
                sortedCountText.text = $"Sorted: {itemsPlacedHere}";
            }
        }

        private IEnumerator FlashFeedbackRoutine(bool isCorrect)
        {
            Color flashColor = isCorrect
                ? new Color(0.18f, 0.72f, 0.34f, 0.96f)
                : new Color(0.84f, 0.20f, 0.20f, 0.96f);

            if (panelBackground != null) panelBackground.color = flashColor;
            transform.localScale = isCorrect ? Vector3.one * 1.08f : Vector3.one * 0.96f;

            yield return new WaitForSeconds(0.22f);

            if (panelBackground != null) panelBackground.color = baseBgColor;
            transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }
    }
}
