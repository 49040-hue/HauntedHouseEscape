using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Stores the result so the GameOver scene can display it.</summary>
public static class GameResult
{
    public static bool won;
    public static int score;
    public static int keys;
    public static float timeLeft;
    public static string reason = "";
}

/// <summary>Controls health, keys, timer and win/lose states.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Rules")]
    public int totalKeys = 3;
    public float maxHealth = 100f;
    public float timeLimit = 300f;

    public float Health { get; private set; }
    public int KeysCollected { get; private set; }
    public float TimeLeft { get; private set; }
    public bool IsGameOver { get; private set; }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Start()
    {
        Health = maxHealth;
        TimeLeft = timeLimit;
        KeysCollected = 0;
        var ui = UIManager.Instance;
        ui.UpdateHealth(1f);
        ui.UpdateKeys(0, totalKeys);
        ui.UpdateTimer(TimeLeft);
        ui.ShowMessage("Find the " + totalKeys + " keys and escape!", 5f);
    }

    void Update()
    {
        if (IsGameOver) return;
        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            Lose("Time ran out!");
        }
        UIManager.Instance.UpdateTimer(TimeLeft);
    }

    public void CollectKey()
    {
        if (IsGameOver) return;
        KeysCollected++;
        UIManager.Instance.UpdateKeys(KeysCollected, totalKeys);
        if (KeysCollected >= totalKeys)
        {
            if (DoorController.Instance != null) DoorController.Instance.Unlock();
            UIManager.Instance.ShowMessage("All keys found! Run to the EXIT DOOR at the end of the hallway!", 6f);
        }
        else
        {
            UIManager.Instance.ShowMessage("Key collected (" + KeysCollected + "/" + totalKeys + ")", 3f);
        }
    }

    public void DamagePlayer(float amount)
    {
        if (IsGameOver) return;
        Health = Mathf.Max(0f, Health - amount);
        UIManager.Instance.UpdateHealth(Health / maxHealth);
        UIManager.Instance.FlashDamage();
        if (Health <= 0f) Lose("The monster caught you!");
    }

    public void Win()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        GameResult.won = true;
        GameResult.reason = "You made it out alive!";
        SaveResult();
        UIManager.Instance.ShowMessage("YOU ESCAPED!", 5f);
        StartCoroutine(LoadGameOver(1.5f));
    }

    void Lose(string reason)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        GameResult.won = false;
        GameResult.reason = reason;
        SaveResult();
        UIManager.Instance.ShowMessage(reason, 5f);
        StartCoroutine(LoadGameOver(1.5f));
    }

    void SaveResult()
    {
        GameResult.keys = KeysCollected;
        GameResult.timeLeft = TimeLeft;
        int score = KeysCollected * 100;
        if (GameResult.won) score += Mathf.RoundToInt(TimeLeft) * 2 + Mathf.RoundToInt(Health) * 3;
        GameResult.score = score;
    }

    IEnumerator LoadGameOver(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        SceneManager.LoadScene("GameOver");
    }
}
