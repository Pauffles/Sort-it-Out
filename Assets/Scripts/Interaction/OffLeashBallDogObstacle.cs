using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Off-Leash "Soccer-Ball" Dog obstacle.
    /// Free-roaming (no leash post):
    /// 1. Targets the player for 3.0 seconds with a live trajectory aim line & countdown telegraph.
    /// 2. Curls into a spinning soccer ball and shoots itself directly at the player, bouncing cleanly off walls/furniture.
    ///    Hitting the player knocks away Carried Trash (same carried-only obstacle rule as GuardDogObstacle).
    /// 3. If it misses (or finishes its launch), it uncurls and waits 5.0 seconds on cooldown before targeting and launching again!
    /// </summary>
    public class OffLeashBallDogObstacle : MonoBehaviour
    {
        public enum DogState
        {
            Idle,
            Aiming,
            Launching,
            Cooldown
        }

        [Header("Visual References")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private SpriteRenderer dogRenderer;
        [SerializeField] private Sprite idleDogSprite;
        [SerializeField] private Sprite soccerBallDogSprite;
        [SerializeField] private LineRenderer aimLine;
        [SerializeField] private GameObject alertIndicator;
        [SerializeField] private TextMeshPro statusText;

        [Header("Targeting & Launch Timing")]
        [Tooltip("How far away the off-leash dog detects and locks onto the player.")]
        [SerializeField] private float detectionRadius = 11.5f;
        [Tooltip("Seconds spent targeting the player before shooting off like a soccer ball (default: 3s).")]
        [SerializeField] private float aimDuration = 3.0f;
        [Tooltip("Final portion of aimDuration where trajectory locks in place so the player can dodge.")]
        [SerializeField] private float finalLockWindow = 0.30f;
        [Tooltip("Seconds the dog must wait after missing before throwing itself again (default: 5s).")]
        [SerializeField] private float missCooldownDuration = 5.0f;
        [Tooltip("Seconds the dog waits after landing a hit before targeting again (default: 5s).")]
        [SerializeField] private float hitCooldownDuration = 5.0f;

        [Header("Soccer-Ball Launch Physics")]
        [SerializeField] private float launchSpeed = 14.0f;
        [SerializeField] private float rollDeceleration = 6.2f;
        [SerializeField] private float stopSpeedThreshold = 1.35f;
        [SerializeField] private float maxLaunchDuration = 1.55f;
        [SerializeField] private float ballCollisionRadius = 0.42f;
        [SerializeField] private float wallBounceDamping = 0.56f;
        [SerializeField] private int maxWallBounces = 2;
        [SerializeField] private float ballSpinDegreesPerSec = 780f;

        [Header("Hit & Carried Trash Penalty")]
        [SerializeField] private float hitRadius = 1.05f;
        [SerializeField] private bool removeCarriedTrashOnly = true;
        [SerializeField] private bool removeAllCarriedTrash = true;
        [SerializeField] private int trashPenalty = 3;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip barkSfx;
        [SerializeField] private AudioClip hitSfx;

        public DogState CurrentState => state;
        public bool IsHiddenInDarkness => hiddenInDarkness;

        private DogState state = DogState.Idle;
        private Transform playerTransform;
        private Collider2D playerCollider;

        private float stateTimer;
        private float launchElapsed;
        private Vector2 aimedDirection = Vector2.right;
        private Vector2 launchVelocity;
        private int wallBouncesUsed;
        private bool hitPlayerThisShot;
        private bool hiddenInDarkness;
        private float animPhase;
        private Coroutine flashRoutine;

        private static readonly Color AimStartColor = new Color(1f, 0.90f, 0.24f, 0.85f);
        private static readonly Color AimLockColor = new Color(1f, 0.22f, 0.18f, 0.96f);
        private static readonly Color CooldownTextColor = new Color(0.72f, 0.86f, 1f, 0.95f);

        private void Awake()
        {
            if (visualTransform == null) visualTransform = dogRenderer != null ? dogRenderer.transform : transform;
            if (dogRenderer != null && idleDogSprite != null) dogRenderer.sprite = idleDogSprite;
            if (aimLine != null) aimLine.enabled = false;
            if (alertIndicator != null) alertIndicator.SetActive(false);
            if (statusText != null) statusText.gameObject.SetActive(false);
        }

        private void OnValidate()
        {
            detectionRadius = Mathf.Max(2.0f, detectionRadius);
            aimDuration = Mathf.Max(0.5f, aimDuration);
            missCooldownDuration = Mathf.Max(0.5f, missCooldownDuration);
            hitCooldownDuration = Mathf.Max(0.5f, hitCooldownDuration);
            launchSpeed = Mathf.Max(4.0f, launchSpeed);
            hitRadius = Mathf.Max(0.5f, hitRadius);
        }

        /// <summary>
        /// Called by RoomLightingFocusController when this dog is inside a darkened room.
        /// Keeps telegraphs/status hidden and pauses targeting until the player enters the dog's room.
        /// </summary>
        public void SetHiddenInDarkness(bool hidden)
        {
            if (hiddenInDarkness == hidden) return;
            hiddenInDarkness = hidden;

            if (hidden)
            {
                if (aimLine != null) aimLine.enabled = false;
                if (alertIndicator != null) alertIndicator.SetActive(false);
                if (statusText != null) statusText.gameObject.SetActive(false);

                if (state == DogState.Aiming)
                {
                    EnterIdleState();
                }
            }
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused || Time.timeScale <= 0f) return;

            ResolvePlayer();
            if (playerTransform == null) return;

            if (hiddenInDarkness && state != DogState.Launching && state != DogState.Cooldown)
            {
                return;
            }

            switch (state)
            {
                case DogState.Idle:
                    UpdateIdle();
                    break;
                case DogState.Aiming:
                    UpdateAiming();
                    break;
                case DogState.Launching:
                    UpdateLaunching();
                    break;
                case DogState.Cooldown:
                    UpdateCooldown();
                    break;
            }
        }

        // ---------------- STATE 1: IDLE ----------------

        private void EnterIdleState()
        {
            state = DogState.Idle;
            stateTimer = 0f;
            ResetToStandingVisual();
            if (aimLine != null) aimLine.enabled = false;
            if (alertIndicator != null) alertIndicator.SetActive(false);
            if (statusText != null) statusText.gameObject.SetActive(false);
        }

        private void UpdateIdle()
        {
            Vector2 dogPos = transform.position;
            Vector2 playerPos = GetPlayerCenter();
            float dist = Vector2.Distance(dogPos, playerPos);

            // Subtle alert breathing bob
            animPhase += Time.deltaTime * 4.5f;
            if (visualTransform != null && visualTransform != transform)
            {
                float bob = Mathf.Sin(animPhase) * 0.04f;
                visualTransform.localPosition = new Vector3(0f, bob, 0f);
                visualTransform.localScale = Vector3.one;
                visualTransform.localRotation = Quaternion.identity;
            }

            if (dist <= detectionRadius && HasLineOfSightToPlayer(dogPos, playerPos))
            {
                EnterAimingState(playerPos);
            }
        }

        // ---------------- STATE 2: AIMING (3 SECONDS) ----------------

        private void EnterAimingState(Vector2 playerPos)
        {
            state = DogState.Aiming;
            stateTimer = aimDuration;
            hitPlayerThisShot = false;
            wallBouncesUsed = 0;

            Vector2 toPlayer = playerPos - (Vector2)transform.position;
            aimedDirection = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;

            ResetToStandingVisual();
            if (alertIndicator != null) alertIndicator.SetActive(!hiddenInDarkness);
            if (aimLine != null) aimLine.enabled = !hiddenInDarkness;
            if (statusText != null) statusText.gameObject.SetActive(!hiddenInDarkness);

            GameAudioManager.PlaySfx(barkSfx, GameAudioManager.SoundId.DogBark, 0.95f);
        }

        private void UpdateAiming()
        {
            Vector2 dogPos = transform.position;
            Vector2 playerPos = GetPlayerCenter();
            float dist = Vector2.Distance(dogPos, playerPos);

            // Abort targeting if player leaves room (darkness) or runs far away
            if (hiddenInDarkness || dist > detectionRadius * 1.45f)
            {
                EnterIdleState();
                return;
            }

            stateTimer -= Time.deltaTime;
            float progress = Mathf.Clamp01(1f - (stateTimer / Mathf.Max(0.01f, aimDuration)));

            // Track live player position until finalLockWindow so the player can dodge right before launch
            if (stateTimer > finalLockWindow)
            {
                Vector2 toPlayer = playerPos - dogPos;
                if (toPlayer.sqrMagnitude > 0.0001f)
                {
                    aimedDirection = toPlayer.normalized;
                }
            }

            if (dogRenderer != null && Mathf.Abs(aimedDirection.x) > 0.02f)
            {
                dogRenderer.flipX = aimedDirection.x < 0f;
            }

            // Wind-up crouch + energetic tremor right before launching like a soccer ball!
            if (visualTransform != null && visualTransform != transform)
            {
                float shake = Mathf.Sin(Time.time * (22f + progress * 30f)) * (0.04f + progress * 0.08f);
                Vector2 perp = new Vector2(-aimedDirection.y, aimedDirection.x);
                Vector2 pullBack = -aimedDirection * (progress * 0.22f) + perp * shake;
                visualTransform.localPosition = new Vector3(pullBack.x, pullBack.y, 0f);

                float squashX = 1f + progress * 0.16f;
                float squashY = 1f - progress * 0.18f;
                visualTransform.localScale = new Vector3(squashX, squashY, 1f);
            }

            UpdateAimTrajectoryLine(dogPos, progress);

            if (statusText != null && !hiddenInDarkness)
            {
                int secLeft = Mathf.Max(1, Mathf.CeilToInt(stateTimer));
                bool lockedIn = stateTimer <= finalLockWindow;
                statusText.text = lockedIn ? "SHOOT!" : $"AIMING... {secLeft}s";
                statusText.color = Color.Lerp(AimStartColor, AimLockColor, progress);
            }

            if (stateTimer <= 0f)
            {
                EnterLaunchingState();
            }
        }

        private void UpdateAimTrajectoryLine(Vector2 origin, float progress)
        {
            if (aimLine == null) return;
            if (hiddenInDarkness)
            {
                aimLine.enabled = false;
                return;
            }

            aimLine.enabled = true;
            float previewDist = Mathf.Min(detectionRadius, 11.0f);

            // Clip trajectory cleanly against solid walls/furniture so the laser never draws through walls
            RaycastHit2D wallHit = FindClosestSolidHit(origin, aimedDirection, previewDist);
            float endDist = wallHit.collider != null ? Mathf.Max(0.4f, wallHit.distance) : previewDist;
            Vector2 endPoint = origin + aimedDirection * endDist;

            Color c = Color.Lerp(AimStartColor, AimLockColor, progress);
            if (stateTimer <= finalLockWindow)
            {
                float blink = (Mathf.Sin(Time.time * 42f) + 1f) * 0.5f;
                c.a = Mathf.Lerp(0.45f, 1f, blink);
            }
            aimLine.startColor = c;
            aimLine.endColor = new Color(c.r, c.g, c.b, c.a * 0.35f);
            float width = Mathf.Lerp(0.14f, 0.22f, progress);
            aimLine.startWidth = width;
            aimLine.endWidth = width * 0.55f;

            aimLine.positionCount = 2;
            aimLine.SetPosition(0, new Vector3(origin.x, origin.y, -0.05f));
            aimLine.SetPosition(1, new Vector3(endPoint.x, endPoint.y, -0.05f));
        }

        // ---------------- STATE 3: LAUNCHING (SOCCER BALL!) ----------------

        private void EnterLaunchingState()
        {
            state = DogState.Launching;
            launchElapsed = 0f;
            wallBouncesUsed = 0;
            hitPlayerThisShot = false;
            launchVelocity = aimedDirection.normalized * launchSpeed;

            if (aimLine != null) aimLine.enabled = false;
            if (alertIndicator != null) alertIndicator.SetActive(false);

            if (dogRenderer != null && soccerBallDogSprite != null)
            {
                dogRenderer.sprite = soccerBallDogSprite;
                dogRenderer.flipX = false;
            }

            if (visualTransform != null && visualTransform != transform)
            {
                visualTransform.localPosition = Vector3.zero;
                visualTransform.localScale = new Vector3(1.12f, 0.92f, 1f);
            }

            if (statusText != null && !hiddenInDarkness)
            {
                statusText.gameObject.SetActive(true);
                statusText.text = "WOOF!!";
                statusText.color = new Color(1f, 0.45f, 0.20f, 1f);
            }

            GameAudioManager.PlaySfx(barkSfx, GameAudioManager.SoundId.DogBark, 1.0f);
        }

        private void UpdateLaunching()
        {
            float dt = Time.deltaTime;
            launchElapsed += dt;

            MoveBallWithWallBounce(dt);

            // Rapid soccer-ball spin + subtle hop/scale recovery
            if (visualTransform != null && visualTransform != transform)
            {
                float spinDir = launchVelocity.x >= 0f ? -1f : 1f;
                float speedFactor = Mathf.Clamp01(launchVelocity.magnitude / Mathf.Max(0.1f, launchSpeed));
                visualTransform.Rotate(0f, 0f, spinDir * ballSpinDegreesPerSec * Mathf.Max(0.35f, speedFactor) * dt);
                visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, Vector3.one, dt * 10f);

                // Subtle soccer-ball ground bounce arc
                float hop = Mathf.Abs(Mathf.Sin(launchElapsed * 14f)) * 0.20f * speedFactor;
                visualTransform.localPosition = new Vector3(0f, hop, 0f);
            }

            // Check hit on player
            if (!hitPlayerThisShot && playerTransform != null)
            {
                Vector2 dogPos = transform.position;
                Vector2 playerPos = GetPlayerCenter();
                if (Vector2.Distance(dogPos, playerPos) <= hitRadius)
                {
                    HandlePlayerHit(dogPos, playerPos);
                }
            }

            // Natural soccer-ball rolling friction
            float currentSpeed = launchVelocity.magnitude;
            float nextSpeed = Mathf.Max(0f, currentSpeed - rollDeceleration * dt);
            launchVelocity = currentSpeed > 0.001f ? (launchVelocity / currentSpeed) * nextSpeed : Vector2.zero;

            if (nextSpeed <= stopSpeedThreshold || launchElapsed >= maxLaunchDuration)
            {
                float cd = hitPlayerThisShot ? hitCooldownDuration : missCooldownDuration;
                EnterCooldownState(cd, !hitPlayerThisShot);
            }
        }

        private void MoveBallWithWallBounce(float dt)
        {
            float stepDist = launchVelocity.magnitude * dt;
            if (stepDist <= 0.0001f) return;

            Vector2 pos = transform.position;
            Vector2 dir = launchVelocity.normalized;

            RaycastHit2D wallHit = FindClosestSolidHit(pos, dir, stepDist);
            if (wallHit.collider != null)
            {
                // Snap safely outside the wall surface so the dog never embeds or tunnels
                Vector2 safePos = wallHit.centroid + wallHit.normal * 0.04f;
                transform.position = new Vector3(safePos.x, safePos.y, transform.position.z);

                if (wallBouncesUsed < maxWallBounces)
                {
                    wallBouncesUsed++;
                    launchVelocity = Vector2.Reflect(launchVelocity, wallHit.normal) * wallBounceDamping;
                }
                else
                {
                    launchVelocity = Vector2.zero;
                }
            }
            else
            {
                Vector2 nextPos = pos + dir * stepDist;
                transform.position = new Vector3(nextPos.x, nextPos.y, transform.position.z);
            }
        }

        private void HandlePlayerHit(Vector2 dogPos, Vector2 playerPos)
        {
            hitPlayerThisShot = true;

            TrashInventoryManager manager = TrashInventoryManager.EnsureInstance();
            List<TrashItemData> lostItems;
            if (removeCarriedTrashOnly)
            {
                int count = removeAllCarriedTrash ? int.MaxValue : Mathf.Max(1, trashPenalty);
                lostItems = manager.LoseCarriedTrash(count);
            }
            else
            {
                lostItems = manager.LoseTrash(trashPenalty);
            }

            GameAudioManager.PlaySfx(hitSfx, GameAudioManager.SoundId.DogBite, 0.98f);

            // Bounce gently backward off the player like a soccer ball!
            Vector2 reboundDir = (dogPos - playerPos);
            reboundDir = reboundDir.sqrMagnitude > 0.001f ? reboundDir.normalized : -aimedDirection;
            launchVelocity = reboundDir * 4.5f;

            if (statusText != null && !hiddenInDarkness)
            {
                statusText.gameObject.SetActive(true);
                statusText.text = "BONK! WOOF!";
                statusText.color = new Color(1f, 0.30f, 0.25f, 1f);
            }

            if (playerTransform != null)
            {
                SpriteRenderer playerSr = playerTransform.GetComponentInChildren<SpriteRenderer>();
                if (playerSr != null)
                {
                    if (flashRoutine != null) StopCoroutine(flashRoutine);
                    flashRoutine = StartCoroutine(FlashPlayerHit(playerSr, 1.4f));
                }
            }

            if (TrashHUDController.Instance != null)
            {
                if (lostItems.Count > 0)
                {
                    TrashHUDController.Instance.ShowWarningToast(
                        $"Off-Leash Dog tackled you and knocked away {lostItems.Count} Carried Trash!");
                }
                else
                {
                    TrashHUDController.Instance.ShowWarningToast(
                        "Off-Leash Dog tackled you! Dodge when its aim line locks on!");
                }
            }
        }

        // ---------------- STATE 4: COOLDOWN (5 SECONDS AFTER MISS / SHOT) ----------------

        private void EnterCooldownState(float duration, bool wasMiss)
        {
            state = DogState.Cooldown;
            stateTimer = Mathf.Max(0.5f, duration);
            launchVelocity = Vector2.zero;

            ResetToStandingVisual();
            if (aimLine != null) aimLine.enabled = false;
            if (alertIndicator != null) alertIndicator.SetActive(false);

            if (statusText != null && !hiddenInDarkness)
            {
                statusText.gameObject.SetActive(true);
                int secs = Mathf.CeilToInt(stateTimer);
                statusText.text = wasMiss ? $"MISSED! {secs}s" : $"REST {secs}s";
                statusText.color = CooldownTextColor;
            }
        }

        private void UpdateCooldown()
        {
            stateTimer -= Time.deltaTime;

            // Gentle panting recovery bob while waiting out the 5-second cooldown
            animPhase += Time.deltaTime * 7.5f;
            if (visualTransform != null && visualTransform != transform)
            {
                float pant = Mathf.Sin(animPhase) * 0.05f;
                visualTransform.localScale = new Vector3(1f + pant, 1f - pant, 1f);
                visualTransform.localPosition = Vector3.zero;
                visualTransform.localRotation = Quaternion.identity;
            }

            if (statusText != null)
            {
                if (hiddenInDarkness)
                {
                    statusText.gameObject.SetActive(false);
                }
                else
                {
                    statusText.gameObject.SetActive(true);
                    int secsLeft = Mathf.Max(1, Mathf.CeilToInt(stateTimer));
                    statusText.text = $"COOLDOWN {secsLeft}s";
                    statusText.color = CooldownTextColor;
                }
            }

            if (stateTimer <= 0f)
            {
                if (visualTransform != null && visualTransform != transform)
                {
                    visualTransform.localScale = Vector3.one;
                }

                // Immediately repeat targeting if player is still nearby & visible; otherwise wait in Idle
                Vector2 dogPos = transform.position;
                Vector2 playerPos = GetPlayerCenter();
                if (!hiddenInDarkness && Vector2.Distance(dogPos, playerPos) <= detectionRadius && HasLineOfSightToPlayer(dogPos, playerPos))
                {
                    EnterAimingState(playerPos);
                }
                else
                {
                    EnterIdleState();
                }
            }
        }

        // ---------------- HELPERS ----------------

        private void ResetToStandingVisual()
        {
            if (dogRenderer != null && idleDogSprite != null)
            {
                dogRenderer.sprite = idleDogSprite;
            }
            if (visualTransform != null && visualTransform != transform)
            {
                visualTransform.localPosition = Vector3.zero;
                visualTransform.localRotation = Quaternion.identity;
                visualTransform.localScale = Vector3.one;
            }
        }

        private RaycastHit2D FindClosestSolidHit(Vector2 origin, Vector2 dir, float distance)
        {
            RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, ballCollisionRadius, dir, distance);
            RaycastHit2D best = default;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                if (playerTransform != null && (col.transform == playerTransform || col.transform.IsChildOf(playerTransform))) continue;

                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    best = hits[i];
                }
            }
            return best;
        }

        private bool HasLineOfSightToPlayer(Vector2 dogPos, Vector2 playerPos)
        {
            Vector2 delta = playerPos - dogPos;
            float dist = delta.magnitude;
            if (dist <= 0.5f) return true;

            RaycastHit2D[] hits = Physics2D.RaycastAll(dogPos, delta / dist, dist - 0.35f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                if (playerTransform != null && (col.transform == playerTransform || col.transform.IsChildOf(playerTransform))) continue;

                // Ignore low furniture/prop colliders? No, only block if wall or big obstacle sits dead between them;
                // allow targeting through room cleanly if unobstructed!
                return false;
            }
            return true;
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

        private IEnumerator FlashPlayerHit(SpriteRenderer targetRenderer, float duration)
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

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.75f);
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
            Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, hitRadius);
        }
    }
}
