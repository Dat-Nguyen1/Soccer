// SaveSystem.cs
using UnityEngine;
using System.IO;

public static class SaveSystem
{
    // ✅ Property instead of static readonly field
    // — evaluated fresh each call, always gets correct persistentDataPath
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "savegame.json");

    public static void Save(SaveData data)
    {
        Debug.Log($"[SaveSystem] Saving {data.unlockedLevels.Count} unlocked levels: [{string.Join(", ", data.unlockedLevels)}]");
        try
        {
            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(SavePath, json);
            Debug.Log($"[SaveSystem] Saved to: {SavePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to save: {e.Message}");
        }
    }

    public static SaveData Load()
    {
        Debug.Log($"[SaveSystem] Looking for save at: {SavePath}");
        if (!File.Exists(SavePath))
        {
            Debug.Log("[SaveSystem] No save file found — creating fresh save.");
            return new SaveData();
        }
        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (!data.unlockedLevels.Contains(0))
                data.unlockedLevels.Add(0);
            Debug.Log($"[SaveSystem] Loaded from: {SavePath}");
            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Corrupt save file — resetting. Error: {e.Message}");
            return new SaveData();
        }
    }

    public static void Delete()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log("[SaveSystem] Save file deleted.");
        }
    }

    public static bool SaveExists() => File.Exists(SavePath);
}