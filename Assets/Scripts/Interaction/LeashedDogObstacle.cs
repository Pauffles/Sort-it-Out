using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Guard Dog on a Leash obstacle.
    /// Anchored to an anchorPoint post with a configurable leashRadius and a live LineRenderer leash.
    /// Chases players who enter its leash radius while remaining tethered to the post.
    /// Biting the player removes 3 collected trash items (configurable) with a cooldown/invulnerability window.
    /// </summary>
    public class LeashedDogObstacle : MonoBehaviour
    {
        /// <summary>Fired once each time the player steps inside any dog's leash radius.</summary>
        public static event System.Action OnPlayerEnteredDogRadius;

        [Header("Leash & Anchor")]
        [SerializeField] private Transform anchorPoint;
        [SerializeField] private Transform dogTransform;
        [SerializeField] private SpriteRenderer dogRenderer;
        [SerializeField] private LineRenderer leashLine;
        [SerializeField] private SpriteRenderer radiusIndicator;
        [SerializeField] private GameObject alertIndicator;
        [SerializeField] private TextMeshPro barkPopupText;

        [Header("Configurable Behavior")]
        [Tooltip("Maximum distance the dog can move from the leash post.")]
        [SerializeField] private float leashRadius = 4.0f;
        [SerializeField] private float patrolSpeed = 1.6f;
        [SerializeField] private float chaseSpeed = 4.2f;
        [SerializeField] private float biteRange = 1.15f;
        [Tooltip("Number of collected trash items lost when the dog bites the player.")]
        [SerializeField] private int trashPenalty = 3;
        [Tooltip("Cooldown / invulnerability window (seconds) between bites so inventory is not drained instantly.")]
        [SerializeField] private float biteCooldown = 2.0f;
        [SerializeField] private bool showRadiusIndicator = true;

        [Header("Carried Trash Obstacle Settings")]
        [Tooltip("When enabled, biting removes ONLY the player's currently Carried Trash (does not drain already-binned trash).")]
        [SerializeField] private bool removeCarriedTrashOnly = true;
        [Tooltip("When enabled alongside removeCarriedTrashOnly, removes ALL currently carried trash on bite; otherwise removes up to trashPenalty.")]
        [SerializeField] private bool removeAllCarriedTrash = true;
        [Tooltip("Minimum seconds between barks when re-entering the dog's radius.")]
        [SerializeField] private float barkCooldown = 1.4f;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip barkSfx;
        [SerializeField] private AudioClip biteSfx;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private Vector2 patrolTarget;
        private float patrolWaitTimer;
        private float nextBiteTime;
        private float nextBarkTime;
        private float barkUntilTime;
        private bool wasChasing;
        private bool wasPlayerInsideRadius;
        private float walkBobTimer;
        private Coroutine flashRoutine;

        private Vector2 AnchorPos => anchorPoint != null ? (Vector2)anchorPoint.position : (Vector2)transform.position;

        private void Awake()
        {
            if (anchorPoint == null) anchorPoint = transform;
            if (dogTransform == null) dogTransform = transform;
            if (alertIndicator != null) alertIndicator.SetActive(false);
            if (barkPopupText != null) barkPopupText.gameObject.SetActive(false);

            PickNewPatrolPoint();
            UpdateRadiusVisual();
            UpdateLeashLine();
        }

        private void OnValidate()
        {
            leashRadius = Mathf.Max(1.0f, leashRadius);
            biteRange = Mathf.Clamp(biteRange, 0.5f, leashRadius);
            trashPenalty = Mathf.Max(1, trashPenalty);
            biteCooldown = Mathf.Max(0.25f, biteCooldown);
            UpdateRadiusVisual();
        }

        private void Update()
        {
            if (dogTransform == null || PauseMenuController.IsPaused || Time.timeScale <= 0f) return;

            ResolvePlayer();

            Vector2 anchor = AnchorPos;
            Vector2 dogPos = dogTransform.position;
            Vector2 playerPos = GetPlayerCenter();

            bool hasPlayer = playerTransform != null;
            bool playerInsideLeash = hasPlayer && Vector2.Distance(anchor, playerPos) <= leashRadius;
            bool coolingDown = Time.time < nextBiteTime;

            // Bark immediately when the player steps into the radius, then keep barking
            // every barkCooldown seconds for as long as the player stays inside it.
            if (playerInsideLeash && !wasPlayerInsideRadius)
            {
                OnPlayerEnteredDogRadius?.Invoke();
            }

            if (playerInsideLeash && Time.time >= nextBarkTime)
            {
                TriggerBark();
            }
            if (!playerInsideLeash && wasPlayerInsideRadius)
            {
                // Allow an instant fresh bark the next time the player re-enters
                nextBarkTime = Mathf.Min(nextBarkTime, Time.time + 0.25f);
            }
            wasPlayerInsideRadius = playerInsideLeash;

            if (barkPopupText != null)
            {
                bool showPopup = Time.time < barkUntilTime;
                if (barkPopupText.gameObject.activeSelf != showPopup)
                {
                    barkPopupText.gameObject.SetActive(showPopup);
                }
                if (showPopup)
                {
                    float pulse = 1.0f + Mathf.Sin((barkUntilTime - Time.time) * 24f) * 0.12f;
                    barkPopupText.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            Vector2 moveTarget;
            float speed;

            if (playerInsideLeash && !coolingDown)
            {
                wasChasing = true;
                moveTarget = playerPos;
                speed = chaseSpeed;
            }
            else
            {
                wasChasing = false;
                speed = patrolSpeed;

                if (patrolWaitTimer > 0f)
                {
                    patrolWaitTimer -= Time.deltaTime;
                    moveTarget = dogPos;
                }
                else
                {
                    moveTarget = patrolTarget;
                    if (Vector2.Distance(dogPos, patrolTarget) < 0.2f)
                    {
                        patrolWaitTimer = Random.Range(0.7f, 1.8f);
                        PickNewPatrolPoint();
                    }
                }
            }

            if (alertIndicator != null)
            {
                alertIndicator.SetActive((playerInsideLeash && !coolingDown) || Time.time < barkUntilTime);
            }

            // Move dog and enforce strict leash clamp from anchor post
            Vector2 nextPos = Vector2.MoveTowards(dogPos, moveTarget, speed * Time.deltaTime);
            Vector2 offsetFromAnchor = nextPos - anchor;
            if (offsetFromAnchor.magnitude > leashRadius)
            {
                nextPos = anchor + offsetFromAnchor.normalized * leashRadius;
            }

            Vector2 delta = nextPos - dogPos;
            dogTransform.position = new Vector3(nextPos.x, nextPos.y, dogTransform.position.z);

            // Flip dog sprite horizontally toward movement direction & subtle trot bob
            if (dogRenderer != null)
            {
                if (Mathf.Abs(delta.x) > 0.002f)
                {
                    dogRenderer.flipX = delta.x < 0f;
                }

                if (delta.sqrMagnitude > 0.00001f)
                {
                    walkBobTimer += Time.deltaTime * (wasChasing ? 18f : 10f);
                    float bobY = Mathf.Abs(Mathf.Sin(walkBobTimer)) * 0.08f;
                    dogRenderer.transform.localPosition = new Vector3(0f, bobY, 0f);
                }
                else
                {
                    dogRenderer.transform.localPosition = Vector3.zero;
                }
            }

            // Check bite condition
            if (hasPlayer && !coolingDown && Vector2.Distance(nextPos, playerPos) <= biteRange)
            {
                PerformBite();
            }

            UpdateLeashLine();
        }

        private void TriggerBark()
        {
            nextBarkTime = Time.time + Mathf.Max(0.8f, barkCooldown);
            barkUntilTime = Time.time + 0.65f;
            GameAudioManager.PlaySfx(barkSfx, GameAudioManager.SoundId.DogBark, 1.0f);

            if (barkPopupText != null)
            {
                barkPopupText.text = (Random.value > 0.5f) ? "WOOF! WOOF!" : "BARK!";
                barkPopupText.gameObject.SetActive(true);
            }
            else
            {
                ShowBarkBubble();
            }
        }

        private void PerformBite()
        {
            nextBiteTime = Time.time + biteCooldown;

            TrashInventoryManager manager = TrashInventoryManager.EnsureInstance();
            List<TrashItemData> lostItems;
            if (removeCarriedTrashOnly)
            {
                int countToRemove = removeAllCarriedTrash ? int.MaxValue : Mathf.Max(1, trashPenalty);
                lostItems = manager.LoseCarriedTrash(countToRemove);
            }
            else
            {
                lostItems = manager.LoseTrash(trashPenalty);
            }

            GameAudioManager.PlaySfx(biteSfx, GameAudioManager.SoundId.DogBite, 0.95f);

            // Visual invulnerability flash on the player so cooldown feedback is clear
            if (playerTransform != null)
            {
                SpriteRenderer playerSr = playerTransform.GetComponentInChildren<SpriteRenderer>();
                if (playerSr != null)
                {
                    if (flashRoutine != null) StopCoroutine(flashRoutine);
                    flashRoutine = StartCoroutine(FlashPlayerInvulnerability(playerSr, biteCooldown));
                }
            }

            // Brief step-back on patrol after a bite
            PickNewPatrolPoint();
            patrolWaitTimer = 0.45f;

            // Even if player had 0 carried trash, notify HUD clearly
            if (lostItems.Count == 0 && TrashHUDController.Instance != null)
            {
                TrashHUDController.Instance.ShowWarningToast("Guard Dog snapped at you! Keep your Carried Trash clear of its radius!");
            }
        }

        private void ShowBarkBubble()
        {
            if (dogTransform == null) return;
            StartCoroutine(BarkBubbleRoutine());
        }

        private IEnumerator BarkBubbleRoutine()
        {
            GameObject go = new GameObject("BarkBubble");
            go.transform.SetParent(dogTransform, false);
            go.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = "WOOF! WOOF!";
            tmp.fontSize = 3.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.92f, 0.45f, 1f);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(40, 20, 10, 255);
            tmp.sortingOrder = 25;
            tmp.rectTransform.sizeDelta = new Vector2(6f, 1f);

            float t = 0f;
            const float life = 0.8f;
            while (t < life && go != null)
            {
                t += Time.deltaTime;
                float k = t / life;
                go.transform.localPosition = new Vector3(0f, 1.5f + k * 0.7f, 0f);
                Color c = tmp.color;
                c.a = 1f - k * k;
                tmp.color = c;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator FlashPlayerInvulnerability(SpriteRenderer targetRenderer, float duration)
        {
            Color originalColor = Color.white;
            float elapsed = 0f;
            bool redPhase = true;

            while (elapsed < duration && targetRenderer != null)
            {
                targetRenderer.color = redPhase
                    ? new Color(1f, 0.35f, 0.35f, 0.78f)
                    : new Color(1f, 1f, 1f, 0.45f);
                redPhase = !redPhase;
                yield return new WaitForSeconds(0.14f);
                elapsed += 0.14f;
            }

            if (targetRenderer != null)
            {
                targetRenderer.color = originalColor;
            }
            flashRoutine = null;
        }

        private void PickNewPatrolPoint()
        {
            Vector2 randomDir = Random.insideUnitCircle * (leashRadius * 0.65f);
            patrolTarget = AnchorPos + randomDir;
        }

        private void ResolvePlayer()
        {
            if (playerTransform == null)
            {
                playerTransform = PlayerDetectorUtility.FindPlayerTransform();
                if (playerTransform != null)
                {
                    playerCollider = playerTransform.GetComponentInChildren<Collider2D>();
                }
            }
        }

        private Vector2 GetPlayerCenter()
        {
            if (playerTransform == null) return Vector2.zero;
            return playerCollider != null
                ? (Vector2)playerCollider.bounds.center
                : (Vector2)playerTransform.position;
        }

        private void UpdateLeashLine()
        {
            if (leashLine == null || anchorPoint == null || dogTransform == null) return;

            Vector3 start = anchorPoint.position + new Vector3(0f, 0.25f, 0f);
            Vector3 end = dogTransform.position + new Vector3(0f, 0.12f, 0f);
            Vector3 mid = (start + end) * 0.5f;

            // Slight natural sag when the leash is slack, taut when near max radius
            float stretch = Mathf.Clamp01(Vector2.Distance(start, end) / Mathf.Max(0.01f, leashRadius));
            float sag = Mathf.Lerp(0.32f, 0.02f, stretch);
            mid.y -= sag;

            leashLine.positionCount = 3;
            leashLine.SetPosition(0, start);
            leashLine.SetPosition(1, mid);
            leashLine.SetPosition(2, end);
        }

        private void UpdateRadiusVisual()
        {
            if (radiusIndicator == null) return;
            radiusIndicator.gameObject.SetActive(showRadiusIndicator);
            if (radiusIndicator.sprite != null)
            {
                float spriteDiameter = radiusIndicator.sprite.bounds.size.x;
                if (spriteDiameter > 0.001f)
                {
                    float scale = (leashRadius * 2f) / spriteDiameter;
                    radiusIndicator.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }

        private void OnDrawGizmos()
        {
            Vector3 anchor = anchorPoint != null ? anchorPoint.position : transform.position;
            Gizmos.color = new Color(0.95f, 0.28f, 0.22f, 0.75f);
            DrawWireCircle(anchor, leashRadius, 36);

            if (dogTransform != null)
            {
                Gizmos.color = new Color(0.55f, 0.35f, 0.18f, 0.9f);
                Gizmos.DrawLine(anchor, dogTransform.position);

                Gizmos.color = new Color(1f, 0.72f, 0.15f, 0.7f);
                DrawWireCircle(dogTransform.position, biteRange, 20);
            }
        }

        private static void DrawWireCircle(Vector3 center, float radius, int segments)
        {
            float step = Mathf.PI * 2f / segments;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = step * i;
                Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
