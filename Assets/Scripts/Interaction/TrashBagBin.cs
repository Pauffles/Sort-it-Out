using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Reusable Plastic Black Trash Bin Prefab component.
    /// - Automatically flips its hinged lid OPEN whenever the player approaches within lidOpenRadius,
    ///   and closes smoothly when the player walks away.
    /// - Pressing Interact (default E) near the bin also pops/holds the lid open and deposits
    ///   all carried trash from TrashInventoryManager into this bin.
    /// - Visually updates sprites for both Closed & Open states across Empty / Mid / Full fill levels.
    /// </summary>
    public class TrashBagBin : MonoBehaviour
    {
        [Header("Interaction & Auto-Lid Settings")]
        [SerializeField] private bool useGlobalInteractKey = true;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private float interactRadius = 2.6f;
        [Tooltip("Distance at which the plastic black bin lid automatically opens as the player walks closer.")]
        [SerializeField] private float lidOpenRadius = 3.5f;

        [Header("Stored Trash In This Bin (Runtime Inspector View)")]
        [SerializeField] private List<TrashItemData> storedTrashInBin = new List<TrashItemData>();

        [Header("Closed Lid Visuals")]
        [SerializeField] private SpriteRenderer binRenderer;
        [SerializeField] private Sprite emptySprite;
        [SerializeField] private Sprite halfFullSprite;
        [SerializeField] private Sprite fullSprite;

        [Header("Open Lid Visuals (Auto-Open on Approach & Keybind E)")]
        [SerializeField] private Sprite emptyOpenSprite;
        [SerializeField] private Sprite halfFullOpenSprite;
        [SerializeField] private Sprite fullOpenSprite;

        [SerializeField] private int fullSpriteThreshold = 4;
        [SerializeField] private GameObject promptObject;
        [SerializeField] private TextMeshPro storedCountBadge;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip throwInBinSfx;
        [SerializeField] private AudioClip lidOpenSfx;
        [SerializeField] private AudioClip lidCloseSfx;

        public KeyCode InteractKey => useGlobalInteractKey ? GameSettingsManager.InteractKey : interactKey;
        public IReadOnlyList<TrashItemData> StoredTrashInBin => storedTrashInBin;
        public int StoredCount => storedTrashInBin.Count;
        public bool IsLidOpen => isLidOpen;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private bool playerInRange;
        private bool playerNearLid;
        private bool isLidOpen;
        private float forceLidOpenUntil;
        private Coroutine bounceRoutine;
        private Vector3 baseVisualScale = Vector3.one;

        private void Awake()
        {
            if (binRenderer != null) baseVisualScale = binRenderer.transform.localScale;
            if (promptObject != null) promptObject.SetActive(false);
            isLidOpen = false;
            RefreshVisuals();
        }

        private void Update()
        {
            UpdatePlayerProximity();

            bool uiBlocking = StorageChestUI.IsAnyChestOpen || PauseMenuController.IsPaused;
            TrashInventoryManager inv = TrashInventoryManager.Instance;
            bool hasCarriedTrash = inv != null && inv.CarriedCount > 0;
            bool canThrowIn = playerInRange && hasCarriedTrash && !uiBlocking;
            bool canPressInteract = playerInRange && !uiBlocking;

            // Automatically open lid when the player gets closer OR right after pressing Interact [E]
            bool desiredLidOpen = (playerNearLid && !uiBlocking) || (Time.time < forceLidOpenUntil && !uiBlocking);
            if (desiredLidOpen != isLidOpen)
            {
                SetLidOpenState(desiredLidOpen, true);
            }

            if (promptObject != null && promptObject.activeSelf != canThrowIn)
            {
                promptObject.SetActive(canThrowIn);
            }

            if (canPressInteract && Input.GetKeyDown(InteractKey))
            {
                // Keybind E always flips/holds the lid open and deposits any carried trash
                forceLidOpenUntil = Time.time + 0.65f;
                if (!isLidOpen)
                {
                    SetLidOpenState(true, true);
                }
                else
                {
                    PlayBounce();
                }

                if (hasCarriedTrash)
                {
                    ThrowCarriedTrashIntoBin();
                }
                else
                {
                    GameAudioManager.PlaySfx(lidOpenSfx, GameAudioManager.SoundId.BinLidOpen, 0.72f);
                }
            }
        }

        public void SetLidOpenState(bool open, bool playSound)
        {
            isLidOpen = open;
            RefreshVisuals();
            PlayBounce();

            if (playSound)
            {
                if (open)
                {
                    GameAudioManager.PlaySfx(lidOpenSfx, GameAudioManager.SoundId.BinLidOpen, 0.72f);
                }
                else
                {
                    GameAudioManager.PlaySfx(lidCloseSfx, GameAudioManager.SoundId.BinLidClose, 0.65f);
                }
            }
        }

        public void ThrowCarriedTrashIntoBin()
        {
            TrashInventoryManager inv = TrashInventoryManager.EnsureInstance();
            List<TrashItemData> depositedItems = inv.DepositCarriedTrashAndReturnItems();
            if (depositedItems == null || depositedItems.Count == 0) return;

            storedTrashInBin.AddRange(depositedItems);
            forceLidOpenUntil = Time.time + 0.65f;
            isLidOpen = true;
            RefreshVisuals();

            GameAudioManager.PlaySfx(throwInBinSfx, GameAudioManager.SoundId.ThrowInBin, 0.95f);
            PlayBounce();
        }

        private void RefreshVisuals()
        {
            int count = storedTrashInBin.Count;

            if (binRenderer != null)
            {
                Sprite target = null;
                if (isLidOpen)
                {
                    if (count >= fullSpriteThreshold && fullOpenSprite != null) target = fullOpenSprite;
                    else if (count >= 1 && halfFullOpenSprite != null) target = halfFullOpenSprite;
                    else if (emptyOpenSprite != null) target = emptyOpenSprite;
                }

                // Fallback to closed sprites if open sprites are not assigned
                if (target == null)
                {
                    if (count >= fullSpriteThreshold && fullSprite != null) target = fullSprite;
                    else if (count >= 1 && halfFullSprite != null) target = halfFullSprite;
                    else if (emptySprite != null) target = emptySprite;
                }

                if (target != null) binRenderer.sprite = target;
            }

            if (storedCountBadge != null)
            {
                storedCountBadge.text = count > 0 ? $"Bin: {count}" : "Trash Bin";
            }
        }

        private void PlayBounce()
        {
            if (binRenderer == null || !gameObject.activeInHierarchy) return;
            if (bounceRoutine != null) StopCoroutine(bounceRoutine);
            bounceRoutine = StartCoroutine(PlayBounceAnimation());
        }

        private IEnumerator PlayBounceAnimation()
        {
            Transform target = binRenderer.transform;
            target.localScale = new Vector3(baseVisualScale.x * 1.12f, baseVisualScale.y * 0.90f, baseVisualScale.z);
            yield return new WaitForSeconds(0.07f);
            target.localScale = new Vector3(baseVisualScale.x * 0.96f, baseVisualScale.y * 1.09f, baseVisualScale.z);
            yield return new WaitForSeconds(0.07f);
            target.localScale = baseVisualScale;
            bounceRoutine = null;
        }

        private void UpdatePlayerProximity()
        {
            if (playerTransform == null)
            {
                playerTransform = PlayerDetectorUtility.FindPlayerTransform();
                if (playerTransform != null)
                {
                    playerCollider = playerTransform.GetComponentInChildren<Collider2D>();
                }
            }

            if (playerTransform == null)
            {
                playerInRange = false;
                playerNearLid = false;
                return;
            }

            Vector2 playerPos = playerCollider != null
                ? (Vector2)playerCollider.bounds.center
                : (Vector2)playerTransform.position;

            float dist = Vector2.Distance(transform.position, playerPos);
            playerInRange = dist <= interactRadius;
            playerNearLid = dist <= Mathf.Max(lidOpenRadius, interactRadius);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.24f, 0.88f, 0.44f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);

            Gizmos.color = new Color(0.35f, 0.72f, 1f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(lidOpenRadius, interactRadius));
        }
    }
}
