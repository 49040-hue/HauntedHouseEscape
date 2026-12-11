using System;

[Serializable]
public class LevelConfig
{
    public const string HighestUnlockedLevelKey = "HauntedHouse.HighestUnlockedLevel";

    public int levelNumber = 1;
    public string levelName = "The House";
    public int totalKeys = 3;
    public float timeLimit = 300f;
    public float patrolSpeed = 1.8f;
    public float chaseSpeed = 3.8f;
    public float monsterDamage = 20f;
    public int numberOfBatteries = 2;
    public float fogDensity = 0.05f;
}
