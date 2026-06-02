// SaveData.cs
using System.Collections.Generic;

/// <summary>
/// The single data model written to disk as JSON.
/// Add any new per-save fields here (stars, best times, coins, etc.)
/// without touching SaveSystem or LevelProgressManager.
/// </summary>
[System.Serializable]
public class SaveData
{
    /// <summary>Set of zero-based level indices the player has unlocked.</summary>
    public List<int> unlockedLevels = new List<int> { 0 }; // Level 1 always unlocked by default
}