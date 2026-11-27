using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Connects a staircase on one floor (e.g., Level 2 Floor 1) to a landing on another floor (Floor 2).
    /// Supports both walking directly onto the staircase step zone AND pressing Interact [E] nearby.
    /// Snaps CameraFollow immediately so the camera transitions cleanly to the destination floor.
    /// </summary>
    public class StaircasePortal : MonoBehaviour
    {
        [Header("Destination")]
        [SerializeField] private Transform destinationLanding;
        [SerializeField] private string destinationFloorLabel = "2nd Floor";

        [Header("Trigger Settings")]
        [SerializeField] private bool teleportOnStep = true;
        [SerializeField] private float stepTriggerRadius = 1.25f;
        [SerializeField] private float interactRadius = 2.4f;
        [SerializeField] private float arrivalCooldown = 0.85f;
        [SerializeField] private GameObject promptObject;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip stairsSfx;

        private static float globalNextAllowedTeleportTime;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private Rigidbody2D playerRb;

        private void Awake()
        {
            if (promptObject != null) promptObject.SetActive(false);
        }

        private void Update()
        {
            if (destinationLanding == null || PauseMenuController.IsPaused || StorageChestUI.IsAnyChestOpen)
            {
                if (promptObject != null && promptObject.activeSelf) promptObject.SetActive(false);
                return;
            }

            ResolvePlayer();
            if (playerTransform == null) return;

            Vector2 playerPos = playerCollider != null
                ? (Vector2)playerCollider.bounds.center
                : (Vector2)playerTransform.position;

            float dist = Vector2.Distance(transform.position, playerPos);
            bool inInteractRange = dist <= interactRadius;
            bool canTeleport = Time.time >= globalNextAllowedTeleportTime;

            if (promptObject != null && promptObject.activeSelf != inInteractRange)
            {
                promptObject.SetActive(inInteractRange);
            }

            if (!canTeleport) return;

            bool steppedOn = teleportOnStep && dist <= stepTriggerRadius;
            bool pressedInteract = inInteractRange && Input.GetKeyDown(GameSettingsManager.InteractKey);

            if (steppedOn || pressedInteract)
            {
                TeleportPlayer();
            }
        }

        private void TeleportPlayer()
        {
            if (playerTransform == null || destinationLanding == null) return;

            globalNextAllowedTeleportTime = Time.time + arrivalCooldown;
            Vector3 dest = destinationLanding.position;
            dest.z = playerTransform.position.z;

            if (playerRb != null)
            {
                playerRb.position = new Vector2(dest.x, dest.y);
                playerRb.linearVelocity = Vector2.zero;
            }
            playerTransform.position = dest;

            GameAudioManager.PlaySfx(stairsSfx, GameAudioManager.SoundId.StairsStep, 0.9f);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                CameraFollow follow = mainCam.GetComponent<CameraFollow>();
                if (follow != null)
                {
                    follow.target = playerTransform;
                    follow.SnapToTarget();
                }
                else
                {
                    mainCam.transform.position = new Vector3(dest.x, dest.y, mainCam.transform.position.z);
                }
            }

            if (TrashHUDController.Instance != null && !string.IsNullOrWhiteSpace(destinationFloorLabel))
            {
                TrashHUDController.Instance.ShowInfoToast($"Moved to {destinationFloorLabel}");
            }
        }

        private void ResolvePlayer()
        {
            if (playerTransform == null)
            {
                playerTransform = PlayerDetectorUtility.FindPlayerTransform();
                if (playerTransform != null)
                {
                    playerCollider = playerTransform.GetComponentInChildren<Collider2D>();
                    playerRb = playerTransform.GetComponent<Rigidbody2D>();
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.28f, 0.78f, 1f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, stepTriggerRadius);
            Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);
            if (destinationLanding != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, destinationLanding.position);
            }
        }
    }
}
