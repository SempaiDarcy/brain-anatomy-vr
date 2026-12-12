using System;
using System.Collections.Generic;

/// <summary>
/// What the info card says about each of the 38 structures of the model: Russian and Latin name, the part of the
/// brain it belongs to and, in two or three short sentences, where it lies and what it does.
/// Looked up by structure (BrainLabProgress.StructureKey), so both halves and all pieces of a structure share it.
/// </summary>
public static class BrainStructureInfo
{
    public sealed class Entry
    {
        public readonly string Russian;
        public readonly string Latin;
        public readonly string Group;
        public readonly string Summary;

        public Entry(string russian, string latin, string group, string summary)
        {
            Russian = russian;
            Latin = latin;
            Group = group;
            Summary = summary;
        }
    }

    const string Cortex = "Кора больших полушарий";
    const string Limbic = "Лимбическая система";
    const string Basal = "Базальные ядра";
    const string Diencephalon = "Промежуточный мозг";
    const string Stem = "Ствол мозга";
    const string Ventricles = "Желудочковая система";
    const string Commissures = "Белое вещество · спайки";
    const string Visual = "Зрительный путь";

    static readonly Dictionary<string, Entry> Entries = new(StringComparer.Ordinal)
    {
        ["Frontal Lobe"] = new("Лобная доля", "Lobus frontalis", Cortex,
            "Передняя часть полушария до центральной борозды. Планирование, решения и самоконтроль. В прецентральной извилине находится двигательная кора, в левой лобной доле речевой центр Брока."),
        ["Parietal Lobe"] = new("Теменная доля", "Lobus parietalis", Cortex,
            "Верхняя часть полушария позади центральной борозды. Чувствительность тела (постцентральная извилина), ориентация в пространстве, счёт и чтение."),
        ["Temporal Lobe"] = new("Височная доля", "Lobus temporalis", Cortex,
            "Боковая часть полушария ниже латеральной борозды. Слух, понимание речи (в левом полушарии здесь центр Вернике), узнавание лиц и предметов, память."),
        ["Occipital Lobe"] = new("Затылочная доля", "Lobus occipitalis", Cortex,
            "Задняя часть полушария. Здесь первичная зрительная кора: анализ формы, цвета и движения того, что видят глаза."),
        ["Insula"] = new("Островок", "Insula (lobus insularis)", Cortex,
            "Доля коры в глубине латеральной борозды, скрытая лобной, теменной и височной долями. Вкус, ощущения от внутренних органов, осознание своего состояния."),
        ["Cingulate Gyrus"] = new("Поясная извилина", "Gyrus cinguli", Limbic,
            "Огибает мозолистое тело на медиальной поверхности полушария. Связывает эмоции с вниманием и поведением, участвует в восприятии боли и контроле ошибок."),
        ["Parahippocampus"] = new("Парагиппокампальная извилина", "Gyrus parahippocampalis", Limbic,
            "Извилина на нижней поверхности височной доли рядом с гиппокампом. Через неё сигналы коры приходят в гиппокамп; важна для узнавания мест."),
        ["Hippocampal Formation"] = new("Гиппокампальная формация", "Formatio hippocampi", Limbic,
            "Изогнутая структура в медиальной части височной доли. Переводит новые события в долговременную память и строит мысленную карту пространства."),
        ["Amygdala"] = new("Миндалевидное тело", "Corpus amygdaloideum", Limbic,
            "Скопление ядер в глубине височной доли, перед гиппокампом. Оценивает эмоциональную значимость событий, запускает реакцию страха, помогает запоминать пережитое."),
        ["Fimbria of hippocampus"] = new("Бахромка гиппокампа", "Fimbria hippocampi", Limbic,
            "Полоска белого вещества по краю гиппокампа. Собирает выходящие из него волокна и продолжается в ножку свода."),
        ["Fornix Body"] = new("Тело свода", "Corpus fornicis", Limbic,
            "Средняя часть свода под мозолистым телом. Свод является главным выходным путём гиппокампа и нужен для запоминания нового."),
        ["Pre-commissural fornix branch"] = new("Прекомиссуральная ветвь свода", "Fornix, pars precommissuralis", Limbic,
            "Волокна свода впереди передней спайки. Связывают гиппокамп с ядрами перегородки и прилежащим ядром."),
        ["Post-commissural fornix branch"] = new("Посткомиссуральная ветвь свода", "Fornix, pars postcommissuralis", Limbic,
            "Часть столба свода позади передней спайки. Ведёт волокна гиппокампа к сосцевидным телам и входит в круг Пейпеца."),
        ["Septal Nuclei"] = new("Ядра перегородки", "Nuclei septales", Limbic,
            "Ядра под передней частью мозолистого тела. Связаны с гиппокампом и гипоталамусом, задают ритм работы гиппокампа, участвуют в эмоциях."),
        ["Nucleus Accumbens"] = new("Прилежащее ядро", "Nucleus accumbens", Basal,
            "Место, где хвостатое ядро сходится со скорлупой. Центр системы вознаграждения: мотивация, удовольствие, закрепление привычек."),
        ["MFB"] = new("Медиальный пучок переднего мозга", "Fasciculus medialis telencephali", "Проводящие пути",
            "Пучок волокон через латеральный гипоталамус. Связывает ствол мозга с передним мозгом; по нему идут дофаминовые волокна системы вознаграждения."),
        ["Caudate"] = new("Хвостатое ядро", "Nucleus caudatus", Basal,
            "Изогнутое ядро вдоль стенки бокового желудочка. Вместе со скорлупой образует полосатое тело: планирование движений, обучение навыкам, привычки."),
        ["Putamen"] = new("Скорлупа", "Putamen", Basal,
            "Наружная часть чечевицеобразного ядра. Вместе с хвостатым ядром образует полосатое тело: запуск и плавность движений."),
        ["Globus Pallidus"] = new("Бледный шар", "Globus pallidus", Basal,
            "Внутренняя часть чечевицеобразного ядра. Главный выход базальных ядер: через таламус пропускает нужные движения и тормозит лишние."),
        ["Claustrum"] = new("Ограда", "Claustrum", "Подкорковое серое вещество",
            "Тонкая пластинка серого вещества между скорлупой и корой островка. Связана почти со всеми областями коры; считается, что она согласует их работу."),
        ["Basal Nucleus"] = new("Базальное ядро Мейнерта", "Nucleus basalis (Meynert)", "Базальный передний мозг",
            "Крупные нейроны под чечевицеобразным ядром. Главный источник ацетилхолина для коры: внимание и обучение. Его клетки рано гибнут при болезни Альцгеймера."),
        ["Thalamus"] = new("Таламус", "Thalamus", Diencephalon,
            "Парное ядро в центре мозга. Передаёт в кору сигналы всех чувств, кроме обоняния; участвует в регуляции сна и внимания."),
        ["Hypothalamus"] = new("Гипоталамус", "Hypothalamus", Diencephalon,
            "Лежит под таламусом, у основания мозга. Регулирует температуру тела, голод, жажду и сон, а через гипофиз управляет железами внутренней секреции."),
        ["Lamina terminalis"] = new("Терминальная пластинка", "Lamina terminalis", Diencephalon,
            "Тонкая пластинка, которая образует переднюю стенку третьего желудочка. В ней есть клетки, чувствующие состав крови; они участвуют в регуляции жажды."),
        ["Brain Stem"] = new("Ствол мозга", "Truncus encephali", Stem,
            "Средний мозг, мост и продолговатый мозг. Центры дыхания и кровообращения, ядра черепных нервов; через ствол идут все пути между головным и спинным мозгом."),
        ["Locus Ceruleus"] = new("Голубое пятно", "Locus coeruleus", Stem,
            "Небольшое ядро в мосту. Главный источник норадреналина в мозге: поддерживает бодрствование и внимание, включается при стрессе."),
        ["Cerebellum"] = new("Мозжечок", "Cerebellum", "Мозжечок",
            "Лежит под затылочными долями, позади ствола. Согласует движения, поддерживает равновесие и тонус мышц, помогает осваивать двигательные навыки."),
        ["Anterior Commissure"] = new("Передняя спайка", "Commissura anterior", Commissures,
            "Пучок волокон впереди столбов свода. Соединяет височные доли и обонятельные отделы правого и левого полушарий."),
        ["Posterior commissure"] = new("Задняя спайка", "Commissura posterior", Commissures,
            "Пучок волокон над входом в водопровод мозга. Соединяет половины среднего мозга; нужна для одновременного сужения обоих зрачков на свет."),
        ["Septum Pellucidum"] = new("Прозрачная перегородка", "Septum pellucidum", Ventricles,
            "Тонкая двойная пластинка между передними рогами правого и левого боковых желудочков, от мозолистого тела до свода."),
        ["Ventricle"] = new("Желудочек", "Ventriculus", Ventricles,
            "Полость внутри мозга, заполненная спинномозговой жидкостью. Желудочки сообщаются между собой и с пространством вокруг мозга."),
        ["Choroid plexus of fourth ventricle"] = new("Сосудистое сплетение IV желудочка", "Plexus choroideus ventriculi quarti", Ventricles,
            "Сеть капилляров, покрытых эпителием, в крыше четвёртого желудочка. Вырабатывает спинномозговую жидкость (ликвор)."),
        ["Choroid plexus of left lateral ventricle"] = new("Сосудистое сплетение левого бокового желудочка", "Plexus choroideus ventriculi lateralis", Ventricles,
            "Сеть капилляров в полости бокового желудочка. Вместе с другими сплетениями вырабатывает около 500 мл ликвора в сутки."),
        ["Choroid plexus of right lateral ventricle"] = new("Сосудистое сплетение правого бокового желудочка", "Plexus choroideus ventriculi lateralis", Ventricles,
            "Сеть капилляров в полости бокового желудочка. Вместе с другими сплетениями вырабатывает около 500 мл ликвора в сутки."),
        ["Olfactory Tract"] = new("Обонятельный тракт", "Tractus olfactorius", "Обонятельный путь",
            "Тяж на нижней поверхности лобной доли. Несёт сигналы от обонятельной луковицы к обонятельной коре."),
        ["Optic Nerve"] = new("Зрительный нерв", "Nervus opticus (II пара)", Visual,
            "II пара черепных нервов. Передаёт сигналы от сетчатки глаза к зрительному перекрёсту."),
        ["Optic Chiasm"] = new("Зрительный перекрёст", "Chiasma opticum", Visual,
            "Место встречи зрительных нервов перед гипофизом. Волокна от внутренних половин сетчаток переходят на противоположную сторону."),
        ["Optic Tract"] = new("Зрительный тракт", "Tractus opticus", Visual,
            "Волокна после перекрёста. Огибают ножку мозга и идут к латеральному коленчатому телу таламуса."),
    };

    /// <summary>All described structures (by structure key).</summary>
    public static IEnumerable<string> Keys => Entries.Keys;

    public static int Count => Entries.Count;

    public static bool TryGet(string technicalName, out Entry entry) =>
        Entries.TryGetValue(BrainLabProgress.StructureKey(technicalName), out entry);

    /// <summary>Which piece of the structure a mesh is: "левое полушарие", "средняя часть" and so on (empty for a whole one).</summary>
    public static string PieceOf(string technicalName)
    {
        if (string.IsNullOrEmpty(technicalName))
            return string.Empty;

        var parts = new List<string>();
        var name = technicalName.Trim();
        if (name.StartsWith("Left "))
            parts.Add("левая половина");
        else if (name.StartsWith("Right "))
            parts.Add("правая половина");

        var dot = name.LastIndexOf('.');
        if (dot > 0 && dot < name.Length - 1)
        {
            switch (name[(dot + 1)..])
            {
                case "L": parts.Add("левое полушарие"); break;
                case "R": parts.Add("правое полушарие"); break;
                case "CL": parts.Add("левое полушарие, центральная часть"); break;
                case "CR": parts.Add("правое полушарие, центральная часть"); break;
                case "M":
                case "M1":
                case "M2": parts.Add("средняя часть"); break;
            }
        }
        return string.Join(" · ", parts);
    }
}
