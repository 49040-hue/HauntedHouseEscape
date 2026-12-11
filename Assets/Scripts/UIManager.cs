using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Updates all gameplay UI: health bar, keys, timer, battery, messages, pause panel.</summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public Image healthFillImage;
    public Text healthText, keyText, timerText, messageText, hintText, batteryText;
    public Image damageFlash;
    public GameObject pausePanel;

    float msgTimer, flashAlpha;
    bool paused;

    void Awake()
    {
        Instance = this;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (messageText != null) messageText.text = "";
        if (hintText != null) hintText.text = "";
    }

    void Update()
    {
        if (msgTimer > 0f)
        {
            msgTimer -= Time.unscaledDeltaTime;
            if (msgTimer <= 0f) messageText.text = "";
        }
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 1.5f);
        if (damageFlash != null) damageFlash.color = new Color(0.7f, 0f, 0f, flashAlpha);
    }

    public void UpdateHealth(float normalized)
    {
        normalized = Mathf.Clamp01(normalized);
        RectTransform rt = healthFillImage.rectTransform;
        rt.anchorMax = new Vector2(normalized, 1f);
        healthFillImage.color = Color.Lerp(new Color(0.85f, 0.1f, 0.1f), new Color(0.2f, 0.8f, 0.2f), normalized);
        healthText.text = Mathf.RoundToInt(normalized * 100f).ToString();
    }

    public void UpdateKeys(int collected, int total) { keyText.text = "KEYS: " + collected + "/" + total; }

    public void UpdateTimer(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        timerText.text = "TIME " + m.ToString("00") + ":" + s.ToString("00");
        timerText.color = seconds < 30f ? new Color(1f, 0.2f, 0.2f) : Color.white;
    }

    public void UpdateBattery(float normalized) { batteryText.text = "BATTERY: " + Mathf.RoundToInt(normalized * 100f) + "%"; }

    public void ShowMessage(string text, float seconds)
    {
        messageText.text = text;
        msgTimer = seconds;
    }

    public void SetHint(string text) { if (hintText != null && hintText.text != text) hintText.text = text; }

    public void FlashDamage() { flashAlpha = 0.6f; }

    public void TogglePause()
    {
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        pausePanel.SetActive(paused);
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }
}
