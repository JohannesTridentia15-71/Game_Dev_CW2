using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    [Header("Scene Transition")]
    [SerializeField] private string sceneName;
    [SerializeField] private float fadeDuration = 1f;

    [Header("Overworld Return Position")]
    [Tooltip("Check this on overworld doors entering buildings so the player exits back outside this door.")]
    [SerializeField] private bool saveReturnPosition = false;
    [SerializeField] private Vector2 exitOffset = new Vector2(0f, -1.2f);

    [Header("Optional Progression Lock")]
    [SerializeField] private bool requireResolvedAnimal = false;
    [SerializeField] private AnimalType requiredAnimal = AnimalType.Rooster;
    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private string blockedSpeakerName = "";
    [TextArea(2, 3)]
    [SerializeField] private string[] blockedLines = new[]
    {
        "I shouldn't head upstairs before talking to the Rooster and finishing my training!"
    };
    [Tooltip("Optional pushback offset so the player steps clear of the trigger after closing the message")]
    [SerializeField] private Vector2 blockedPushbackOffset = new Vector2(0f, -0.6f);

    public static bool HasSavedReturnPosition { get; private set; }
    public static string SavedReturnSceneName { get; private set; }
    public static Vector3 SavedReturnPosition { get; private set; }

    public static bool TryConsumeReturnPosition(string currentSceneName, out Vector3 position)
    {
        if (HasSavedReturnPosition && SavedReturnSceneName == currentSceneName)
        {
            HasSavedReturnPosition = false;
            position = SavedReturnPosition;
            return true;
        }

        position = Vector3.zero;
        return false;
    }

    public static void ClearReturnPosition()
    {
        HasSavedReturnPosition = false;
        SavedReturnSceneName = null;
    }

    private float alpha;
    private bool transitioning;
    private bool showingBlockedMessage;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (transitioning || showingBlockedMessage || !other.CompareTag("Player")) return;

        other.TryGetComponent(out ChickenMovement player);

        // Check whether the required encounter (e.g., Rooster tutorial) has been completed
        if (requireResolvedAnimal && IsAnimalStillUnvisited())
        {
            HandleBlockedTransition(other, player);
            return;
        }

        if (player != null)
            player.canMove = false;

        if (StoryManager.Instance != null)
            StoryManager.Instance.HasSavedOverworldPosition = false;

        if (saveReturnPosition)
        {
            SavedReturnSceneName = SceneManager.GetActiveScene().name;
            SavedReturnPosition = transform.position + (Vector3)exitOffset;
            HasSavedReturnPosition = true;
        }

        StartCoroutine(FadeAndLoad());
    }

    private bool IsAnimalStillUnvisited()
    {
        if (StoryManager.Instance == null) return false;
        return StoryManager.Instance.GetAnimalState(requiredAnimal) == EncounterOutcome.Unvisited;
    }

    private void HandleBlockedTransition(Collider2D playerCollider, ChickenMovement player)
    {
        if (dialogueBox == null)
            dialogueBox = FindFirstObjectByType<DialogueBox>();

        // Nudge the chicken slightly back from the doorway so they aren't standing inside the trigger
        Vector3 pushedPos = playerCollider.transform.position + (Vector3)blockedPushbackOffset;
        playerCollider.transform.position = pushedPos;
        if (playerCollider.TryGetComponent(out Rigidbody2D rb))
            rb.position = pushedPos;

        if (dialogueBox != null && blockedLines != null && blockedLines.Length > 0)
        {
            showingBlockedMessage = true;
            if (player != null)
                player.canMove = false;

            dialogueBox.StartDialogue(blockedSpeakerName, blockedLines, () =>
            {
                showingBlockedMessage = false;
                if (player != null)
                    player.canMove = true;
            });
        }
    }

    private IEnumerator FadeAndLoad()
    {
        transitioning = true;

        while (alpha < 1f)
        {
            alpha += Time.deltaTime / fadeDuration;
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void OnGUI()
    {
        if (alpha <= 0f) return;

        GUI.depth = -1000;
        GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
    }
}