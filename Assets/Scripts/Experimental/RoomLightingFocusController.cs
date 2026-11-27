using System;
using System.Collections.Generic;
using SortItOut.Interaction;
using TMPro;
using UnityEngine;

namespace SortItOut.Experimental
{
    /// <summary>
    /// Room-focus lighting & darkness controller (originated in TEST AREA and applied across Levels 1-4).
    /// When the player enters a room:
    /// - The active room smoothly lightens up (darkness overlay alpha -> 0) and all ground/storage glints inside it glow normally.
    /// - All other rooms AND the exterior go dark (alpha -> darkAlpha) and all glints in dark rooms are completely hidden until entered.
    /// Supports both single-rect rooms and multi-rect (L-shaped) rooms, plus instant lighting snap on staircase teleports.
    /// </summary>
    public class RoomLightingFocusController : MonoBehaviour
    {
        [Serializable]
        public class RoomZone
        {
            public string roomName;
            public Rect worldBounds;
            public SpriteRenderer darknessOverlay;
            public List<Rect> extraBounds = new List<Rect>();
            public List<SpriteRenderer> extraOverlays = new List<SpriteRenderer>();

            public bool Contains(Vector2 pt)
            {
                if (worldBounds.Contains(pt)) return true;
                if (extraBounds != null)
                {
                    for (int i = 0; i < extraBounds.Count; i++)
                    {
                        if (extraBounds[i].Contains(pt)) return true;
                    }
                }
                return false;
            }
        }

        [Header("Room Zones")]
        [SerializeField] private List<RoomZone> rooms = new List<RoomZone>();

        [Header("Exterior Darkness Panels (Outside the House)")]
        [SerializeField] private List<SpriteRenderer> exteriorOverlays = new List<SpriteRenderer>();

        [Header("Optional Status Text (Used in TEST AREA only)")]
        [SerializeField] private TextMeshProUGUI activeRoomLabelText;

        [Header("Fade Settings")]
        [SerializeField] private float inactiveRoomDarkAlpha = 0.94f;
        [SerializeField] private float exteriorDarkAlpha = 0.96f;
        [SerializeField] private float fadeSpeed = 5.4f;
        [SerializeField] private float teleportSnapDistance = 8.0f;

        private Transform playerTransform;
        private Collider2D playerCollider;
        private Vector2 lastPlayerPos;
        private bool hasLastPlayerPos;
        private int activeRoomIndex = -1;
        private int lastGlintRoomIndex = int.MinValue;

        private SparkleTrashPickup[] trackedSparkles = Array.Empty<SparkleTrashPickup>();
        private StorageChestInteractable[] trackedStorages = Array.Empty<StorageChestInteractable>();
        private OffLeashBallDogObstacle[] trackedBallDogs = Array.Empty<OffLeashBallDogObstacle>();

        private void Start()
        {
            CacheGlintTargets();
            UpdateActiveRoom(true);
        }

        private void Update()
        {
            UpdateActiveRoom(false);
        }

        private void CacheGlintTargets()
        {
            trackedSparkles = FindObjectsByType<SparkleTrashPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            trackedStorages = FindObjectsByType<StorageChestInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            trackedBallDogs = FindObjectsByType<OffLeashBallDogObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void UpdateActiveRoom(bool instant)
        {
            ResolvePlayer();
            if (playerTransform == null) return;

            Vector2 pos = playerCollider != null
                ? (Vector2)playerCollider.bounds.center
                : (Vector2)playerTransform.position;

            // Instant lighting snap when teleporting between floors (e.g., Level 2 StaircasePortal)
            if (hasLastPlayerPos && Vector2.Distance(lastPlayerPos, pos) >= teleportSnapDistance)
            {
                instant = true;
            }
            lastPlayerPos = pos;
            hasLastPlayerPos = true;

            int found = -1;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] != null && rooms[i].Contains(pos))
                {
                    found = i;
                    break;
                }
            }

            // If standing right on a doorway boundary between two rooms, keep the last active room lit so there's zero flicker
            if (found >= 0)
            {
                activeRoomIndex = found;
            }

            float step = instant ? 1f : fadeSpeed * Time.deltaTime;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomZone rz = rooms[i];
                if (rz == null) continue;

                float targetAlpha = (i == activeRoomIndex) ? 0f : inactiveRoomDarkAlpha;
                MoveOverlayAlpha(rz.darknessOverlay, targetAlpha, step);

                if (rz.extraOverlays != null)
                {
                    for (int j = 0; j < rz.extraOverlays.Count; j++)
                    {
                        MoveOverlayAlpha(rz.extraOverlays[j], targetAlpha, step);
                    }
                }
            }

            float extTarget = activeRoomIndex >= 0 ? exteriorDarkAlpha : 0.45f;
            for (int i = 0; i < exteriorOverlays.Count; i++)
            {
                MoveOverlayAlpha(exteriorOverlays[i], extTarget, step);
            }

            // Hide all glints in dark areas and reveal/glow glints immediately when entering that room
            if (instant || activeRoomIndex != lastGlintRoomIndex)
            {
                lastGlintRoomIndex = activeRoomIndex;
                UpdateDarkRoomGlintVisibility();
            }

            // Keep moving off-leash ball dogs synced with room darkness continuously
            for (int i = 0; i < trackedBallDogs.Length; i++)
            {
                OffLeashBallDogObstacle dog = trackedBallDogs[i];
                if (dog == null) continue;
                bool inLitRoom = IsPointInActiveLitRoom(dog.transform.position);
                dog.SetHiddenInDarkness(!inLitRoom);
            }

            if (activeRoomLabelText != null)
            {
                string currentName = (activeRoomIndex >= 0 && activeRoomIndex < rooms.Count)
                    ? rooms[activeRoomIndex].roomName
                    : "Corridor / Outside";
                activeRoomLabelText.text = $"TEST AREA (EXPERIMENTAL LIGHTING)  •  Active Room: {currentName}";
            }
        }

        private static void MoveOverlayAlpha(SpriteRenderer sr, float targetAlpha, float step)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = Mathf.MoveTowards(c.a, targetAlpha, step);
            sr.color = c;
        }

        private void UpdateDarkRoomGlintVisibility()
        {
            for (int i = 0; i < trackedSparkles.Length; i++)
            {
                SparkleTrashPickup pickup = trackedSparkles[i];
                if (pickup == null || pickup.IsCollected) continue;

                bool inLitRoom = IsPointInActiveLitRoom(pickup.transform.position);
                pickup.SetHiddenInDarkness(!inLitRoom);
            }

            for (int i = 0; i < trackedStorages.Length; i++)
            {
                StorageChestInteractable storage = trackedStorages[i];
                if (storage == null) continue;

                bool inLitRoom = IsPointInActiveLitRoom(storage.transform.position);
                storage.SetHiddenInDarkness(!inLitRoom);
            }
        }

        private bool IsPointInActiveLitRoom(Vector2 worldPos)
        {
            if (activeRoomIndex < 0 || activeRoomIndex >= rooms.Count || rooms[activeRoomIndex] == null)
            {
                return false;
            }
            return rooms[activeRoomIndex].Contains(worldPos);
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

        private void OnDrawGizmosSelected()
        {
            if (rooms == null) return;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomZone rz = rooms[i];
                if (rz == null) continue;
                Gizmos.color = (i == activeRoomIndex) ? Color.yellow : new Color(0.3f, 0.7f, 1f, 0.6f);
                DrawRectGizmo(rz.worldBounds);
                if (rz.extraBounds != null)
                {
                    for (int j = 0; j < rz.extraBounds.Count; j++)
                    {
                        DrawRectGizmo(rz.extraBounds[j]);
                    }
                }
            }
        }

        private static void DrawRectGizmo(Rect r)
        {
            Gizmos.DrawWireCube(new Vector3(r.center.x, r.center.y, 0f), new Vector3(r.width, r.height, 0.1f));
        }
    }
}
