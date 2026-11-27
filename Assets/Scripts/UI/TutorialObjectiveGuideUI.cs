using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Clean non-intrusive bottom-center Tutorial Objective Pill shown ONLY in Tutorial.unity.
    /// Dynamically advances through the 4 core mechanics as the player performs them:
    /// 1. Walk [WASD] & pick up ground Sparkles [E] (learn 3/3 carry limit)
    /// 2. Approach the Black Plastic Trash Bin (lid opens automatically!) & throw trash in [E]
    /// 3. Search glowing Cabinets / Fridge / Dresser [E] for hidden trash
    /// 4. Avoid the Leashed Guard Dog (barks in red ring & steals Carried Trash) & finish collecting!
    /// </summary>
    public class TutorialObjectiveGuideUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI stepTitleText;
        [SerializeField] private TextMeshProUGUI stepBodyText;
        [SerializeField] private UnityEngine.UI.Image panelBackground;
        [SerializeField] private UnityEngine.UI.Image accentBar;

        private TrashInventoryManager inventory;
        private int currentStep;
        private bool depositedOnce;
        private bool openedFurnitureOnce;
        private bool heardDogOnce;

        private static readonly Color StepAccent = new Color(0.98f, 0.80f, 0.24f, 1f);
        private static readonly Color DoneAccent = new Color(0.26f, 0.86f, 0.44f, 1f);

        private void Start()
        {
            Subscribe();
            RefreshPrompt();
        }

        private void OnEnable()
        {
            Subscribe();
            RefreshPrompt();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (inventory == null && TrashInventoryManager.Instance != null)
            {
                Subscribe();
                RefreshPrompt();
            }

            if (!openedFurnitureOnce && StorageChestUI.IsAnyChestOpen)
            {
                openedFurnitureOnce = true;
                RefreshPrompt();
            }
        }

        private void Subscribe()
        {
            if (inventory == null)
            {
                inventory = TrashInventoryManager.EnsureInstance();
                if (inventory != null)
                {
                    inventory.OnInventoryChanged += RefreshPrompt;
                    inventory.OnTrashDeposited += HandleDeposited;
                    inventory.OnTrashLost += HandleDogLost;
                }
            }
            LeashedDogObstacle.OnPlayerEnteredDogRadius -= HandleDogEntered;
            LeashedDogObstacle.OnPlayerEnteredDogRadius += HandleDogEntered;
        }

        private void Unsubscribe()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= RefreshPrompt;
                inventory.OnTrashDeposited -= HandleDeposited;
                inventory.OnTrashLost -= HandleDogLost;
                inventory = null;
            }
            LeashedDogObstacle.OnPlayerEnteredDogRadius -= HandleDogEntered;
        }

        private void HandleDeposited(int count)
        {
            if (count > 0) depositedOnce = true;
            RefreshPrompt();
        }

        private void HandleDogEntered()
        {
            heardDogOnce = true;
            RefreshPrompt();
        }

        private void HandleDogLost(List<TrashItemData> lost)
        {
            heardDogOnce = true;
            RefreshPrompt();
        }

        private void RefreshPrompt()
        {
            if (stepTitleText == null || stepBodyText == null) return;

            int carried = inventory != null ? inventory.CarriedCount : 0;
            int maxCarry = inventory != null ? inventory.MaxCarryCapacity : 3;
            int collected = inventory != null ? inventory.CollectedCount : 0;
            int remaining = inventory != null ? inventory.GetRemainingTrashInActiveScene() : 8;
            string key = GameSettingsManager.InteractKey.ToString();

            if (remaining <= 0 && carried > 0)
            {
                currentStep = 5;
                stepTitleText.text = "FINAL STEP: THROW LAST TRASH IN THE BIN -> SEGREGATION PHASE";
                stepBodyText.text = $"Walk up to the Black Plastic Bin (lid auto-opens!) and press [{key}] to enter the Segregation Phase!";
                SetAccent(DoneAccent);
                return;
            }

            if (!depositedOnce && carried < maxCarry && collected < maxCarry)
            {
                currentStep = 1;
                stepTitleText.text = $"TUTORIAL 1 / 4  •  PICK UP TRASH ({carried}/{maxCarry} CARRIED)";
                stepBodyText.text = $"Walk with [WASD] and press [{key}] on the sparkling floor trash to pick it up.";
                SetAccent(StepAccent);
            }
            else if (!depositedOnce)
            {
                currentStep = 2;
                stepTitleText.text = "TUTORIAL 2 / 4  •  PUT TRASH IN THE BLACK BIN";
                stepBodyText.text = $"Walk closer to the Black Plastic Trash Bin (lid opens automatically!) and press [{key}] to throw your trash in.";
                SetAccent(DoneAccent);
            }
            else if (!openedFurnitureOnce && collected < 5)
            {
                currentStep = 3;
                stepTitleText.text = "TUTORIAL 3 / 4  •  SEARCH FURNITURE & WATCH THE GUARD DOG";
                stepBodyText.text = $"Press [{key}] on glowing Cabinets/Fridge for hidden trash. Stay out of the Dog's red ring — getting bitten loses Carried Trash!";
                SetAccent(StepAccent);
            }
            else
            {
                currentStep = 4;
                string dogTip = heardDogOnce
                    ? "The Guard Dog barks inside its red circle and removes your CARRIED trash if it bites you!"
                    : "DOG TUTORIAL: Step near the red circle to hear the Dog bark—if bitten, you lose your CARRIED trash!";
                stepTitleText.text = $"TUTORIAL 4 / 4  •  FINISH COLLECTING -> SEGREGATION PHASE ({remaining} LEFT)";
                stepBodyText.text = $"{dogTip} Bin all remaining trash to start Segregation!";
                SetAccent(StepAccent);
            }
        }

        private void SetAccent(Color c)
        {
            if (accentBar != null) accentBar.color = c;
            if (stepTitleText != null) stepTitleText.color = c;
        }
    }
}
