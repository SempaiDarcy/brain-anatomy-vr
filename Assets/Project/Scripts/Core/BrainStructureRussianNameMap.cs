using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Central fallback map: technical mesh/object name → Russian anatomical label.
/// ScriptableObject entries override these when present. The side is written after a comma
/// ("Лобная доля, слева"), which reads correctly for every gender of the name.
/// </summary>
public static class BrainStructureRussianNameMap
{
    static readonly Dictionary<string, string> BaseNames = new(StringComparer.Ordinal)
    {
        ["Amygdala"] = "Миндалевидное тело",
        ["Anterior Commissure"] = "Передняя спайка",
        ["Basal Nucleus"] = "Базальное ядро Мейнерта",
        ["MFB"] = "Медиальный пучок переднего мозга",
        ["Brain Stem"] = "Ствол мозга",
        ["Caudate"] = "Хвостатое ядро",
        ["Cerebellum"] = "Мозжечок",
        ["Choroid plexus of fourth ventricle"] = "Сосудистое сплетение IV желудочка",
        ["Choroid plexus of left lateral ventricle"] = "Сосудистое сплетение левого бокового желудочка",
        ["Choroid plexus of right lateral ventricle"] = "Сосудистое сплетение правого бокового желудочка",
        ["Cingulate Gyrus"] = "Поясная извилина",
        ["Claustrum"] = "Ограда",
        ["Fimbria of hippocampus"] = "Бахромка гиппокампа",
        ["Fornix Body"] = "Тело свода",
        ["Frontal Lobe"] = "Лобная доля",
        ["Globus Pallidus"] = "Бледный шар",
        ["Hippocampal Formation"] = "Гиппокампальная формация",
        ["Hypothalamus"] = "Гипоталамус",
        ["Insula"] = "Островок",
        ["Lamina terminalis"] = "Терминальная пластинка",
        ["Left Brain Stem"] = "Ствол мозга, левая половина",
        ["Left Cerebellum"] = "Мозжечок, левая половина",
        ["Locus Ceruleus"] = "Голубое пятно",
        ["Nucleus Accumbens"] = "Прилежащее ядро",
        ["Occipital Lobe"] = "Затылочная доля",
        ["Olfactory Tract"] = "Обонятельный тракт",
        ["Optic Chiasm"] = "Зрительный перекрёст",
        ["Optic Nerve"] = "Зрительный нерв",
        ["Optic Tract"] = "Зрительный тракт",
        ["Parahippocampus"] = "Парагиппокампальная извилина",
        ["Parietal Lobe"] = "Теменная доля",
        ["Post-commissural fornix branch"] = "Посткомиссуральная ветвь свода",
        ["Posterior commissure"] = "Задняя спайка",
        ["Pre-commissural fornix branch"] = "Прекомиссуральная ветвь свода",
        ["Putamen"] = "Скорлупа",
        ["Right Brain Stem"] = "Ствол мозга, правая половина",
        ["Right Cerebellum"] = "Мозжечок, правая половина",
        ["Septal Nuclei"] = "Ядра перегородки",
        ["Septum Pellucidum"] = "Прозрачная перегородка",
        ["Temporal Lobe"] = "Височная доля",
        ["Thalamus"] = "Таламус",
        ["Ventricle"] = "Желудочек",
    };

    static readonly HashSet<string> ReviewBases = new(StringComparer.Ordinal)
    {
    };

    public static string Resolve(string technicalName)
    {
        if (string.IsNullOrWhiteSpace(technicalName))
            return string.Empty;

        ParseSide(technicalName, out var baseName, out var sideSuffix, out var sideToken);

        if (!BaseNames.TryGetValue(baseName, out var russianBase))
        {
            return $"[проверить] {technicalName}";
        }

        var needsReview = ReviewBases.Contains(baseName);
        var label = new StringBuilder(russianBase);
        if (!string.IsNullOrEmpty(sideSuffix))
            label.Append(sideSuffix);

        if (needsReview)
            label.Insert(0, "[проверить] ");

        return label.ToString();
    }

    static void ParseSide(string technicalName, out string baseName, out string sideSuffix, out string sideToken)
    {
        baseName = technicalName;
        sideSuffix = string.Empty;
        sideToken = string.Empty;

        var lastDot = technicalName.LastIndexOf('.');
        if (lastDot <= 0 || lastDot >= technicalName.Length - 1)
            return;

        sideToken = technicalName[(lastDot + 1)..];
        baseName = technicalName[..lastDot];

        sideSuffix = sideToken switch
        {
            "L" => ", слева",
            "R" => ", справа",
            "M" => ", средняя часть",
            "M1" => ", средняя часть 1",
            "M2" => ", средняя часть 2",
            "CL" => ", слева, центральная часть",
            "CR" => ", справа, центральная часть",
            _ => $" ({sideToken})",
        };
    }

    public static bool IsKnownBase(string technicalName)
    {
        ParseSide(technicalName, out var baseName, out _, out _);
        return BaseNames.ContainsKey(baseName);
    }
}
