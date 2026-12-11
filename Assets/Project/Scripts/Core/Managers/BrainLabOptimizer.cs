using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Runtime optimisations that can be switched off to measure FPS "before" and "after"
/// (see docs/performance.md and the FPS board in the laboratory):
/// static batching of the room geometry, shadows only from the key light, no shadows from small decor,
/// fewer floating particles.
/// </summary>
public static class BrainLabOptimizer
{
    const string Key = "BrainAnatomy.OptimizationsEnabled";

    public static bool Enabled => PlayerPrefs.GetInt(Key, 1) == 1;

    public static string ModeName => Enabled ? "ВКЛ" : "ВЫКЛ";

    /// <summary>Switches the mode and reloads the current scene so it starts in the new mode.</summary>
    public static void ToggleAndReload()
    {
        PlayerPrefs.SetInt(Key, Enabled ? 0 : 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void Apply(Transform room)
    {
        if (!Enabled)
        {
            // Baseline for measurement: every interior light casts soft shadows.
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Point && light.name.StartsWith("Lab Light"))
                    light.shadows = LightShadows.Soft;
            return;
        }

        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Point)
                continue;

            light.shadows = light.name == "Lab Light Brain" ? LightShadows.Hard : LightShadows.None;
        }

        if (room == null)
            return;

        // Walls, floor strips and ceilings never move: combine them into static batches.
        // The door leaf and its button move, so they are left out.
        var staticObjects = new List<GameObject>();
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
        {
            var t = renderer.transform;
            if (t.GetComponentInParent<BrainLabDoor>() != null || t.GetComponent<BrainLabDoorButton>() != null)
                continue;

            renderer.shadowCastingMode = renderer.name == "GlowStrip" ? ShadowCastingMode.Off : renderer.shadowCastingMode;
            staticObjects.Add(renderer.gameObject);
        }

        if (staticObjects.Count > 1)
            StaticBatchingUtility.Combine(staticObjects.ToArray(), room.gameObject);
    }
}
