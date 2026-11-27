using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Reusable Trash Drop-Off Station prefab component.
    /// When the player's hands are carrying trash (especially at 3/3 FULL),
    /// walking near this drop-off station and pressing Interact (default E) deposits
    /// all carried trash so they can keep collecting.
    /// </summary>
    public class TrashDropOffZone : MonoBehaviour
    {
        [Header("Drop-Off Settings")]
        [SerializeField] private bool useGlobalInteractKey = true;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private float interactRadius = 2.2f;

        [Header("Visuals")]
        [SerializeField] private GameObject promptObject;
        [SerializeField] private AudioClip depositSfx;

        public KeyCode InteractKey => useGlobalInteractKey ? GameSettingsManager.InteractKey : interactKey;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private bool playerInRange;

        private void Awake()
        {
            if (promptObject != null) promptObject.SetActive(false);
        }

        private void Update()
        {
            UpdatePlayerProximity();

            TrashInventoryManager inv = TrashInventoryManager.Instance;
            bool hasCarriedTrash = inv != null && inv.CarriedCount > 0;
            bool canInteract = playerInRange && hasCarriedTrash && !StorageChestUI.IsAnyChestOpen && !PauseMenuController.IsPaused;

            if (promptObject != null && promptObject.activeSelf != canInteract)
            {
                promptObject.SetActive(canInteract);
            }

            if (canInteract && Input.GetKeyDown(InteractKey))
            {
                int deposited = inv.DepositCarriedTrash();
                if (deposited > 0)
                {
                    GameAudioManager.PlaySfx(depositSfx, GameAudioManager.SoundId.ThrowInBin, 0.95f);
                }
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

            playerInRange = Vector2.Distance(transform.position, playerPos) <= interactRadius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.28f, 0.86f, 0.48f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
