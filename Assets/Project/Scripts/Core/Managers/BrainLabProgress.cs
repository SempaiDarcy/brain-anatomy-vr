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
    static readonly Regex DuplicateSuffix = new(@"\.\d+$");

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
    public static int TotalStructures => Current.totalStructures;

    public static void SetTotalStructures(int total)
    {
        if (total <= 0 || total == Current.totalStructures)
            return;

        Current.totalStructures = total;
        Save();
    }

    public static string NormalizeName(string technicalName) =>
        string.IsNullOrEmpty(technicalName) ? string.Empty : DuplicateSuffix.Replace(technicalName, string.Empty);

    /// <summary>Returns true the first time a structure is studied.</summary>
    public static bool MarkStudied(string technicalName)
    {
        var name = NormalizeName(technicalName);
        if (string.IsNullOrEmpty(name) || Current.studied.Contains(name))
            return false;

        Current.studied.Add(name);
        Save();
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
    }

    public static void ResetAll()
    {
        _data = new Data();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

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
