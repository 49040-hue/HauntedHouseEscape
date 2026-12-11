using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Used by the menu and result scenes (buttons + result display).</summary>
public class MenuController : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject instructionsPanel;
    public Text resultText, scoreText, detailText;
    public Text progressText;
    public Button nextLevelButton;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (instructionsPanel != null) instructionsPanel.SetActive(false);

        if (resultText != null)
        {
            bool finalLevel = GameResult.levelNumber >= 3;
            resultText.text = GameResult.won
                ? (finalLevel ? "YOU ESCAPED!" : "LEVEL " + GameResult.levelNumber + " COMPLETE")
                : "GAME OVER";
            resultText.color = GameResult.won ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.85f, 0.05f, 0.05f);
        }
        if (scoreText != null) scoreText.text = "FINAL SCORE: " + GameResult.score;
        if (detailText != null)
        {
            int m = Mathf.FloorToInt(GameResult.timeLeft / 60f);
            int s = Mathf.FloorToInt(GameResult.timeLeft % 60f);
            detailText.text = GameResult.levelName + "\n" + GameResult.reason + "\nKeys: " +
                GameResult.keys + "/" + GameResult.totalKeys + "    Time left: " + m.ToString("00") + ":" + s.ToString("00");
        }
        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(GameResult.won && GameResult.levelNumber < 3);
        if (progressText != null)
            progressText.text = "Highest unlocked: LEVEL " + Mathf.Clamp(PlayerPrefs.GetInt(LevelConfig.HighestUnlockedLevelKey, 1), 1, 3);
    }

    public void Play() { SceneManager.LoadScene("Level1"); }
    public void Continue()
    {
        int level = Mathf.Clamp(PlayerPrefs.GetInt(LevelConfig.HighestUnlockedLevelKey, 1), 1, 3);
        SceneManager.LoadScene("Level" + level);
    }

    public void NextLevel()
    {
        if (GameResult.levelNumber >= 3) return;
        SceneManager.LoadScene("Level" + (GameResult.levelNumber + 1));
    }

    public void Restart()
    {
        SceneManager.LoadScene(string.IsNullOrEmpty(GameResult.levelScene) ? "Gameplay" : GameResult.levelScene);
    }
    public void LoadMainMenu() { SceneManager.LoadScene("MainMenu"); }
    public void ShowInstructions() { mainPanel.SetActive(false); instructionsPanel.SetActive(true); }
    public void HideInstructions() { instructionsPanel.SetActive(false); mainPanel.SetActive(true); }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
