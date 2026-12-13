using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Runtime optimisations that can be switched off to measure FPS "before" and "after"
/// (see docs/performance.md and the FPS board in the laboratory):
/// shadows only from the key light over the brain, no shadows from walls and furniture.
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
        BrainLabFade.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void Apply(Transform room)
    {
        if (!Enabled)
        {
            // Baseline for measurement: every interior light casts soft shadows.
            foreach (var light in Object.FindObjectsByType<Light>())
                if (light.type == LightType.Point && light.name.StartsWith("Lab Light"))
                    light.shadows = LightShadows.Soft;
            return;
        }

        foreach (var light in Object.FindObjectsByType<Light>())
        {
            if (light.type != LightType.Point)
                continue;

            light.shadows = light.name == "Lab Light Brain" ? LightShadows.Hard : LightShadows.None;
        }

        if (room == null)
            return;

        // Room geometry and furniture do not need to cast shadows: the only shadow that helps reading
        // the scene is the one under the brain model. Fewer shadow casters means a much cheaper
        // shadow cube map for the brain light. Draw calls are already merged by the SRP Batcher.
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name.StartsWith("Pedestal"))
                continue;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
