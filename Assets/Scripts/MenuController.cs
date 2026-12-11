using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Used by MainMenu and GameOver scenes (buttons + result display).</summary>
public class MenuController : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject instructionsPanel;
    public Text resultText, scoreText, detailText;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (instructionsPanel != null) instructionsPanel.SetActive(false);

        if (resultText != null)
        {
            resultText.text = GameResult.won ? "YOU ESCAPED!" : "GAME OVER";
            resultText.color = GameResult.won ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.85f, 0.05f, 0.05f);
        }
        if (scoreText != null) scoreText.text = "FINAL SCORE: " + GameResult.score;
        if (detailText != null)
        {
            int m = Mathf.FloorToInt(GameResult.timeLeft / 60f);
            int s = Mathf.FloorToInt(GameResult.timeLeft % 60f);
            detailText.text = GameResult.reason + "\nKeys: " + GameResult.keys + "/3    Time left: " + m.ToString("00") + ":" + s.ToString("00");
        }
    }

    public void Play() { SceneManager.LoadScene("Gameplay"); }
    public void Restart() { SceneManager.LoadScene("Gameplay"); }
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
