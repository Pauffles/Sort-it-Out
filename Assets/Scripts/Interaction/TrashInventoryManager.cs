using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Persistent inventory storing carried trash (limited by MaxCarryCapacity, starting at 3
    /// and upgradable via ShopUpgradesManager) + deposited trash for carryover to SortingMinigame.
    /// </summary>
    public class TrashInventoryManager : MonoBehaviour
    {
        public static TrashInventoryManager Instance { get; private set; }

        [Header("Persistence")]
        [Tooltip("Keep this inventory alive across scene transitions into the sorting minigame.")]
        [SerializeField] private bool persistAcrossScenes = true;

        [Header("Runtime State (Read-Only)")]
        [SerializeField] private List<TrashItemData> carriedTrash = new List<TrashItemData>();
        [SerializeField] private List<TrashItemData> depositedTrash = new List<TrashItemData>();
        [SerializeField] private int totalLevelTrash = 0;

        public IReadOnlyList<TrashItemData> CarriedTrash => carriedTrash;
        public IReadOnlyList<TrashItemData> DepositedTrash => depositedTrash;

        public int CarriedCount => carriedTrash.Count;
        public int MaxCarryCapacity => ShopUpgradesManager.MaxCarryCapacity;
        public bool IsCarryFull => carriedTrash.Count >= MaxCarryCapacity;

        public int CollectedCount => carriedTrash.Count + depositedTrash.Count;
        public int TotalLevelTrash => totalLevelTrash;

        // Collection-phase session summary carried over into SortingMinigame
        public bool HasCollectionSession { get; private set; }
        public bool CollectionPhaseCompleted { get; private set; }
        public int CurrentLevelIndex { get; private set; } = 1;
        public string SourceLevelSceneName { get; private set; } = "Interaction";
        public string NextLevelSceneName { get; private set; } = "LevelSelect";
        public bool AllTrashCollected { get; private set; }
        public bool FinishedWithinTimeLimit { get; private set; }
        public float ElapsedTimeAtEnd { get; private set; }
        public float StarTimeLimitUsed { get; private set; } = 60f;

        public event Action OnInventoryChanged;
        public event Action<TrashItemData> OnTrashCollected;
        public event Action<int> OnTrashDeposited;
        public event Action<List<TrashItemData>> OnTrashLost;
        public event Action OnCarryFull;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ShopUpgradesManager.OnUpgradesChanged += HandleUpgradesChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ShopUpgradesManager.OnUpgradesChanged -= HandleUpgradesChanged;
        }

        private void Start()
        {
            if (!CollectionPhaseCompleted)
            {
                RecalculateLevelTotalTrash();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!CollectionPhaseCompleted)
            {
                RecalculateLevelTotalTrash();
            }
        }

        private void HandleUpgradesChanged()
        {
            OnInventoryChanged?.Invoke();
        }

        public static TrashInventoryManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            TrashInventoryManager existing = FindFirstObjectByType<TrashInventoryManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject go = new GameObject("TrashInventoryManager");
            Instance = go.AddComponent<TrashInventoryManager>();
            Instance.RecalculateLevelTotalTrash();
            return Instance;
        }

        public void BeginNewLevelRun(int levelIndex, string sourceSceneName, string nextSceneName)
        {
            CurrentLevelIndex = Mathf.Max(0, levelIndex);
            SourceLevelSceneName = string.IsNullOrWhiteSpace(sourceSceneName)
                ? SceneManager.GetActiveScene().name
                : sourceSceneName;
            NextLevelSceneName = nextSceneName;

            HasCollectionSession = true;
            CollectionPhaseCompleted = false;
            AllTrashCollected = false;
            FinishedWithinTimeLimit = false;
            ElapsedTimeAtEnd = 0f;
            StarTimeLimitUsed = ShopUpgradesManager.StarTimeLimitSeconds;

            carriedTrash.Clear();
            depositedTrash.Clear();
            RecalculateLevelTotalTrash();
        }

        public void CompleteCollectionPhase(bool allTrashCollected, bool finishedWithinTimeLimit, float elapsedTime, float starTimeLimit)
        {
            // Bank any trash still in hand before transitioning to SortingMinigame
            if (carriedTrash.Count > 0)
            {
                depositedTrash.AddRange(carriedTrash);
                carriedTrash.Clear();
            }

            HasCollectionSession = true;
            CollectionPhaseCompleted = true;
            AllTrashCollected = allTrashCollected;
            FinishedWithinTimeLimit = finishedWithinTimeLimit;
            ElapsedTimeAtEnd = Mathf.Max(0f, elapsedTime);
            StarTimeLimitUsed = Mathf.Max(1f, starTimeLimit);
            OnInventoryChanged?.Invoke();
        }

        public int GetRemainingTrashInActiveScene()
        {
            int sceneRemaining = 0;

            SparkleTrashPickup[] pickups = FindObjectsByType<SparkleTrashPickup>(FindObjectsSortMode.None);
            foreach (SparkleTrashPickup pickup in pickups)
            {
                if (pickup != null && pickup.gameObject.activeInHierarchy && !pickup.IsCollected)
                {
                    sceneRemaining++;
                }
            }

            StorageChestInteractable[] storages = FindObjectsByType<StorageChestInteractable>(FindObjectsSortMode.None);
            foreach (StorageChestInteractable storage in storages)
            {
                if (storage != null && storage.gameObject.activeInHierarchy)
                {
                    sceneRemaining += storage.GetRemainingItemCount();
                }
            }

            return sceneRemaining;
        }

        public void RecalculateLevelTotalTrash()
        {
            int sceneRemaining = GetRemainingTrashInActiveScene();
            totalLevelTrash = CollectedCount + sceneRemaining;
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Attempts to pick up a trash item into the player's carried slots.
        /// Returns false (and fires OnCarryFull) if the player's hands are already full.
        /// </summary>
        public bool AddTrash(TrashItemData item)
        {
            if (item == null) return false;

            if (IsCarryFull)
            {
                OnCarryFull?.Invoke();
                return false;
            }

            carriedTrash.Add(item);
            if (CollectedCount > totalLevelTrash)
            {
                totalLevelTrash = CollectedCount;
            }

            OnTrashCollected?.Invoke(item);
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Deposits all currently carried trash into a TrashBagBin / Drop-Off Zone,
        /// returning the exact list of deposited TrashItemData and resetting CarriedCount to 0.
        /// </summary>
        public List<TrashItemData> DepositCarriedTrashAndReturnItems()
        {
            List<TrashItemData> moved = new List<TrashItemData>(carriedTrash);
            if (moved.Count <= 0) return moved;

            depositedTrash.AddRange(carriedTrash);
            carriedTrash.Clear();

            OnTrashDeposited?.Invoke(moved.Count);
            OnInventoryChanged?.Invoke();
            return moved;
        }

        public int DepositCarriedTrash()
        {
            return DepositCarriedTrashAndReturnItems().Count;
        }

        /// <summary>
        /// Removes up to <paramref name="maxAmount"/> items strictly from CarriedTrash
        /// (used by the Guard Dog obstacle so only currently carried trash is removed,
        /// leaving already-binned/deposited trash safe).
        /// </summary>
        public List<TrashItemData> LoseCarriedTrash(int maxAmount = int.MaxValue)
        {
            List<TrashItemData> lost = new List<TrashItemData>();
            if (maxAmount <= 0 || carriedTrash.Count == 0) return lost;

            int remainingToRemove = maxAmount;
            while (remainingToRemove > 0 && carriedTrash.Count > 0)
            {
                int last = carriedTrash.Count - 1;
                lost.Add(carriedTrash[last]);
                carriedTrash.RemoveAt(last);
                remainingToRemove--;
            }

            if (lost.Count > 0)
            {
                OnTrashLost?.Invoke(lost);
                OnInventoryChanged?.Invoke();
            }

            return lost;
        }

        /// <summary>
        /// Removes up to <paramref name="amount"/> collected trash items (e.g. from a Guard Dog bite),
        /// removing carried items first and then deposited items if needed.
        /// </summary>
        public List<TrashItemData> LoseTrash(int amount)
        {
            List<TrashItemData> lost = new List<TrashItemData>();
            if (amount <= 0 || CollectedCount == 0) return lost;

            int remainingToRemove = amount;

            while (remainingToRemove > 0 && carriedTrash.Count > 0)
            {
                int last = carriedTrash.Count - 1;
                lost.Add(carriedTrash[last]);
                carriedTrash.RemoveAt(last);
                remainingToRemove--;
            }

            while (remainingToRemove > 0 && depositedTrash.Count > 0)
            {
                int last = depositedTrash.Count - 1;
                lost.Add(depositedTrash[last]);
                depositedTrash.RemoveAt(last);
                remainingToRemove--;
            }

            if (lost.Count > 0)
            {
                OnTrashLost?.Invoke(lost);
                OnInventoryChanged?.Invoke();
            }

            return lost;
        }

        public List<TrashItemData> GetAllCollectedTrash()
        {
            List<TrashItemData> all = new List<TrashItemData>(depositedTrash.Count + carriedTrash.Count);
            all.AddRange(depositedTrash);
            all.AddRange(carriedTrash);
            return all;
        }

        public void ClearInventory()
        {
            carriedTrash.Clear();
            depositedTrash.Clear();
            HasCollectionSession = false;
            CollectionPhaseCompleted = false;
            AllTrashCollected = false;
            FinishedWithinTimeLimit = false;
            ElapsedTimeAtEnd = 0f;
            OnInventoryChanged?.Invoke();
        }
    }
}
