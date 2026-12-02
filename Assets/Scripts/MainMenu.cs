using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string overworldSceneName = "victorsample";

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneTransition.ClearReturnPosition();

        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.ResetStoryState();
        }

        OpeningCutscene.PlayOnNextOverworldLoad = true;
        SceneManager.LoadScene(overworldSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}