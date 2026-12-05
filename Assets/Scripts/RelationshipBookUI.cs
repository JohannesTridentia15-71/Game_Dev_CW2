using UnityEngine;
using UnityEngine.UI;

public class RelationshipBookUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject bookPanel;
    [SerializeField] private GameObject hudBookButton;
    [SerializeField] private Button closeButton;

    [Header("Controls")]
    [SerializeField] private KeyCode toggleKey = KeyCode.B;

    public static bool IsBookOpen { get; private set; }

    private void Start()
    {
        if (bookPanel != null)
            bookPanel.SetActive(false);

        IsBookOpen = false;

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseBook);
        }

        if (hudBookButton != null)
        {
            Button btn = hudBookButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(ToggleBook);
            }
        }

        RefreshHudButton();
    }

    private void OnEnable()
    {
        if (StoryManager.Instance != null)
            StoryManager.Instance.OnAnimalResolved += HandleAnimalResolved;
    }

    private void OnDisable()
    {
        if (StoryManager.Instance != null)
            StoryManager.Instance.OnAnimalResolved -= HandleAnimalResolved;
    }

    private void HandleAnimalResolved(AnimalType animal, EncounterOutcome outcome)
    {
        RefreshHudButton();

        // Automatically pop open the book right after Madame Henriette gives it to you
        if (animal == AnimalType.MadameHenriette && outcome == EncounterOutcome.Visited)
        {
            OpenBook();
        }
    }

    private void Update()
    {
        bool unlocked = StoryManager.Instance != null && StoryManager.Instance.HasRelationshipBook;
        if (!unlocked) return;
        if (RoosterRhythmMinigame.IsMinigameOpen) return;

        if (Input.GetKeyDown(toggleKey))
        {
            ToggleBook();
        }
        else if (IsBookOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseBook();
        }
    }

    public void ToggleBook()
    {
        if (IsBookOpen) CloseBook();
        else OpenBook();
    }

    public void OpenBook()
    {
        if (bookPanel == null) return;
        bookPanel.SetActive(true);
        IsBookOpen = true;
    }

    public void CloseBook()
    {
        if (bookPanel != null)
            bookPanel.SetActive(false);
        IsBookOpen = false;
    }

    private void RefreshHudButton()
    {
        if (hudBookButton == null) return;
        bool unlocked = StoryManager.Instance != null && StoryManager.Instance.HasRelationshipBook;
        hudBookButton.SetActive(unlocked);
    }
}