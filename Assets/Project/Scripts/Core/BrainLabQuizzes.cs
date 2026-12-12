using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The ten tests of the challenge stand. Each takes a few structures at random from its own topic, so two runs of
/// the same test differ, and three of them ask in another way: by the Latin name or by what the structure does.
/// Structures are named by BrainLabProgress.StructureKey, the same keys as BrainStructureInfo.
/// </summary>
public static class BrainLabQuizzes
{
    public enum Ask { Name, Latin, Function }

    public sealed class Quiz
    {
        public readonly string Title;
        public readonly string Subtitle;
        public readonly Ask Kind;
        public readonly bool Timed;
        public readonly int Questions;
        public readonly string[] Pool;

        public Quiz(string title, string subtitle, Ask kind, bool timed, int questions, string[] pool)
        {
            Title = title;
            Subtitle = subtitle;
            Kind = kind;
            Timed = timed;
            Questions = questions;
            Pool = pool;
        }
    }

    /// <summary>Structures on the outside of the brain: visible without hiding anything.</summary>
    public static readonly string[] Surface =
    {
        "Frontal Lobe", "Parietal Lobe", "Temporal Lobe", "Occipital Lobe", "Cerebellum", "Brain Stem",
        "Optic Nerve", "Optic Chiasm", "Olfactory Tract"
    };

    /// <summary>Questions about what a structure does, for the "Функции мозга" test.</summary>
    public static readonly IReadOnlyDictionary<string, string> Functions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Frontal Lobe"] = "Какая доля отвечает за планирование, решения и произвольные движения?",
        ["Parietal Lobe"] = "Какая доля отвечает за чувствительность тела и ориентацию в пространстве?",
        ["Temporal Lobe"] = "Какая доля отвечает за слух и понимание речи?",
        ["Occipital Lobe"] = "Какая доля отвечает за зрение?",
        ["Insula"] = "Какая часть коры отвечает за вкус и ощущения от внутренних органов?",
        ["Cerebellum"] = "Какая структура отвечает за равновесие и точность движений?",
        ["Brain Stem"] = "Какая структура управляет дыханием и сердцебиением?",
        ["Hippocampal Formation"] = "Какая структура нужна, чтобы запоминать новое?",
        ["Amygdala"] = "Какая структура оценивает опасность и запускает страх?",
        ["Thalamus"] = "Какая структура передаёт в кору сигналы от органов чувств?",
        ["Hypothalamus"] = "Какая структура управляет температурой тела, голодом, жаждой и сном?",
        ["Optic Chiasm"] = "Где перекрещиваются волокна зрительных нервов?",
        ["Optic Nerve"] = "Какой нерв несёт сигнал от глаза?",
        ["Olfactory Tract"] = "Какая структура несёт сигналы о запахах?",
        ["Nucleus Accumbens"] = "Какое ядро связано с удовольствием и мотивацией?",
        ["Caudate"] = "Какое ядро участвует в обучении навыкам и привычкам?",
        ["Locus Ceruleus"] = "Какое ядро ствола выделяет норадреналин и поддерживает бодрствование?",
        ["Cingulate Gyrus"] = "Какая извилина связывает эмоции с вниманием и участвует в восприятии боли?",
        ["Fornix Body"] = "Какой путь выводит сигналы из гиппокампа?",
        ["Ventricle"] = "Где внутри мозга находится спинномозговая жидкость?",
    };

    public static readonly IReadOnlyList<Quiz> All = new[]
    {
        new Quiz("Доли мозга", "5 вопросов", Ask.Name, false, 5,
            new[] { "Frontal Lobe", "Parietal Lobe", "Temporal Lobe", "Occipital Lobe", "Insula", "Cerebellum", "Brain Stem" }),
        new Quiz("Лимбическая система", "5 вопросов", Ask.Name, false, 5,
            new[] { "Cingulate Gyrus", "Parahippocampus", "Hippocampal Formation", "Amygdala", "Fimbria of hippocampus",
                "Fornix Body", "Septal Nuclei", "Pre-commissural fornix branch", "Post-commissural fornix branch" }),
        new Quiz("Базальные ядра", "5 вопросов", Ask.Name, false, 5,
            new[] { "Caudate", "Putamen", "Globus Pallidus", "Claustrum", "Nucleus Accumbens", "Basal Nucleus" }),
        new Quiz("Промежуточный мозг и ствол", "5 вопросов", Ask.Name, false, 5,
            new[] { "Thalamus", "Hypothalamus", "Lamina terminalis", "Brain Stem", "Locus Ceruleus", "MFB" }),
        new Quiz("Желудочки и спайки", "5 вопросов", Ask.Name, false, 5,
            new[] { "Ventricle", "Septum Pellucidum", "Choroid plexus of fourth ventricle", "Choroid plexus of left lateral ventricle",
                "Choroid plexus of right lateral ventricle", "Anterior Commissure", "Posterior commissure" }),
        new Quiz("Зрение и обоняние", "5 вопросов", Ask.Name, false, 5,
            new[] { "Optic Nerve", "Optic Chiasm", "Optic Tract", "Olfactory Tract", "Occipital Lobe" }),
        new Quiz("Латинские названия", "5 вопросов на латыни", Ask.Latin, false, 5, LatinPool()),
        new Quiz("Функции мозга", "5 вопросов о том, что делает структура", Ask.Function, false, 5, FunctionPool()),
        new Quiz("Глубокие структуры", "5 вопросов, лишнее скрывается", Ask.Name, false, 5, DeepPool()),
        new Quiz("На скорость", "5 вопросов на время", Ask.Name, true, 5, BrainStructureInfo.Keys.ToArray()),
    };

    /// <summary>Index of the timed test (its time goes to the best-time board).</summary>
    public static int SpeedIndex => All.Count - 1;

    static string[] FunctionPool() => Functions.Keys.ToArray();

    static string[] DeepPool() => BrainStructureInfo.Keys.Where(key => Array.IndexOf(Surface, key) < 0).ToArray();

    // The two lateral choroid plexuses share one Latin name, so neither can be asked by it.
    static string[] LatinPool()
    {
        var keys = BrainStructureInfo.Keys.ToArray();
        return keys.Where(key => keys.Count(other => Latin(other) == Latin(key)) == 1).ToArray();
    }

    static string Latin(string key) => BrainStructureInfo.TryGet(key, out var entry) ? entry.Latin : key;

    /// <summary>The question for one structure, as the task panel shows it.</summary>
    public static string Question(Quiz quiz, string key)
    {
        BrainStructureInfo.TryGet(key, out var entry);
        return quiz.Kind switch
        {
            Ask.Latin => $"Найдите: {entry?.Latin ?? key}",
            Ask.Function when Functions.TryGetValue(key, out var question) => question,
            _ => $"Найдите: {entry?.Russian ?? key}"
        };
    }

    /// <summary>Structures for one run: up to Questions keys from the pool, in random order, only those in the model.</summary>
    public static List<string> Pick(Quiz quiz, ICollection<string> present, Random random)
    {
        var pool = quiz.Pool.Where(key => present == null || present.Count == 0 || present.Contains(key)).Distinct().ToList();
        for (var i = pool.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        return pool.Take(quiz.Questions).ToList();
    }
}
