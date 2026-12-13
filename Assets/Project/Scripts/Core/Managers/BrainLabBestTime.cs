using System;
using UnityEngine;

/// <summary>Stores the fastest completed five-part search on this device.</summary>
public static class BrainLabBestTime
{
    const string Key = "BrainAnatomy.BestFivePartTimeSeconds";

    public static bool HasResult => PlayerPrefs.HasKey(Key);
    public static float Seconds => PlayerPrefs.GetFloat(Key);

    public static void Record(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
            return;
        if (HasResult && seconds >= Seconds)
            return;

        PlayerPrefs.SetFloat(Key, seconds);
        PlayerPrefs.Save();
    }

    public static string DisplayText()
    {
        if (!HasResult)
            return "ЛУЧШЕЕ ВРЕМЯ\nПока нет результата";

        var elapsed = TimeSpan.FromSeconds(Seconds);
        return $"ЛУЧШЕЕ ВРЕМЯ\n{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}.{elapsed.Milliseconds / 100:0}";
    }
}
