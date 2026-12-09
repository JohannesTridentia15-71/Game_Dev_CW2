using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections;

public enum MadameHenriettePresenceMode
{
    AlwaysPresent,
    OnlyWhenAlive,
    OnlyWhenFallen
}

public class AnimalInteractable : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("Enable for townsfolk/bystanders who never fight and don't map to a combatant's StoryManager state")]
    [SerializeField] private bool isNeutralNPC = false;
    [Tooltip("Enable on Madame Henriette so she becomes a memorial after the midgame Eagle attack")]
    [SerializeField] private bool isMadameHenriette = false;
    [SerializeField] private MadameHenriettePresenceMode henriettePresenceMode = MadameHenriettePresenceMode.AlwaysPresent;
    [SerializeField] private AnimalType animalType = AnimalType.Pig;
    [SerializeField] private string speakerName = "Truff";

    [Header("Visuals & Defeated Gravestone")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite normalAnimalSprite;
    [SerializeField] private Sprite gravestoneSprite;
    [SerializeField] private string gravestoneSpeakerName = "Gravestone";
    [SerializeField] private bool disableColliderWhenDefeated = false;

    [Header("Pre-Encounter / Neutral Dialogue by Pride Tier")]
    [Tooltip("Pride 0-1 (Humble) — also used as default dialogue for Neutral NPCs")]
    [TextArea(2, 4)]
    [SerializeField] private string[] humbleLines = new[]
    {
        "*Snort snort!* Hey there, little egg! Smell that? Fresh truffles under the oak!",
        "Care for a friendly spar in the pen?"
    };

    [Tooltip("Pride 2-3 (Proud) — optional for Neutral NPCs (falls back to Humble Lines if empty)")]
    [TextArea(2, 4)]
    [SerializeField] private string[] proudLines = new[]
    {
        "*Snort...* Word travels fast around the farm. You've been throwing your weight around.",
        "Think you're big enough to push me around too?"
    };

    [Tooltip("Pride 4-5 (Arrogant) — optional for Neutral NPCs (falls back to Humble Lines if empty)")]
    [TextArea(2, 4)]
    [SerializeField] private string[] arrogantLines = new[]
    {
        "*Backs away nervously* Look at the size of you... Everyone's talking about what you did.",
        "Stay back—I won't go down without a fight!"
    };

    [Header("Rooster Tutorial Skip (On Replay)")]
    [TextArea(2, 4)]
    [SerializeField] private string[] roosterReplaySkipLines = new[]
    {
        "Back for another go, kid? You already know the ropes—want to spar anyway or head straight out?"
    };
    [SerializeField] private string fightTutorialChoiceLabel = "Fight Tutorial";
    [SerializeField] private string skipTutorialChoiceLabel = "Skip Tutorial";
    [TextArea(2, 3)]
    [SerializeField] private string[] roosterSkippedLines = new[]
    {
        "Alright then! Go say hello to Madame Henriette before heading out into the yard."
    };

    [Header("Midgame Heartbreak Dialogue")]
    [TextArea(2, 4)]
    [SerializeField] private string[] roosterHeartbrokenLines = new[]
    {
        "Chin up, kid! Wingston may have taken Madame Henriette, but he hasn't broken your spirit.",
        "Focus on my crow and steady your heart—let's train until your strength comes back!"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] heartbrokenRefuseFightLines = new[]
    {
        "...You look completely broken right now. I'm not fighting you like this—go talk to the Rooster."
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] roosterInsistFirstLines = new[]
    {
        "Give up?! Madame Henriette didn't believe in you just so you'd fold at the first storm!",
        "Come on—stand up and train with me. Will you keep going?"
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] roosterInsistFinalLines = new[]
    {
        "Listen to me carefully—this is the last time I'm asking. If you walk away now, it's over.",
        "For Madame Henriette, and for the whole farm... please, keep going!"
    };

    [SerializeField] private string keepGoingChoiceLabel = "Keep Going";
    [SerializeField] private string giveUpChoiceLabel = "Give Up";
    [SerializeField] private string gameOverSceneName = "GameOver";
    [Tooltip("Hook your Rooster Rhythm Training Minigame starter here")]
    public UnityEvent onStartRoosterTraining;

    [Header("Post-Encounter Dialogue (Combatants Only)")]
    [TextArea(2, 4)]
    [SerializeField] private string[] befriendedLines = new[]
    {
        "*Snort!* Good to see you again, partner! My Truffle Charm is with you."
    };

    [TextArea(2, 4)]
    [SerializeField] private string[] gravestoneLines = new[]
    {
        "Here lies Truff. Loved the oak shade and fresh truffles.",
        "A wooden marker stands where they used to graze."
    };

    [Header("Scene & UI References")]
    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private string combatSceneName = "Combat";
    [SerializeField] private bool startBattleAfterDialogue = true;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private bool playerInRange;
    private bool isStartingEncounter;
    private bool isDefeatedFrozen;
    private Transform playerTransform;
    private ChickenMovement cachedPlayer;
    private NPCWander npcWander;
    private EagleWander eagleWander;
    private Rigidbody2D rb;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (normalAnimalSprite == null && spriteRenderer != null)
            normalAnimalSprite = spriteRenderer.sprite;

        npcWander = GetComponentInParent<NPCWander>();
        if (npcWander == null)
            npcWander = GetComponentInChildren<NPCWander>();

        eagleWander = GetComponentInParent<EagleWander>();
        if (eagleWander == null)
            eagleWander = GetComponentInChildren<EagleWander>();

        rb = GetComponentInParent<Rigidbody2D>();
        if (rb == null)
            rb = GetComponentInChildren<Rigidbody2D>();
    }

    private void OnEnable()
    {
        isStartingEncounter = false;
        playerInRange = false;
        playerTransform = null;
        cachedPlayer = null;

        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnAnimalResolved += HandleAnimalResolved;
            StoryManager.Instance.OnStatsChanged += RefreshVisualState;
        }
    }

    private void Start()
    {
        RefreshVisualState();
        if (dialogueBox == null)
            dialogueBox = FindFirstObjectByType<DialogueBox>();

        if (!isNeutralNPC
            && animalType == AnimalType.Rooster
            && StoryManager.Instance != null
            && StoryManager.Instance.PendingRoosterPostTutorialDialogue)
        {
            StoryManager.Instance.PendingRoosterPostTutorialDialogue = false;
            StartCoroutine(AutoTriggerRoosterTutorialDialogueNextFrame());
        }
    }

    private IEnumerator AutoTriggerRoosterTutorialDialogueNextFrame()
    {
        yield return null;
        TriggerInteraction();
    }

    private void OnDisable()
    {
        playerInRange = false;
        playerTransform = null;
        cachedPlayer = null;

        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnAnimalResolved -= HandleAnimalResolved;
            StoryManager.Instance.OnStatsChanged -= RefreshVisualState;
        }
    }

    private void HandleAnimalResolved(AnimalType resolvedAnimal, EncounterOutcome outcome)
    {
        if ((!isNeutralNPC && resolvedAnimal == animalType) || isMadameHenriette)
            RefreshVisualState();
    }

    public void RefreshVisualState()
    {
        if (isMadameHenriette)
        {
            bool henrietteFallen = StoryManager.Instance != null && StoryManager.Instance.HasTriggeredMidpointTragedy;

            if (henriettePresenceMode == MadameHenriettePresenceMode.OnlyWhenAlive)
            {
                gameObject.SetActive(!henrietteFallen);
                return;
            }

            if (henriettePresenceMode == MadameHenriettePresenceMode.OnlyWhenFallen)
            {
                gameObject.SetActive(henrietteFallen);
                if (!henrietteFallen) return;
            }

            if (henrietteFallen)
                FreezeAsGravestone();

            if (spriteRenderer != null)
            {
                if (henrietteFallen && gravestoneSprite != null)
                    spriteRenderer.sprite = gravestoneSprite;
                else if (normalAnimalSprite != null)
                    spriteRenderer.sprite = normalAnimalSprite;
            }
            return;
        }

        if (isNeutralNPC)
        {
            if (spriteRenderer != null && normalAnimalSprite != null)
                spriteRenderer.sprite = normalAnimalSprite;
            return;
        }

        EncounterOutcome outcome = StoryManager.Instance != null
            ? StoryManager.Instance.GetAnimalState(animalType)
            : EncounterOutcome.Unvisited;

        bool isDefeated = outcome == EncounterOutcome.Defeated;

        if (isDefeated)
            FreezeAsGravestone();

        if (spriteRenderer != null)
        {
            if (isDefeated && gravestoneSprite != null)
                spriteRenderer.sprite = gravestoneSprite;
            else if (normalAnimalSprite != null)
                spriteRenderer.sprite = normalAnimalSprite;
        }

        if (isDefeated && disableColliderWhenDefeated)
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }
    }

    private void Update()
    {
        bool isTalking = dialogueBox != null && dialogueBox.IsOpen;
        bool shouldPause = isTalking || isStartingEncounter;

        if (!isDefeatedFrozen && npcWander != null && npcWander.enabled == shouldPause)
        {
            npcWander.enabled = !shouldPause;
            if (shouldPause && rb != null)
                rb.linearVelocity = Vector2.zero;
        }

        if (!isDefeatedFrozen && eagleWander != null)
        {
            eagleWander.SetPaused(shouldPause);
        }

        if (isStartingEncounter || !playerInRange) return;
        if (isTalking || (dialogueBox != null && dialogueBox.WasClosedThisFrame)) return;
        if (RoosterRhythmMinigame.IsMinigameOpen) return;
        if (RelationshipBookUI.IsBookOpen) return;

        if (Input.GetKeyDown(interactKey))
        {
            TriggerInteraction();
        }
    }

    private void TriggerInteraction()
    {
        if (isStartingEncounter) return;

        bool isHeartbroken = StoryManager.Instance != null && StoryManager.Instance.IsHeartbroken;

        // 1. Madame Henriette memorial after midgame tragedy
        if (isMadameHenriette && StoryManager.Instance != null && StoryManager.Instance.HasTriggeredMidpointTragedy)
        {
            string memorialSpeaker = !string.IsNullOrWhiteSpace(gravestoneSpeakerName) ? gravestoneSpeakerName : speakerName;
            if (dialogueBox != null)
                dialogueBox.StartDialogue(memorialSpeaker, gravestoneLines);
            return;
        }

        // 2. Neutral NPCs
        if (isNeutralNPC)
        {
            string[] neutralLines = GetPrideScaledDialogue();
            if (dialogueBox != null)
            {
                dialogueBox.StartDialogue(speakerName, neutralLines, onComplete: () =>
                {
                    if (StoryManager.Instance != null)
                        StoryManager.Instance.MarkAnimalVisited(animalType);
                });
            }
            else if (StoryManager.Instance != null)
            {
                StoryManager.Instance.MarkAnimalVisited(animalType);
            }
            return;
        }

        // 3. Rooster training trigger while heartbroken (with 3-chance Keep Going / Give Up choice)
        if (isHeartbroken && animalType == AnimalType.Rooster)
        {
            PromptRoosterHeartbreakChoice(0);
            return;
        }

        EncounterOutcome outcome = StoryManager.Instance != null
            ? StoryManager.Instance.GetAnimalState(animalType)
            : EncounterOutcome.Unvisited;

        bool alreadyResolved = outcome != EncounterOutcome.Unvisited;

        // 4. Other unvisited combatants refuse to fight until you train with the Rooster
        if (isHeartbroken && !alreadyResolved)
        {
            if (dialogueBox != null)
                dialogueBox.StartDialogue(speakerName, heartbrokenRefuseFightLines);
            return;
        }

        // 4b. Offer to skip the Rooster tutorial on subsequent playthroughs
        if (animalType == AnimalType.Rooster
            && !alreadyResolved
            && StoryManager.Instance != null
            && StoryManager.Instance.HasCompletedRoosterTutorial
            && dialogueBox != null)
        {
            dialogueBox.StartDialogueWithChoices(
                speakerName,
                roosterReplaySkipLines,
                fightTutorialChoiceLabel,
                () =>
                {
                    if (startBattleAfterDialogue)
                        BeginCombatEncounter();
                },
                skipTutorialChoiceLabel,
                () =>
                {
                    StoryManager.Instance.SkipRoosterTutorial();
                    if (roosterSkippedLines != null && roosterSkippedLines.Length > 0)
                        dialogueBox.StartDialogue(speakerName, roosterSkippedLines);
                }
            );
            return;
        }

        string[] linesToPlay = GetDialogueForCurrentState(outcome);
        string activeSpeaker = (outcome == EncounterOutcome.Defeated && !string.IsNullOrWhiteSpace(gravestoneSpeakerName))
            ? gravestoneSpeakerName
            : speakerName;

        if (dialogueBox != null)
        {
            dialogueBox.StartDialogue(activeSpeaker, linesToPlay, onComplete: () =>
            {
                if (!alreadyResolved && startBattleAfterDialogue)
                    BeginCombatEncounter();
            });
        }
        else if (!alreadyResolved && startBattleAfterDialogue)
        {
            BeginCombatEncounter();
        }
    }

    private string[] GetDialogueForCurrentState(EncounterOutcome outcome)
    {
        if (outcome == EncounterOutcome.Befriended)
            return befriendedLines;

        if (outcome == EncounterOutcome.Defeated)
            return gravestoneLines;

        if (StoryManager.Instance != null)
        {
            BattleRelationshipModifiers relMods = StoryManager.Instance.GetBattleModifiersFor(animalType);
            if (relMods.hasActiveRule && relMods.overworldDialogueLines != null && relMods.overworldDialogueLines.Length > 0)
            {
                return relMods.overworldDialogueLines;
            }
        }

        return GetPrideScaledDialogue();
    }

    private string[] GetPrideScaledDialogue()
    {
        PrideTier tier = StoryManager.Instance != null
            ? StoryManager.Instance.GetPrideTier()
            : PrideTier.Low;

        if (tier == PrideTier.High && arrogantLines != null && arrogantLines.Length > 0)
            return arrogantLines;

        if (tier == PrideTier.Medium && proudLines != null && proudLines.Length > 0)
            return proudLines;

        return humbleLines;
    }

    private void BeginCombatEncounter()
    {
        if (isStartingEncounter) return;
        isStartingEncounter = true;

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;
        }

        Vector3 returnPos = playerTransform != null ? playerTransform.position : transform.position;

        if (StoryManager.Instance != null)
            StoryManager.Instance.StartEncounter(animalType, returnPos);

        if (Application.CanStreamedLevelBeLoaded(combatSceneName))
            SceneManager.LoadScene(combatSceneName);
        else
            Debug.Log($"Starting encounter with {animalType} (Add {combatSceneName} to Build Settings).");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            playerTransform = other.transform;
            cachedPlayer = other.GetComponent<ChickenMovement>();
            if (cachedPlayer != null)
                cachedPlayer.RegisterInteractableInRange(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            playerTransform = null;
            if (cachedPlayer != null)
            {
                cachedPlayer.RegisterInteractableInRange(false);
                cachedPlayer = null;
            }
        }
    }

    private void PromptRoosterHeartbreakChoice(int giveUpAttempts)
    {
        if (dialogueBox == null)
        {
            onStartRoosterTraining?.Invoke();
            return;
        }

        string[] lines = giveUpAttempts switch
        {
            0 => roosterHeartbrokenLines,
            1 => roosterInsistFirstLines,
            _ => roosterInsistFinalLines
        };

        dialogueBox.StartDialogueWithChoices(
            speakerName,
            lines,
            keepGoingChoiceLabel,
            () => onStartRoosterTraining?.Invoke(),
            giveUpChoiceLabel,
            () => HandleRoosterGiveUpSelected(giveUpAttempts)
        );
    }

    private void HandleRoosterGiveUpSelected(int previousAttempts)
    {
        int nextAttempt = previousAttempts + 1;
        if (nextAttempt <= 2)
        {
            PromptRoosterHeartbreakChoice(nextAttempt);
            return;
        }

        if (StoryManager.Instance != null)
            StoryManager.Instance.TriggerGaveUpEnding();

        if (Application.CanStreamedLevelBeLoaded(gameOverSceneName))
            SceneManager.LoadScene(gameOverSceneName);
        else
            Debug.LogWarning($"Game Over (Gave Up)! Add '{gameOverSceneName}' to Build Settings.");
    }

    private void FreezeAsGravestone()
    {
        isDefeatedFrozen = true;

        if (npcWander != null)
            npcWander.enabled = false;

        if (eagleWander != null)
        {
            eagleWander.SetPaused(true);
            eagleWander.enabled = false;
        }

        if (TryGetComponent(out Animator anim))
            anim.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Static;
        }

        if (spriteRenderer != null)
            spriteRenderer.flipX = false;
    }
}