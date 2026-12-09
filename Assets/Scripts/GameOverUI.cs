using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameOverUI : MonoBehaviour
{
    [Serializable]
    public class EndingSummaryData
    {
        public GameEnding ending;
        public Sprite endingSprite;
        public string endingNumberHeader; // e.g. "ENDING 1 / 8 — BARNYARD CELEBRATION"
        [TextArea(2, 4)] public string outcomeDescription;
    }

    [Header("UI References")]
    [SerializeField] private Image endingImage;
    [SerializeField] private Sprite defaultEndingSprite;
    [SerializeField] private TMP_Text endingNumberText;
    [SerializeField] private TMP_Text outcomeDescriptionText;
    [SerializeField] private Button mainMenuButton;

    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Ending Artwork & Descriptions")]
    [SerializeField] private List<EndingSummaryData> endingSummaries = new List<EndingSummaryData>();

    [Header("Debug Testing")]
    [Tooltip("Enable to preview a specific ending when launching the GameOver scene directly.")]
    [SerializeField] private bool useDebugEnding = false;
    [SerializeField] private GameEnding debugEnding = GameEnding.Win_LowPride_BarnParty;

    private void Start()
    {
        Time.timeScale = 1f;

        GameEnding finalEnding = useDebugEnding
            ? debugEnding
            : (StoryManager.Instance != null ? StoryManager.Instance.CurrentEnding : GameEnding.GameOverLostFight);

        DisplayEnding(finalEnding);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying && useDebugEnding)
        {
            DisplayEnding(debugEnding);
        }
    }
#endif

    private void DisplayEnding(GameEnding ending)
    {
        EndingSummaryData custom = endingSummaries.Find(e => e.ending == ending);

        // 1. Set the ending image (falls back to defaultEndingSprite if none assigned)
        if (endingImage != null)
        {
            Sprite targetSprite = (custom != null && custom.endingSprite != null)
                ? custom.endingSprite
                : defaultEndingSprite;

            endingImage.sprite = targetSprite;
            endingImage.gameObject.SetActive(targetSprite != null);
        }

        // 2. Use custom header/description if provided in the Inspector
        if (custom != null && !string.IsNullOrWhiteSpace(custom.endingNumberHeader))
        {
            if (endingNumberText != null) endingNumberText.text = custom.endingNumberHeader;
            if (outcomeDescriptionText != null) outcomeDescriptionText.text = custom.outcomeDescription;
            return;
        }

        // 3. Default text for all 8 endings
        (string header, string desc) = ending switch
        {
            GameEnding.Win_LowPride_BarnParty => (
                "ENDING 1 / 8 — BARNYARD CELEBRATION",
                "You defeated Wingston Churchill while staying humble. United in friendship, the entire farm throws a feast in your honor."
            ),
            GameEnding.Win_MediumPride_HoardFood => (
                "ENDING 2 / 8 — THE HOARDER'S COOP",
                "You defeated Wingston Churchill, but your growing pride led you to hoard the farm's food for yourself."
            ),
            GameEnding.Win_HighPride_ShotByGustav => (
                "ENDING 3 / 8 — ICARUS OF THE BARNYARD",
                "Swollen with pride after defeating Wingston, you marched openly into the yard—and were shot by Farmer Gustav."
            ),
            GameEnding.Befriend_LowPride_EagleRepents => (
                "ENDING 4 / 8 — TRUE PEACEMAKER",
                "Your humility and kindness melted Wingston's heart. He repented for his attacks and swore to protect the farm."
            ),
            GameEnding.Befriend_MediumPride_UnstableTruce => (
                "ENDING 5 / 8 — UNSTABLE TRUCE",
                "You struck an uneasy peace with Wingston Churchill. The farm is safe for now, though tension lingers in the air."
            ),
            GameEnding.Befriend_HighPride_KilledByEagle => (
                "ENDING 6 / 8 — BETRAYED BY PRIDE",
                "Blinded by arrogance, you trusted Wingston Churchill—only for the eagle to strike you down the moment your guard dropped."
            ),
            GameEnding.GameOverGaveUp => (
                "ENDING 7 / 8 — BROKEN SPIRIT",
                "Overcome by grief after losing Madame Henriette, you gave up on your training and abandoned the farm."
            ),
            _ => (
                "ENDING 8 / 8 — CRACKED SHELL",
                "You ran out of lives before you could save the barnyard from Wingston Churchill."
            )
        };

        if (endingNumberText != null) endingNumberText.text = header;
        if (outcomeDescriptionText != null) outcomeDescriptionText.text = desc;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        if (StoryManager.Instance != null)
            StoryManager.Instance.ResetStoryState();

        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
        else
            Debug.LogWarning($"Add '{mainMenuSceneName}' to Build Settings!");
    }
}