using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Achievements unlocked by learning activity. Saved in PlayerPrefs, shown with a toast when unlocked
/// and listed on the board in the hub.
/// </summary>
public static class BrainLabAchievements
{
    const string KeyPrefix = "BrainAnatomy.Achievement.";

    public enum Id
    {
        FirstTouch,
        Explorer,
        Anatomist,
        Flawless,
        Sprinter,
        Expert,
        Traveller,
        Halfway,
        Palette,
        Tidy,
        Curator
    }

    sealed class Definition
    {
        public readonly string Title;
        public readonly string Description;

        public Definition(string title, string description)
        {
            Title = title;
            Description = description;
        }
    }

    static readonly Dictionary<Id, Definition> Definitions = new()
    {
        { Id.FirstTouch, new Definition("Первое касание", "Возьмите в руку любую структуру мозга") },
        { Id.Explorer, new Definition("Исследователь", "Изучите 10 разных структур") },
        { Id.Anatomist, new Definition("Анатом", "Изучите все структуры модели") },
        { Id.Flawless, new Definition("Без ошибок", "Пройдите задание без единой ошибки") },
        { Id.Sprinter, new Definition("Спринтер", "Найдите 5 структур меньше чем за минуту") },
        { Id.Expert, new Definition("Эксперт", "Пройдите любой тест и тест на скорость") },
        { Id.Traveller, new Definition("Путешественник", "Войдите в лабораторию через проём") },
        { Id.Halfway, new Definition("Полпути", "Изучите половину структур модели") },
        { Id.Palette, new Definition("Три взгляда", "Посмотрите модель во всех трёх цветовых схемах") },
        { Id.Tidy, new Definition("Порядок в зале", "Соберите модель кнопкой «Вернуть все части»") },
        { Id.Curator, new Definition("Витрина", "Рассмотрите 5 структур на демонстрационном мозге") }
    };

    /// <summary>Title and condition of an achievement (for the progress board).</summary>
    public static (string title, string description) Describe(Id id) => (Definitions[id].Title, Definitions[id].Description);

    public static IEnumerable<Id> All => Definitions.Keys;

    public static event Action<Id> Unlocked;

    public static int Total => Definitions.Count;

    public static bool IsUnlocked(Id id) => PlayerPrefs.GetInt(KeyPrefix + id, 0) == 1;

    public static int UnlockedCount
    {
        get
        {
            var count = 0;
            foreach (Id id in Enum.GetValues(typeof(Id)))
                if (IsUnlocked(id))
                    count++;
            return count;
        }
    }

    public static void Unlock(Id id)
    {
        if (IsUnlocked(id))
            return;

        PlayerPrefs.SetInt(KeyPrefix + id, 1);
        PlayerPrefs.Save();

        var definition = Definitions[id];
        BrainLabAudio.PlayUi(BrainLabSound.Zone, 0.8f);
        BrainLabToast.Show("Достижение: " + definition.Title, definition.Description);
        Unlocked?.Invoke(id);
        BrainLabSceneFlow.RefreshBoards();
    }

    /// <summary>Called after a structure was studied.</summary>
    public static void OnStudied(int studied, int total)
    {
        if (studied >= 1)
            Unlock(Id.FirstTouch);
        if (studied >= 10)
            Unlock(Id.Explorer);
        if (total > 0 && studied * 2 >= total)
            Unlock(Id.Halfway);
        if (total > 0 && studied >= total)
            Unlock(Id.Anatomist);
    }

    /// <summary>Called when a search challenge is finished.</summary>
    public static void OnChallengeCompleted(bool timed, int mistakes, float seconds, int guidedTotal, int speedTotal)
    {
        if (mistakes == 0)
            Unlock(Id.Flawless);
        if (timed && seconds < 60f)
            Unlock(Id.Sprinter);
        if (guidedTotal > 0 && speedTotal > 0)
            Unlock(Id.Expert);
    }

    public static string ListText()
    {
        var builder = new StringBuilder();
        builder.Append($"ДОСТИЖЕНИЯ {UnlockedCount}/{Total}\n");
        foreach (var pair in Definitions)
        {
            var mark = IsUnlocked(pair.Key) ? "<color=#0E8A8F>●</color>" : "<color=#A3ADB8>○</color>";
            builder.Append($"{mark} {pair.Value.Title}\n");
        }

        return builder.ToString().TrimEnd();
    }

    const string SchemesKey = "BrainAnatomy.SchemesSeen";
    static readonly HashSet<string> ShowcaseSeen = new();

    /// <summary>Called whenever a colour scheme is shown; all three seen unlocks "Три взгляда".</summary>
    public static void OnSchemeShown(int scheme)
    {
        var seen = PlayerPrefs.GetInt(SchemesKey, 1) | (1 << scheme);
        PlayerPrefs.SetInt(SchemesKey, seen);
        if ((seen & 7) == 7)
            Unlock(Id.Palette);
    }

    /// <summary>Called when a structure of the showcase brain is looked at.</summary>
    public static void OnShowcaseStructure(string technicalName)
    {
        ShowcaseSeen.Add(BrainLabProgress.StructureKey(technicalName));
        if (ShowcaseSeen.Count >= 5)
            Unlock(Id.Curator);
    }

    public static void ResetAll()
    {
        foreach (Id id in Enum.GetValues(typeof(Id)))
            PlayerPrefs.DeleteKey(KeyPrefix + id);
        PlayerPrefs.DeleteKey(SchemesKey);
        ShowcaseSeen.Clear();
        PlayerPrefs.Save();
    }
}
