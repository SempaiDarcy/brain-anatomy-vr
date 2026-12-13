using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Colour schemes for the brain models: "Натуральный" (tissue colours: pink-grey cortex, darker deep nuclei,
/// pale white-matter tracts), "Отделы" (atlas colours, one per region) and "Голограмма" (glowing blue).
/// Every structure belongs to a region by its name; both the training brain and the showcase brain
/// switch together. The choice is kept between launches.
/// </summary>
public static class BrainLabBrainColors
{
    public enum Scheme { Natural, Atlas, Hologram }

    public enum Region
    {
        Frontal, Parietal, Temporal, Occipital, Insula, Cingulate, Cerebellum, BrainStem,
        BasalNuclei, Limbic, Diencephalon, Ventricles, Choroid, Nerves, WhiteMatter
    }

    const string Key = "BrainAnatomy.ColorScheme";

    static readonly Dictionary<(Scheme, Region), Material> Cache = new();
    static readonly Dictionary<(Scheme, Region), Material> InsideCache = new();
    static readonly Dictionary<Material, Material> Highlights = new();
    static readonly List<Renderer> ShowcaseRenderers = new();
    static readonly List<(Renderer renderer, Region region)> Insides = new();

    public static event Action<Scheme> Changed;

    public static Scheme Current
    {
        get => (Scheme)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Scheme.Natural), 0, 2);
        private set
        {
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
        }
    }

    public static string Title(Scheme scheme) => scheme switch
    {
        Scheme.Natural => "Натуральный",
        Scheme.Atlas => "Отделы",
        _ => "Голограмма"
    };

    /// <summary>Name of a region for the info card.</summary>
    public static string RegionTitle(Region region) => region switch
    {
        Region.Frontal or Region.Parietal or Region.Temporal or Region.Occipital or Region.Insula => "Кора больших полушарий",
        Region.Cingulate or Region.Limbic => "Лимбическая система",
        Region.Cerebellum => "Мозжечок",
        Region.BrainStem => "Ствол мозга",
        Region.BasalNuclei => "Базальные ядра",
        Region.Diencephalon => "Промежуточный мозг",
        Region.Ventricles or Region.Choroid => "Желудочковая система",
        Region.Nerves => "Нервы и тракты",
        _ => "Белое вещество"
    };

    /// <summary>The region's colour in the "Отделы" scheme; the info card uses it as the region's mark.</summary>
    public static Color AtlasColor(Region region) => ColorOf(Scheme.Atlas, region);

    /// <summary>Region of a structure, from its technical (FBX) name.</summary>
    public static Region RegionOf(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("frontal")) return Region.Frontal;
        if (n.Contains("parietal")) return Region.Parietal;
        if (n.Contains("parahippocamp") || n.Contains("hippocamp") || n.Contains("amygdala") || n.Contains("fornix") ||
            n.Contains("fimbria") || n.Contains("septal") || n.Contains("mfb") || n.Contains("accumbens"))
            return Region.Limbic;
        if (n.Contains("temporal")) return Region.Temporal;
        if (n.Contains("occipital")) return Region.Occipital;
        if (n.Contains("insula")) return Region.Insula;
        if (n.Contains("cingulate")) return Region.Cingulate;
        if (n.Contains("cerebellum")) return Region.Cerebellum;
        if (n.Contains("brain stem") || n.Contains("locus")) return Region.BrainStem;
        if (n.Contains("caudate") || n.Contains("putamen") || n.Contains("pallidus") || n.Contains("claustrum") || n.Contains("basal nucleus"))
            return Region.BasalNuclei;
        if (n.Contains("thalamus")) return Region.Diencephalon;
        if (n.Contains("choroid")) return Region.Choroid;
        if (n.Contains("ventricle")) return Region.Ventricles;
        if (n.Contains("optic") || n.Contains("olfactory")) return Region.Nerves;
        return Region.WhiteMatter; // commissures, lamina terminalis, septum pellucidum
    }

    public static Material MaterialFor(Region region) => MaterialFor(Current, region);

    public static Material MaterialFor(Scheme scheme, Region region)
    {
        if (Cache.TryGetValue((scheme, region), out var cached) && cached != null)
            return cached;

        var color = ColorOf(scheme, region);
        Material material;
        if (scheme == Scheme.Hologram)
        {
            material = new Material(BrainLabLook.Emissive(color * 0.35f, color * 0.9f)) { name = $"Brain {scheme} {region}" };
        }
        else
        {
            // Moist tissue has a soft sheen; the atlas colours are a little more matte, like a printed plate.
            material = new Material(BrainLabLook.Lit(color, scheme == Scheme.Natural ? 0.48f : 0.38f)) { name = $"Brain {scheme} {region}" };
        }

        Cache[(scheme, region)] = material;
        return material;
    }

    /// <summary>
    /// Material of the inner side of a structure's surface. The model's structures are surfaces, not solids, so
    /// a part taken out used to look hollow, as if torn off; its inner side is now drawn as darker tissue.
    /// </summary>
    public static Material InsideFor(Scheme scheme, Region region)
    {
        if (InsideCache.TryGetValue((scheme, region), out var cached) && cached != null)
            return cached;

        var color = ColorOf(scheme, region);
        Material material;
        if (scheme == Scheme.Hologram)
            material = new Material(BrainLabLook.Emissive(color * 0.15f, color * 0.35f));
        else if (scheme == Scheme.Natural)
            material = new Material(BrainLabLook.Lit(new Color(color.r * 0.78f, color.g * 0.66f, color.b * 0.66f), 0.25f));
        else
            material = new Material(BrainLabLook.Lit(color * 0.6f, 0.2f));
        material.name = $"Brain {scheme} {region} (inside)";
        InsideCache[(scheme, region)] = material;
        return material;
    }

    /// <summary>
    /// The pointed-at look of a material: the same surface, lit from within in teal, so the structure keeps its
    /// shape and shading instead of turning into a flat colour.
    /// </summary>
    public static Material HighlightOf(Material baseMaterial)
    {
        if (baseMaterial == null)
            return null;
        if (Highlights.TryGetValue(baseMaterial, out var cached) && cached != null)
            return cached;

        var material = new Material(baseMaterial) { name = baseMaterial.name + " (highlight)" };
        var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
        var glow = baseMaterial.IsKeywordEnabled("_EMISSION") && material.HasProperty("_EmissionColor")
            ? material.GetColor("_EmissionColor") * 2.4f
            : Color.Lerp(color, BrainLabLook.TealLight, 0.75f) * 0.32f;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", glow);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        Highlights[baseMaterial] = material;
        return material;
    }

    /// <summary>Inner sides follow the colour scheme like the structures themselves.</summary>
    public static void RegisterInside(Renderer renderer, Region region)
    {
        if (renderer == null)
            return;
        Insides.RemoveAll(item => item.renderer == null);
        Insides.Add((renderer, region));
        renderer.sharedMaterial = InsideFor(Current, region);
    }

    static void ApplyToInsides()
    {
        foreach (var (renderer, region) in Insides)
            if (renderer != null)
                renderer.sharedMaterial = InsideFor(Current, region);
    }

    static Color ColorOf(Scheme scheme, Region region)
    {
        switch (scheme)
        {
            case Scheme.Natural:
                return region switch
                {
                    Region.Frontal => new Color(0.86f, 0.71f, 0.68f),
                    Region.Parietal => new Color(0.84f, 0.69f, 0.66f),
                    Region.Temporal => new Color(0.82f, 0.67f, 0.65f),
                    Region.Occipital => new Color(0.80f, 0.65f, 0.63f),
                    Region.Insula => new Color(0.76f, 0.60f, 0.59f),
                    Region.Cingulate => new Color(0.78f, 0.62f, 0.60f),
                    Region.Cerebellum => new Color(0.73f, 0.55f, 0.55f),
                    Region.BrainStem => new Color(0.88f, 0.80f, 0.73f),
                    Region.BasalNuclei => new Color(0.67f, 0.52f, 0.52f),
                    Region.Limbic => new Color(0.75f, 0.56f, 0.56f),
                    Region.Diencephalon => new Color(0.70f, 0.55f, 0.54f),
                    Region.Ventricles => new Color(0.66f, 0.76f, 0.84f),
                    Region.Choroid => new Color(0.66f, 0.33f, 0.36f),
                    Region.Nerves => new Color(0.93f, 0.90f, 0.82f),
                    _ => new Color(0.92f, 0.89f, 0.84f)
                };
            case Scheme.Atlas:
                return region switch
                {
                    Region.Frontal => new Color(0.30f, 0.53f, 0.84f),
                    Region.Parietal => new Color(0.95f, 0.76f, 0.30f),
                    Region.Temporal => new Color(0.36f, 0.71f, 0.46f),
                    Region.Occipital => new Color(0.88f, 0.42f, 0.40f),
                    Region.Insula => new Color(0.62f, 0.46f, 0.84f),
                    Region.Cingulate => new Color(0.93f, 0.56f, 0.70f),
                    Region.Cerebellum => new Color(0.52f, 0.40f, 0.72f),
                    Region.BrainStem => new Color(0.95f, 0.60f, 0.32f),
                    Region.BasalNuclei => new Color(0.24f, 0.68f, 0.72f),
                    Region.Limbic => new Color(0.90f, 0.40f, 0.56f),
                    Region.Diencephalon => new Color(0.42f, 0.80f, 0.84f),
                    Region.Ventricles => new Color(0.56f, 0.80f, 0.96f),
                    Region.Choroid => new Color(0.82f, 0.30f, 0.34f),
                    Region.Nerves => new Color(0.97f, 0.88f, 0.44f),
                    _ => new Color(0.90f, 0.90f, 0.88f)
                };
            default:
                // Shades of one cyan, a little warmer for deep structures so regions still read apart.
                var deep = region is Region.BasalNuclei or Region.Limbic or Region.Diencephalon or Region.Ventricles or Region.Choroid;
                return deep ? new Color(0.35f, 0.75f, 1.0f) : new Color(0.20f, 0.85f, 0.95f);
        }
    }

    /// <summary>Applies the current scheme to the training brain's parts.</summary>
    public static void ApplyTo(BrainModelManager manager)
    {
        if (manager == null)
            return;
        foreach (var part in manager.Parts)
            if (part != null)
                part.SetBaseMaterial(MaterialFor(RegionOf(part.TechnicalName)), manager.HighlightedPart == part);
    }

    public static void RegisterShowcase(IEnumerable<Renderer> renderers)
    {
        ShowcaseRenderers.RemoveAll(r => r == null);
        ShowcaseRenderers.AddRange(renderers);
        ApplyToShowcase();
    }

    static void ApplyToShowcase()
    {
        foreach (var renderer in ShowcaseRenderers)
            if (renderer != null)
                renderer.sharedMaterial = MaterialFor(RegionOf(renderer.name));
    }

    public static void Set(Scheme scheme, BrainModelManager manager)
    {
        Current = scheme;
        ApplyTo(manager);
        ApplyToShowcase();
        ApplyToInsides();
        BrainLabAchievements.OnSchemeShown((int)scheme);
        Changed?.Invoke(scheme);
    }

    /// <summary>Next scheme: Натуральный → Отделы → Голограмма → Натуральный.</summary>
    public static void Next(BrainModelManager manager) => Set((Scheme)(((int)Current + 1) % 3), manager);
}
