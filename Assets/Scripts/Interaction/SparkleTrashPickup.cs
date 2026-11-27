using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Robbery Bob-style sparkling ground glint pickup.
    /// Supports TWO ways to connect to trash objects:
    /// 1. Attach to your own Main Trash Object: make this Sparkle a child of your Trash GameObject
    ///    (or drag your Trash GameObject into 'mainTrashObject'), and assign the TrashItemData ScriptableObject.
    ///    When picked up, BOTH the Main Trash Object and the Sparkle are collected together!
    /// 2. Standalone Pickup: drop SparkleTrashPickup directly in a scene and assign a TrashItemData;
    ///    it automatically displays the trash item's icon beneath the sparkle glint.
    /// </summary>
    public class SparkleTrashPickup : MonoBehaviour
    {
        [Header("Trash Data & Main Object Connection")]
        [Tooltip("Drag any TrashItemData ScriptableObject (from Assets/ScriptableObjects/Trash) here.")]
        [SerializeField] private TrashItemData trashItem;

        [Tooltip("Optional: Drag the main Trash GameObject here so picking up this sparkle removes and counts THAT trash object. Leave empty if this Sparkle is already a child of your Trash GameObject.")]
        [SerializeField] private GameObject mainTrashObject;

        [Tooltip("If mainTrashObject is empty and this Sparkle is a child of a GameObject with a SpriteRenderer, automatically treat that parent as the Main Trash Object.")]
        [SerializeField] private bool useParentWithSpriteAsMainTrash = true;

        [Tooltip("When standalone (no mainTrashObject), automatically display trashItem.icon beneath the sparkle glint.")]
        [SerializeField] private bool showItemIconWhenStandalone = true;

        [Header("Interaction Settings")]
        [Tooltip("When enabled, uses the global Interact keybind from Settings (defaults to E).")]
        [SerializeField] private bool useGlobalInteractKey = true;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private float interactRadius = 1.95f;
        [SerializeField] private bool destroyOnCollect = true;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer trashVisualRenderer;
        [SerializeField] private SpriteRenderer sparkleRenderer;
        [SerializeField] private SpriteRenderer glowRenderer;
        [SerializeField] private GameObject promptObject;
        [SerializeField] private float pulseSpeed = 4.2f;
        [SerializeField] private float minScale = 0.36f;
        [SerializeField] private float maxScale = 0.62f;
        [SerializeField] private float twinkleSpinSpeed = 28f;
        [SerializeField] private Color glintColorA = new Color(1f, 0.98f, 0.78f, 1f);
        [SerializeField] private Color glintColorB = new Color(1f, 1f, 1f, 1f);

        [Header("Optional Audio")]
        [SerializeField] private AudioClip collectSfx;

        public TrashItemData TrashItem => trashItem;
        public KeyCode InteractKey => useGlobalInteractKey ? GameSettingsManager.InteractKey : interactKey;
        public bool IsCollected { get; private set; }
        public bool IsHiddenInDarkness => hiddenInDarkness;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private GameObject resolvedMainTrash;
        private TrashItemData runtimeFallbackItem;
        private float animOffset;
        private bool playerInRange;
        private bool hiddenInDarkness;

        private void Awake()
        {
            animOffset = Random.Range(0f, Mathf.PI * 2f);
            ResolveMainTrashObject();
            RefreshTrashVisual();
            if (promptObject != null) promptObject.SetActive(false);
        }

        private void OnValidate()
        {
            ResolveMainTrashObject();
            RefreshTrashVisual();
        }

        private void ResolveMainTrashObject()
        {
            if (mainTrashObject != null)
            {
                resolvedMainTrash = mainTrashObject;
                return;
            }

            if (useParentWithSpriteAsMainTrash && transform.parent != null)
            {
                // Detect a parent trash sprite object (ignores plain organizer folders like "SparklePickups")
                if (transform.parent.GetComponent<SpriteRenderer>() != null)
                {
                    resolvedMainTrash = transform.parent.gameObject;
                    return;
                }
            }

            resolvedMainTrash = null;
        }

        public void SetHiddenInDarkness(bool hidden)
        {
            hiddenInDarkness = hidden;
            if (IsCollected) return;

            if (hidden)
            {
                if (sparkleRenderer != null) sparkleRenderer.enabled = false;
                if (glowRenderer != null) glowRenderer.enabled = false;
                if (trashVisualRenderer != null) trashVisualRenderer.enabled = false;
                if (promptObject != null && promptObject.activeSelf) promptObject.SetActive(false);
            }
            else
            {
                if (sparkleRenderer != null) sparkleRenderer.enabled = true;
                if (glowRenderer != null) glowRenderer.enabled = true;
                RefreshTrashVisual();
            }
        }

        public void RefreshTrashVisual()
        {
            if (trashVisualRenderer == null) return;

            bool hasExternalMainTrash = resolvedMainTrash != null && resolvedMainTrash != gameObject;
            bool shouldShowIcon = !hiddenInDarkness && showItemIconWhenStandalone && !hasExternalMainTrash && trashItem != null && trashItem.icon != null;

            trashVisualRenderer.enabled = shouldShowIcon;
            if (shouldShowIcon)
            {
                trashVisualRenderer.sprite = trashItem.icon;
            }
        }

        private void Update()
        {
            if (IsCollected) return;

            if (hiddenInDarkness)
            {
                if (promptObject != null && promptObject.activeSelf) promptObject.SetActive(false);
                return;
            }

            AnimateGlint();
            UpdatePlayerProximity();

            bool canInteract = playerInRange && !StorageChestUI.IsAnyChestOpen && !PauseMenuController.IsPaused;
            if (promptObject != null && promptObject.activeSelf != canInteract)
            {
                promptObject.SetActive(canInteract);
            }

            if (canInteract && Input.GetKeyDown(InteractKey))
            {
                Collect();
            }
        }

        private void AnimateGlint()
        {
            float wave = (Mathf.Sin(Time.time * pulseSpeed + animOffset) + 1f) * 0.5f;
            float sharpGlint = Mathf.Pow(wave, 2.2f);
            float scale = Mathf.Lerp(minScale, maxScale, sharpGlint);

            if (sparkleRenderer != null)
            {
                sparkleRenderer.transform.localScale = new Vector3(scale, scale, 1f);
                sparkleRenderer.transform.Rotate(0f, 0f, twinkleSpinSpeed * Time.deltaTime);
                Color c = Color.Lerp(glintColorA, glintColorB, sharpGlint);
                c.a = Mathf.Lerp(0.55f, 1f, sharpGlint);
                sparkleRenderer.color = c;
            }

            if (glowRenderer != null)
            {
                float glowScale = Mathf.Lerp(0.42f, 0.68f, wave);
                glowRenderer.transform.localScale = new Vector3(glowScale, glowScale, 1f);
                Color gc = glowRenderer.color;
                gc.a = Mathf.Lerp(0.16f, 0.44f, wave);
                glowRenderer.color = gc;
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

            Vector2 pickupOrigin = resolvedMainTrash != null
                ? (Vector2)resolvedMainTrash.transform.position
                : (Vector2)transform.position;

            playerInRange = Vector2.Distance(pickupOrigin, playerPos) <= interactRadius;
        }

        public void SetTrashItem(TrashItemData item)
        {
            trashItem = item;
            RefreshTrashVisual();
        }

        public TrashItemData GetOrCreateCollectibleItem()
        {
            if (trashItem != null) return trashItem;

            if (runtimeFallbackItem == null)
            {
                ResolveMainTrashObject();
                runtimeFallbackItem = ScriptableObject.CreateInstance<TrashItemData>();
                runtimeFallbackItem.itemName = resolvedMainTrash != null ? resolvedMainTrash.name : gameObject.name;
                runtimeFallbackItem.category = TrashCategory.Recyclable;
                if (resolvedMainTrash != null)
                {
                    SpriteRenderer parentSr = resolvedMainTrash.GetComponent<SpriteRenderer>();
                    if (parentSr != null) runtimeFallbackItem.icon = parentSr.sprite;
                }
                Debug.LogWarning($"[SparkleTrashPickup] '{name}' had no TrashItemData assigned. Created fallback '{runtimeFallbackItem.itemName}' so counters still work—assign a TrashItemData from Assets/ScriptableObjects/Trash for Sorting Minigame matching.", this);
            }
            return runtimeFallbackItem;
        }

        public void Collect()
        {
            if (IsCollected) return;

            TrashItemData itemToCollect = GetOrCreateCollectibleItem();
            TrashInventoryManager manager = TrashInventoryManager.EnsureInstance();

            if (!manager.AddTrash(itemToCollect))
            {
                // Player's carry slots are full (e.g., 3/3 FULL); keep trash on ground until they throw carried trash into a bin!
                return;
            }

            IsCollected = true;
            if (promptObject != null) promptObject.SetActive(false);

            GameAudioManager.PlaySfx(collectSfx, GameAudioManager.SoundId.PickupTrash, 0.9f);

            // Destroy or disable BOTH the Main Trash Object and the Sparkle
            ResolveMainTrashObject();
            GameObject objectToRemove = resolvedMainTrash != null ? resolvedMainTrash : gameObject;

            if (destroyOnCollect)
            {
                if (resolvedMainTrash != null && !transform.IsChildOf(resolvedMainTrash.transform))
                {
                    Destroy(resolvedMainTrash);
                    Destroy(gameObject);
                }
                else
                {
                    Destroy(objectToRemove);
                }
            }
            else
            {
                if (resolvedMainTrash != null && !transform.IsChildOf(resolvedMainTrash.transform))
                {
                    resolvedMainTrash.SetActive(false);
                    gameObject.SetActive(false);
                }
                else
                {
                    objectToRemove.SetActive(false);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.92f, 0.2f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
