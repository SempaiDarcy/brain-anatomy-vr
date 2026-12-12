using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Learner progress that survives scene changes and restarts: which brain structures were studied
/// (picked up at least once) and how many search challenges were completed. Stored as JSON in PlayerPrefs.
/// </summary>
public static class BrainLabProgress
{
    const string Key = "BrainAnatomy.Progress.v1";
    static readonly Regex SideSuffix = new(@"\.[A-Za-z0-9]+$");
    static readonly Regex SidePrefix = new(@"^(Left|Right) ");

    [Serializable]
    class Data
    {
        public List<string> studied = new();
        public int totalStructures;
        public int guidedCompleted;
        public int speedCompleted;
        public int lastMistakes = -1;
    }

    static Data _data;

    /// <summary>Raised when a structure is studied for the first time or a challenge is completed.</summary>
    public static event Action Changed;

    static Data Current
    {
        get
        {
            if (_data != null)
                return _data;

            var json = PlayerPrefs.GetString(Key, string.Empty);
            _data = string.IsNullOrEmpty(json) ? new Data() : JsonUtility.FromJson<Data>(json) ?? new Data();
            return _data;
        }
    }

    public static int StudiedCount => Current.studied.Count;
    public static int GuidedCompleted => Current.guidedCompleted;
    public static int SpeedCompleted => Current.speedCompleted;
    public static int TotalStructures => Current.totalStructures;
    public static int CompletedChallenges => Current.guidedCompleted + Current.speedCompleted;

    public static void SetTotalStructures(int total)
    {
        if (total <= 0 || total == Current.totalStructures)
            return;

        Current.totalStructures = total;
        Save();
        Changed?.Invoke();
    }

    /// <summary>
    /// Anatomical structure a mesh belongs to: "Frontal Lobe.L" and "Frontal Lobe.CR" give "Frontal Lobe",
    /// "Left Cerebellum.M" gives "Cerebellum". Left and right halves count as one structure.
    /// </summary>
    public static string StructureKey(string technicalName)
    {
        if (string.IsNullOrEmpty(technicalName))
            return string.Empty;

        var name = SideSuffix.Replace(technicalName.Trim(), string.Empty);
        return SidePrefix.Replace(name, string.Empty);
    }

    /// <summary>Counts distinct structures among the given mesh names.</summary>
    public static int CountStructures(IEnumerable<string> technicalNames)
    {
        var keys = new HashSet<string>();
        foreach (var name in technicalNames)
            keys.Add(StructureKey(name));
        keys.Remove(string.Empty);
        return keys.Count;
    }

    /// <summary>The structure (either half, any piece) has been picked up at least once.</summary>
    public static bool IsStudied(string technicalName)
    {
        var name = StructureKey(technicalName);
        return !string.IsNullOrEmpty(name) && Current.studied.Contains(name);
    }

    /// <summary>Returns true the first time a structure is studied.</summary>
    public static bool MarkStudied(string technicalName)
    {
        var name = StructureKey(technicalName);
        if (string.IsNullOrEmpty(name) || Current.studied.Contains(name))
            return false;

        Current.studied.Add(name);
        Save();
        BrainLabAchievements.OnStudied(Current.studied.Count, Current.totalStructures);
        Changed?.Invoke();
        return true;
    }

    public static void RecordCompletion(bool timed, int mistakes)
    {
        if (timed)
            Current.speedCompleted++;
        else
            Current.guidedCompleted++;

        Current.lastMistakes = mistakes;
        Save();
        Changed?.Invoke();
    }

    /// <summary>Forgets the in-memory copy so the next read comes from PlayerPrefs again.</summary>
    public static void ResetCache() => _data = null;

    public static void ResetAll()
    {
        _data = new Data();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    /// <summary>Share of the model's structures studied, 0..1.</summary>
    public static float Fraction => Current.totalStructures > 0 ? Mathf.Clamp01((float)Current.studied.Count / Current.totalStructures) : 0f;

    public static string SummaryText()
    {
        var total = Current.totalStructures > 0 ? $" из {Current.totalStructures}" : string.Empty;
        return $"Изучено структур: {Current.studied.Count}{total}\n" +
               $"Пройдено заданий: {Current.guidedCompleted + Current.speedCompleted}";
    }

    static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
        PlayerPrefs.Save();
    }
}
