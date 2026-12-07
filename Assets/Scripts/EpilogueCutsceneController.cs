using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EpilogueCutsceneController : MonoBehaviour
{
    [Serializable]
    public class CutsceneDialogueLine
    {
        public string speakerName = "Narrator";
        [TextArea(2, 4)] public string line;
    }

    [Serializable]
    public class EndingCutsceneData
    {
        public GameEnding ending;
        public List<CutsceneDialogueLine> lines = new List<CutsceneDialogueLine>();
    }

    [Header("References")]
    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private string gameOverSceneName = "GameOver";

    [Header("Cutscene Scripts per Eagle Ending")]
    [SerializeField] private List<EndingCutsceneData> endingCutscenes = new List<EndingCutsceneData>();

    private List<CutsceneDialogueLine> activeLines;
    private int currentLineIndex;

    private void Start()
    {
        Time.timeScale = 1f;

        if (dialogueBox == null)
            dialogueBox = FindFirstObjectByType<DialogueBox>();

        GameEnding activeEnding = StoryManager.Instance != null
            ? StoryManager.Instance.CurrentEnding
            : GameEnding.Win_LowPride_BarnParty;

        EndingCutsceneData data = endingCutscenes.Find(e => e.ending == activeEnding);

        activeLines = (data != null && data.lines != null && data.lines.Count > 0)
            ? data.lines
            : GetFallbackLines(activeEnding);

        currentLineIndex = 0;
        PlayNextLine();
    }

    private void PlayNextLine()
    {
        if (dialogueBox == null || activeLines == null || currentLineIndex >= activeLines.Count)
        {
            LoadGameOverScene();
            return;
        }

        CutsceneDialogueLine entry = activeLines[currentLineIndex];
        currentLineIndex++;

        dialogueBox.StartDialogue(
            entry.speakerName,
            new[] { entry.line },
            onComplete: PlayNextLine
        );
    }

    private void LoadGameOverScene()
    {
        if (Application.CanStreamedLevelBeLoaded(gameOverSceneName))
            SceneManager.LoadScene(gameOverSceneName);
        else
            Debug.LogWarning($"Add '{gameOverSceneName}' to Build Settings!");
    }

    private List<CutsceneDialogueLine> GetFallbackLines(GameEnding ending)
    {
        return ending switch
        {
            GameEnding.Win_LowPride_BarnParty => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Narrator", line = "With Wingston Churchill defeated, peace finally returns to the barnyard." },
                new CutsceneDialogueLine { speakerName = "Rooster", line = "You fought with heart, kid—and never let pride cloud your head!" },
                new CutsceneDialogueLine { speakerName = "Narrator", line = "United in friendship, the entire farm gathers in the barn to celebrate together." }
            },
            GameEnding.Win_MediumPride_HoardFood => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Narrator", line = "Wingston Churchill falls, leaving the farm's grain stores unguarded." },
                new CutsceneDialogueLine { speakerName = "Inner Voice", line = "I earned this victory. Why share the harvest with anyone else?" },
                new CutsceneDialogueLine { speakerName = "Narrator", line = "Driven by growing pride, you hoard the grain—ruling the coop with a full belly and few true friends." }
            },
            GameEnding.Win_HighPride_ShotByGustav => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Narrator", line = "Towering with arrogance after defeating Wingston, you strut boldly across the open yard." },
                new CutsceneDialogueLine { speakerName = "Gustav", line = "What in tarnation is that giant bird doing in my yard?! Get my rifle!" },
                new CutsceneDialogueLine { speakerName = "Narrator", line = "A sharp crack echoes from the farmhouse porch—pride had made you too big to hide." }
            },
            GameEnding.Befriend_LowPride_EagleRepents => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Wingston Churchill", line = "...Why spare me, little egg? After everything I did to this farm?" },
                new CutsceneDialogueLine { speakerName = "Narrator", line = "Moved by your kindness and the bonds you built across the barnyard, Wingston lowers his talons." },
                new CutsceneDialogueLine { speakerName = "Wingston Churchill", line = "From this day on, the skies above this farm are under my protection." }
            },
            GameEnding.Befriend_MediumPride_UnstableTruce => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Wingston Churchill", line = "You have spirit, I'll grant you that. Keep your coop in line, and I'll stay out of the yard." },
                new CutsceneDialogueLine { speakerName = "Narrator", line = "An uneasy truce settles over the farm—quiet for now, yet balanced on a razor's edge." }
            },
            GameEnding.Befriend_HighPride_KilledByEagle => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Inner Voice", line = "Even the mighty Wingston bows before me now. Nothing on this farm can touch me." },
                new CutsceneDialogueLine { speakerName = "Wingston Churchill", line = "Foolish bird. You never learned when to keep your guard up." },
                new CutsceneDialogueLine { speakerName = "Narrator", line = "The moment you turn your back, Wingston strikes—proving that pride always comes before a fall." }
            },
            _ => new List<CutsceneDialogueLine>
            {
                new CutsceneDialogueLine { speakerName = "Narrator", line = "Your journey on the farm has come to an end." }
            }
        };
    }
}