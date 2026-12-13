using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes a structure that lies inside the brain reachable: hides the structures that cover it, in both hemispheres.
/// What covers it is measured, not listed: rays from the learner's side of the model (as the controller ray would
/// come) go to the target, and the structure that blocks most of them is hidden, then the next, until the target is
/// open from most of that side. The rays hit the same colliders as the controller ray, so what is hidden is exactly
/// what was in the way, and what lies behind the target stays.
/// </summary>
public static class BrainLabReveal
{
    /// <summary>Share of directions on the learner's side from which the target must be open.</summary>
    public const float OpenShare = 0.5f;
    /// <summary>Half-angle of the cone of directions around the line from the brain to the learner.</summary>
    public const float ViewCone = 60f;
    const int MaxHidden = 24;

    static readonly List<Renderer> HiddenRenderers = new();
    static readonly List<Collider> HiddenColliders = new();
    static readonly List<string> Keys = new();
    static Vector3[] _directions;

    /// <summary>Structures (by key) hidden for the current question.</summary>
    public static IReadOnlyList<string> HiddenKeys => Keys;

    public static bool IsHidden(BrainStructurePart part)
    {
        if (part == null)
            return false;
        var collider = part.GetComponent<Collider>();
        return collider != null && HiddenColliders.Contains(collider);
    }

    /// <summary>Shows everything again.</summary>
    public static void ShowAll()
    {
        foreach (var renderer in HiddenRenderers)
            if (renderer != null)
                renderer.enabled = true;
        foreach (var collider in HiddenColliders)
            if (collider != null)
                collider.enabled = true;
        HiddenRenderers.Clear();
        HiddenColliders.Clear();
        Keys.Clear();
    }

    /// <summary>Hides what covers the structure with this key; returns the keys hidden (empty if it is open already).</summary>
    public static IReadOnlyList<string> Reveal(BrainModelManager manager, string targetKey)
    {
        ShowAll();
        if (manager == null || string.IsNullOrEmpty(targetKey))
            return Keys;
        // Lobes, cerebellum, stem and nerves are on the outside: walk round or look from below, nothing goes.
        if (System.Array.IndexOf(BrainLabQuizzes.Surface, targetKey) >= 0)
            return Keys;

        var counts = new Dictionary<string, int>();
        for (var round = 0; round < MaxHidden; round++)
        {
            var open = Measure(manager, targetKey, counts);
            if (open >= OpenShare || counts.Count == 0)
                break;

            var worst = string.Empty;
            var most = 0;
            foreach (var pair in counts)
                if (pair.Value > most)
                {
                    most = pair.Value;
                    worst = pair.Key;
                }
            Hide(manager, worst);
        }

        return Keys;
    }

    /// <summary>Share of directions from which the controller ray reaches the structure now (0 if it is not in the model).</summary>
    public static float OpenShareOf(BrainModelManager manager, string targetKey) => Measure(manager, targetKey, new Dictionary<string, int>());

    // Casts the rays; fills counts with how many closed directions each structure blocks; returns the open share.
    static float Measure(BrainModelManager manager, string targetKey, Dictionary<string, int> counts)
    {
        counts.Clear();
        var targets = new List<BrainStructurePart>();
        foreach (var part in manager.Parts)
            if (part != null && !part.IsAway && BrainLabFindTask.Matches(part.TechnicalName, targetKey))
                targets.Add(part);
        if (targets.Count == 0)
            return 0f;

        Physics.SyncTransforms();
        var model = manager.ModelBounds();
        var reach = model.extents.magnitude * 2f + 0.5f;
        var directions = Facing(model.center);
        var blockers = new HashSet<string>();
        var open = 0;
        foreach (var direction in directions)
        {
            blockers.Clear();
            var seen = false;
            foreach (var target in targets)
                if (Sees(target, direction, reach, targetKey, blockers))
                {
                    seen = true;
                    break;
                }

            if (seen)
            {
                open++;
                continue;
            }
            foreach (var key in blockers)
                counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
        }
        return directions.Count > 0 ? (float)open / directions.Count : 0f;
    }

    // One ray from outside the model straight at the target piece: true if the target is the first structure it hits.
    static bool Sees(BrainStructurePart target, Vector3 direction, float reach, string targetKey, HashSet<string> blockers)
    {
        var renderer = target.GetComponent<Renderer>();
        var point = renderer != null ? renderer.bounds.center : target.transform.position;
        var origin = point + direction * reach;
        var hits = Physics.RaycastAll(origin, -direction, reach + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        var blocked = false;
        foreach (var hit in hits)
        {
            var part = hit.collider.GetComponentInParent<BrainStructurePart>();
            if (part == null || part.IsAway)
                continue; // the ceiling, the pedestal, a part in the hand
            if (BrainLabFindTask.Matches(part.TechnicalName, targetKey))
                return !blocked; // open only if nothing came before it
            blocked = true;
            blockers.Add(BrainLabProgress.StructureKey(part.TechnicalName));
        }
        return false;
    }

    /// <summary>
    /// A piece of a hidden structure that was in the hand (or flying back) when the question changed is hidden once it is
    /// back in the model. Called every frame by the task panel while something is hidden.
    /// </summary>
    public static void HideReturned(BrainModelManager manager)
    {
        if (Keys.Count == 0 || manager == null)
            return;
        foreach (var part in manager.Parts)
        {
            if (part == null || part.IsAway)
                continue;
            var collider = part.GetComponent<Collider>();
            if (collider == null || !collider.enabled)
                continue;
            foreach (var key in Keys)
                if (BrainLabFindTask.Matches(part.TechnicalName, key))
                {
                    HidePart(manager, part);
                    break;
                }
        }
    }

    static void Hide(BrainModelManager manager, string key)
    {
        Keys.Add(key);
        foreach (var part in manager.Parts)
        {
            if (part == null || part.IsAway || !BrainLabFindTask.Matches(part.TechnicalName, key))
                continue;
            HidePart(manager, part);
        }
    }

    static void HidePart(BrainModelManager manager, BrainStructurePart part)
    {
        if (manager.HighlightedPart == part)
        {
            manager.ClearHighlight();
            manager.HideLabel();
        }
        foreach (var renderer in part.GetComponentsInChildren<Renderer>())
            if (renderer.enabled)
            {
                renderer.enabled = false;
                HiddenRenderers.Add(renderer);
            }
        foreach (var collider in part.GetComponentsInChildren<Collider>())
            if (collider.enabled)
            {
                collider.enabled = false;
                HiddenColliders.Add(collider);
            }
    }

    // The directions within the cone that faces the learner (the camera); the front of the model without a camera.
    static List<Vector3> Facing(Vector3 center)
    {
        var camera = Camera.main;
        var view = camera != null ? camera.transform.position - center : Vector3.back;
        view.y = Mathf.Max(view.y, 0f);
        view = view.sqrMagnitude > 1e-6f ? view.normalized : Vector3.back;
        var cos = Mathf.Cos(ViewCone * Mathf.Deg2Rad);
        var list = new List<Vector3>();
        foreach (var d in Directions())
            if (Vector3.Dot(d, view) >= cos)
                list.Add(d);
        return list;
    }

    // Even directions over the sphere (Fibonacci), without the ones from under the pedestal.
    static Vector3[] Directions()
    {
        if (_directions != null)
            return _directions;
        const int count = 96;
        var list = new List<Vector3>();
        var golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
        for (var i = 0; i < count; i++)
        {
            var y = 1f - (i + 0.5f) / count * 2f;
            var r = Mathf.Sqrt(1f - y * y);
            var a = golden * i;
            var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            if (d.y > -0.35f)
                list.Add(d);
        }
        return _directions = list.ToArray();
    }
}
