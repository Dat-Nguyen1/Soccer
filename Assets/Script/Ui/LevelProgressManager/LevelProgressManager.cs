// LevelProgressManager.cs
using UnityEngine;

/// <summary>
/// Singleton that manages level unlock state in memory and persists it
/// through SaveSystem (JSON file) instead of PlayerPrefs.
///
/// Place this on a persistent GameObject in your first/bootstrap scene.
/// It will survive all scene loads via DontDestroyOnLoad.
/// </summary>
public class LevelProgressManager : MonoBehaviour
{
    public static LevelProgressManager Instance { get; private set; }

    private SaveData saveData;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Awake()
    {
        // Strict singleton — destroy any duplicate that appears on scene reload
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        saveData = SaveSystem.Load();
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Returns true if the level at zero-based index is unlocked.</summary>
    public bool IsLevelUnlocked(int index)
    {
        return saveData.unlockedLevels.Contains(index);
    }

    /// <summary>
    /// Called when the player completes a level.
    /// Unlocks the next level and immediately writes to disk.
    /// </summary>
    public void UnlockNextLevel(int completedLevelIndex)
    {
        int nextIndex = completedLevelIndex + 1;

        if (!saveData.unlockedLevels.Contains(nextIndex))
        {
            saveData.unlockedLevels.Add(nextIndex);
            SaveSystem.Save(saveData);
            Debug.Log($"[LevelProgressManager] Level {nextIndex + 1} unlocked and saved.");
        }
    }

    /// <summary>
    /// Wipes all progress and resets to only Level 1 unlocked.
    /// Useful for a Reset button in a settings screen.
    /// </summary>
    public void ResetProgress()
    {
        SaveSystem.Delete();
        saveData = new SaveData(); // fresh default (Level 0 unlocked)
        SaveSystem.Save(saveData);
        Debug.Log("[LevelProgressManager] Progress reset.");
    }

    /// <summary>
    /// Returns how many levels are currently unlocked.
    /// Useful for UI progress indicators.
    /// </summary>
    public int UnlockedLevelCount => saveData.unlockedLevels.Count;
}