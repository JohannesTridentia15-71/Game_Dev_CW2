using System.Collections;
using UnityEngine;

public class OpeningCutscene : MonoBehaviour
{
    public static bool PlayOnNextOverworldLoad { get; set; }

    [Header("References")]
    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private ChickenMovement playerMovement;
    [SerializeField] private GameObject blackBackdrop;
    [SerializeField] private float fadeOutDuration = 0.6f;

    [Header("Intro Cutscene Dialogue")]
    [SerializeField] private DialogueLine[] introLines = new[]
    {
        new DialogueLine
        {
            speakerName = "",
            text = ""
        }
    };

    private void Awake()
    {
        // Keep the black screen hidden by default when entering the scene normally
        if (blackBackdrop != null)
            blackBackdrop.SetActive(false);
    }

    private void Start()
    {
        if (!PlayOnNextOverworldLoad) return;
        PlayOnNextOverworldLoad = false;

        if (dialogueBox == null)
            dialogueBox = FindFirstObjectByType<DialogueBox>();

        if (playerMovement == null)
            playerMovement = FindFirstObjectByType<ChickenMovement>();

        if (dialogueBox == null || introLines == null || introLines.Length == 0)
            return;

        if (playerMovement != null)
            playerMovement.canMove = false;

        if (blackBackdrop != null)
            blackBackdrop.SetActive(true);

        dialogueBox.StartDialogue(introLines, OnCutsceneDialogueFinished);
    }

    private void OnCutsceneDialogueFinished()
    {
        if (blackBackdrop != null && blackBackdrop.TryGetComponent(out CanvasGroup cg) && fadeOutDuration > 0f)
        {
            StartCoroutine(FadeOutBackdropRoutine(cg));
        }
        else
        {
            if (blackBackdrop != null)
                blackBackdrop.SetActive(false);

            if (playerMovement != null)
                playerMovement.canMove = true;
        }
    }

    private IEnumerator FadeOutBackdropRoutine(CanvasGroup cg)
    {
        cg.alpha = 1f;
        float elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = 1f - Mathf.Clamp01(elapsed / fadeOutDuration);
            yield return null;
        }

        blackBackdrop.SetActive(false);
        cg.alpha = 1f;

        if (playerMovement != null)
            playerMovement.canMove = true;
    }
}