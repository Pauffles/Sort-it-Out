using System.Collections.Generic;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Reusable Storage Chest object that opens a Minecraft-style Chest UI when the player
    /// presses the interact key nearby. Populate storedTrash directly in the Inspector.
    /// Players can only take items out (one-way transfer into TrashInventoryManager).
    /// </summary>
    public class StorageChestInteractable : MonoBehaviour
    {
        [Header("Storage Settings")]
        [SerializeField] private string storageTitle = "Storage Chest";
        [Tooltip("When enabled, uses the global Interact keybind from Settings (defaults to E).")]
        [SerializeField] private bool useGlobalInteractKey = true;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private float interactRadius = 2.15f;

        [Header("Stored Trash (Drag TrashItemData Here)")]
        [Tooltip("Drag and drop TrashItemData ScriptableObjects here to populate this chest.")]
        [SerializeField] private List<TrashItemData> storedTrash = new List<TrashItemData>();

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer chestRenderer;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private GameObject promptObject;
        [Tooltip("Optional subtle glint/sparkle child that stays visible only while this prop still contains uncollected trash.")]
        [SerializeField] private GameObject hasTrashIndicator;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip openSfx;
        [SerializeField] private AudioClip takeItemSfx;

        public string StorageTitle => storageTitle;
        public KeyCode InteractKey => useGlobalInteractKey ? GameSettingsManager.InteractKey : interactKey;
        public IReadOnlyList<TrashItemData> StoredTrash => storedTrash;
        public bool IsOpen { get; private set; }

        private static readonly List<StorageChestInteractable> ActiveStorages = new List<StorageChestInteractable>();
        private static int lastEvaluatedFrame = -1;
        private static StorageChestInteractable closestInteractable;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private Collider2D propCollider;
        private bool playerInRange;
        private bool hiddenInDarkness;
        private float glintPhase;

        private void Awake()
        {
            propCollider = GetComponent<Collider2D>();
            glintPhase = Random.Range(0f, Mathf.PI * 2f);
            if (promptObject != null) promptObject.SetActive(false);
            UpdateChestSprite(false);
            UpdateTrashIndicator(true);
        }

        private void OnEnable()
        {
            if (!ActiveStorages.Contains(this))
            {
                ActiveStorages.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveStorages.Remove(this);
            if (closestInteractable == this) closestInteractable = null;
        }

        private void Update()
        {
            UpdateTrashIndicator(false);
            UpdatePlayerProximity();

            if (IsOpen)
            {
                if (promptObject != null && promptObject.activeSelf) promptObject.SetActive(false);

                // Auto-close if the player walks away from the chest
                if (!playerInRange && StorageChestUI.Instance != null && StorageChestUI.Instance.ActiveChest == this)
                {
                    StorageChestUI.Instance.Close();
                }
                return;
            }

            // Pick ONLY ONE closest storage prop across the entire scene per frame so adjacent cabinets never show duplicate [E] prompts
            EvaluateClosestInteractableOncePerFrame();

            bool isSingleClosest = (closestInteractable == this);
            bool showPrompt = isSingleClosest && playerInRange && !StorageChestUI.IsAnyChestOpen && !PauseMenuController.IsPaused;
            if (promptObject != null && promptObject.activeSelf != showPrompt)
            {
                promptObject.SetActive(showPrompt);
            }

            if (showPrompt && Input.GetKeyDown(InteractKey))
            {
                OpenStorage();
            }
        }

        private static void EvaluateClosestInteractableOncePerFrame()
        {
            if (lastEvaluatedFrame == Time.frameCount) return;
            lastEvaluatedFrame = Time.frameCount;
            closestInteractable = null;

            Transform player = PlayerDetectorUtility.FindPlayerTransform();
            if (player == null) return;

            Collider2D pCol = player.GetComponentInChildren<Collider2D>();
            Vector2 playerPos = pCol != null ? (Vector2)pCol.bounds.center : (Vector2)player.position;

            float bestScore = float.MaxValue;
            for (int i = ActiveStorages.Count - 1; i >= 0; i--)
            {
                StorageChestInteractable s = ActiveStorages[i];
                if (s == null)
                {
                    ActiveStorages.RemoveAt(i);
                    continue;
                }
                if (!s.isActiveAndEnabled || !s.gameObject.activeInHierarchy) continue;

                Vector2 origin = s.propCollider != null
                    ? s.propCollider.ClosestPoint(playerPos)
                    : (Vector2)s.transform.position;

                float dist = Vector2.Distance(origin, playerPos);
                if (dist > s.interactRadius) continue;

                // Small preference (-0.25f) for a cabinet that still contains uncollected trash when two cabinets are nearly tied
                float score = dist - (s.GetRemainingItemCount() > 0 ? 0.25f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    closestInteractable = s;
                }
            }
        }

        public void SetHiddenInDarkness(bool hidden)
        {
            if (hiddenInDarkness == hidden) return;
            hiddenInDarkness = hidden;
            UpdateTrashIndicator(true);
        }

        private void UpdateTrashIndicator(bool immediate)
        {
            if (hasTrashIndicator == null) return;
            bool showGlint = !hiddenInDarkness && GetRemainingItemCount() > 0;
            if (hasTrashIndicator.activeSelf != showGlint)
            {
                hasTrashIndicator.SetActive(showGlint);
            }

            if (showGlint && !immediate && !PauseMenuController.IsPaused)
            {
                float wave = (Mathf.Sin(Time.time * 4.0f + glintPhase) + 1f) * 0.5f;
                float s = Mathf.Lerp(0.75f, 1.18f, wave * wave);
                hasTrashIndicator.transform.localScale = new Vector3(s, s, 1f);
            }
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
                return;
            }

            Vector2 playerPos = playerCollider != null
                ? (Vector2)playerCollider.bounds.center
                : (Vector2)playerTransform.position;

            Vector2 origin = propCollider != null
                ? propCollider.ClosestPoint(playerPos)
                : (Vector2)transform.position;

            float radius = IsOpen ? interactRadius * 1.45f : interactRadius;
            playerInRange = Vector2.Distance(origin, playerPos) <= radius;
        }

        public void OpenStorage()
        {
            StorageChestUI ui = StorageChestUI.Instance != null
                ? StorageChestUI.Instance
                : FindFirstObjectByType<StorageChestUI>(FindObjectsInactive.Include);

            if (ui == null)
            {
                Debug.LogWarning("[StorageChestInteractable] No StorageChestUI found in scene. Add TrashHUD.prefab to the scene.", this);
                return;
            }

            SetOpenState(true);
            GameAudioManager.PlaySfx(openSfx, GameAudioManager.SoundId.FurnitureOpen, 0.9f);
            ui.Open(this);
        }

        public void SetOpenState(bool open)
        {
            IsOpen = open;
            UpdateChestSprite(open);
            if (open && promptObject != null) promptObject.SetActive(false);
        }

        /// <summary>
        /// One-way take-out operation: removes the item at the given slot index from this chest
        /// and moves it into the player's persistent TrashInventoryManager.
        /// </summary>
        public bool TryTakeItemAt(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= storedTrash.Count) return false;

            TrashItemData item = storedTrash[slotIndex];
            if (item == null) return false;

            TrashInventoryManager manager = TrashInventoryManager.EnsureInstance();
            if (!manager.AddTrash(item))
            {
                // Hands are full (e.g., 3/3) — keep item inside the prop until player drops off trash
                return false;
            }

            // Leave slot empty (null) so remaining items stay in their grid slots
            storedTrash[slotIndex] = null;

            GameAudioManager.PlaySfx(takeItemSfx, GameAudioManager.SoundId.FurnitureTake, 0.9f);
            return true;
        }

        public int GetRemainingItemCount()
        {
            int count = 0;
            for (int i = 0; i < storedTrash.Count; i++)
            {
                if (storedTrash[i] != null) count++;
            }
            return count;
        }

        public void SetStoredTrash(List<TrashItemData> items)
        {
            storedTrash = items != null ? new List<TrashItemData>(items) : new List<TrashItemData>();
        }

        private void UpdateChestSprite(bool open)
        {
            if (chestRenderer == null) return;
            Sprite target = open ? openSprite : closedSprite;
            if (target != null) chestRenderer.sprite = target;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.85f, 0.58f, 0.22f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
