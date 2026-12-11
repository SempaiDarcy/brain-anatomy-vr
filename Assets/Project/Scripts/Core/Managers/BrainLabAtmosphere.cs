using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Visual and audio dressing of both scenes, applied when a scene loads:
/// a dark "neuro lab" palette with glowing accent lines, post-processing (PC), floating particles,
/// orbiting neuron spheres, the hall entrance trigger zone with a light reveal, and the hub portal sphere.
/// Everything is built in code so the scene files produced by the editor setup stay untouched.
/// </summary>
public sealed class BrainLabAtmosphere : MonoBehaviour
{
    const string MaterialFolder = "BrainLabMaterials/";
    const float RoomHeight = 3.05f;

    static readonly Color WallColor = new(0.17f, 0.21f, 0.29f);
    static readonly Color FloorColor = new(0.09f, 0.11f, 0.15f);
    static readonly Color CeilingColor = new(0.11f, 0.13f, 0.18f);
    static readonly Color PedestalColor = new(0.24f, 0.28f, 0.36f);

    bool _hub;
    Material _glowCyan;
    Material _glowViolet;
    Material _glowAmber;
    Material _glowSoft;
    Mesh _sphereMesh;
    Light _brainLight;
    float _brainLightIntensity;
    readonly List<Light> _revealLights = new();
    AudioSource _hum;
    bool _revealed;
    BrainLabTriggerZone _hallZone;

    public static void Build(bool hub)
    {
        var go = new GameObject("BrainLabAtmosphere");
        var atmosphere = go.AddComponent<BrainLabAtmosphere>();
        atmosphere._hub = hub;
    }

    IEnumerator Start()
    {
        // BrainLabSceneFlow removes the objects of the other scene with Object.Destroy, which completes at the end of the frame.
        yield return null;

        _glowCyan = Resources.Load<Material>(MaterialFolder + "GlowCyan");
        _glowViolet = Resources.Load<Material>(MaterialFolder + "GlowViolet");
        _glowAmber = Resources.Load<Material>(MaterialFolder + "GlowAmber");
        _glowSoft = Resources.Load<Material>(MaterialFolder + "GlowSoft");
        _sphereMesh = CreateSphereMesh();

        var camera = Camera.main;
        BrainLabPlayerProbe.AttachTo(camera);
        ConfigureCamera(camera);
        CreatePostProcessing();
        RestylePalette();

        var room = GameObject.Find("LabRoom");
        if (room != null)
            AddAccentLines(room.transform);

        if (_hub)
            BuildHub();
        else
            BuildLab();

        BrainLabOptimizer.Apply(room != null ? room.transform : null);
    }

    static Mesh CreateSphereMesh()
    {
        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(temp);
        return mesh;
    }

    // ---------- camera and post-processing ----------

    static void ConfigureCamera(Camera camera)
    {
        if (camera == null)
            return;

        camera.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
        var data = camera.GetUniversalAdditionalCameraData();
        if (data == null)
            return;

#if UNITY_ANDROID && !UNITY_EDITOR
        // Standalone headsets: post-processing costs too much frame time at 72-90 Hz.
        data.renderPostProcessing = false;
#else
        data.renderPostProcessing = true;
#endif
    }

    static void CreatePostProcessing()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return;
#else
        var go = new GameObject("BrainLab Post Processing");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(0.85f, 0.95f, 1f));

        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.35f);
        color.contrast.Override(12f);
        color.saturation.Override(8f);
#endif
    }

    // ---------- palette ----------

    static void RestylePalette()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.42f, 0.56f);
        RenderSettings.ambientEquatorColor = new Color(0.22f, 0.26f, 0.36f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.11f, 0.15f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.12f);
        RenderSettings.fogStartDistance = 9f;
        RenderSettings.fogEndDistance = 28f;

        var replacements = new Dictionary<Material, Material>();
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var source = renderer.sharedMaterial;
            if (source == null)
                continue;

            if (!replacements.TryGetValue(source, out var replacement))
            {
                replacement = CreateRestyled(source);
                replacements[source] = replacement;
            }

            if (replacement != null)
                renderer.sharedMaterial = replacement;
        }
    }

    static Material CreateRestyled(Material source)
    {
        Color color;
        float smoothness;
        switch (source.name.Replace(" (Instance)", string.Empty))
        {
            case "LabWall": color = WallColor; smoothness = 0.25f; break;
            case "LabFloor": color = FloorColor; smoothness = 0.72f; break;
            case "LabCeiling": color = CeilingColor; smoothness = 0.15f; break;
            case "LabPedestal": color = PedestalColor; smoothness = 0.55f; break;
            default: return null;
        }

        // A copy, so the material assets in the project are never modified in Play Mode.
        var material = new Material(source) { name = source.name + " (Neuro)", enableInstancing = true };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    // ---------- glowing accent lines ----------

    void AddAccentLines(Transform room)
    {
        var lines = new GameObject("NeuroAccentLines").transform;
        lines.SetParent(room, false);

        bool Has(string name) => room.Find(name) != null;

        if (Has("StartRoomBackWall"))
        {
            Strip(lines, new Vector3(-2.52f, 0.04f, -4.5f), new Vector3(0.03f, 0.03f, 5f), _glowCyan);
            Strip(lines, new Vector3(2.52f, 0.04f, -4.5f), new Vector3(0.03f, 0.03f, 5f), _glowCyan);
            Strip(lines, new Vector3(0f, 0.04f, -6.92f), new Vector3(5.1f, 0.03f, 0.03f), _glowCyan);
            Strip(lines, new Vector3(-2.52f, RoomHeight - 0.08f, -4.5f), new Vector3(0.03f, 0.03f, 5f), _glowViolet);
            Strip(lines, new Vector3(2.52f, RoomHeight - 0.08f, -4.5f), new Vector3(0.03f, 0.03f, 5f), _glowViolet);
        }

        if (Has("CorridorLeftWall"))
        {
            Strip(lines, new Vector3(-0.97f, 0.04f, 1.7f), new Vector3(0.03f, 0.03f, 7.4f), _glowCyan);
            Strip(lines, new Vector3(0.97f, 0.04f, 1.7f), new Vector3(0.03f, 0.03f, 7.4f), _glowCyan);
            for (var z = -1.2f; z < 5f; z += 1.6f)
                Strip(lines, new Vector3(0f, RoomHeight - 0.08f, z), new Vector3(1.6f, 0.025f, 0.06f), _glowSoft);
        }

        if (Has("BrainHallBackWall"))
        {
            Strip(lines, new Vector3(-2.52f, 0.04f, 8.2f), new Vector3(0.03f, 0.03f, 5.5f), _glowCyan);
            Strip(lines, new Vector3(2.52f, 0.04f, 8.2f), new Vector3(0.03f, 0.03f, 5.5f), _glowCyan);
            Strip(lines, new Vector3(0f, 0.04f, 10.92f), new Vector3(5.1f, 0.03f, 0.03f), _glowCyan);
            Strip(lines, new Vector3(-2.52f, RoomHeight - 0.08f, 8.2f), new Vector3(0.03f, 0.03f, 5.5f), _glowViolet);
            Strip(lines, new Vector3(2.52f, RoomHeight - 0.08f, 8.2f), new Vector3(0.03f, 0.03f, 5.5f), _glowViolet);
            Strip(lines, new Vector3(0f, 1.2f, 10.9f), new Vector3(4.7f, 0.02f, 0.02f), _glowViolet);
        }
    }

    static GameObject Strip(Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "GlowStrip";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    // ---------- hub ----------

    void BuildHub()
    {
        var portalRoot = new GameObject("LabPortal");
        portalRoot.transform.position = new Vector3(-1.65f, 0f, -2.75f);

        var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "PortalPad";
        Destroy(pad.GetComponent<Collider>());
        pad.transform.SetParent(portalRoot.transform, false);
        pad.transform.localPosition = new Vector3(0f, 0.01f, 0f);
        pad.transform.localScale = new Vector3(0.9f, 0.01f, 0.9f);
        pad.GetComponent<MeshRenderer>().sharedMaterial = _glowCyan;

        // Unity Sphere primitive with a trigger SphereCollider: walking into it opens the laboratory.
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "PortalSphere";
        orb.transform.SetParent(portalRoot.transform, false);
        orb.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        orb.transform.localScale = Vector3.one * 0.55f;
        orb.GetComponent<MeshRenderer>().sharedMaterial = _glowViolet;
        orb.AddComponent<BrainLabFloat>().Configure(0.06f, 0.6f, 25f);
        var zone = orb.AddComponent<BrainLabTriggerZone>();
        ((SphereCollider)orb.GetComponent<Collider>()).radius = 1.1f;
        zone.Entered += () => StartCoroutine(PortalRoutine(orb.transform.position));

        var light = new GameObject("PortalLight").AddComponent<Light>();
        light.transform.SetParent(portalRoot.transform, false);
        light.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        light.type = LightType.Point;
        light.color = new Color(0.65f, 0.45f, 1f);
        light.intensity = 1.6f;
        light.range = 3.2f;
        light.shadows = LightShadows.None;

        CreateOrbit(portalRoot.transform, new Vector3(0f, 1.35f, 0f), 0.48f, 5, 0.035f, 50f);
        CreateMotes(new Vector3(0f, 1.5f, -4.5f), new Vector3(4.8f, 2.6f, 4.6f), 10f);
        CreateSignText(portalRoot.transform, new Vector3(0f, 2.15f, 0f), "ПОРТАЛ В ЛАБОРАТОРИЮ\nподойдите к сфере");
    }

    IEnumerator PortalRoutine(Vector3 position)
    {
        BrainLabAchievements.Unlock(BrainLabAchievements.Id.Traveller);
        BrainLabAudio.PlayAt(BrainLabSound.Portal, position);
        BrainLabToast.Show("Переход в лабораторию", "Анатомический зал загружается...");
        yield return new WaitForSeconds(1.4f);
        SceneManager.LoadScene("BrainLab_Test");
    }

    // ---------- laboratory ----------

    void BuildLab()
    {
        var brain = GameObject.Find("MainBrain");
        var center = new Vector3(0f, 1.12f, 7.55f);
        if (brain != null && TryGetBounds(brain.transform, out var bounds))
            center = bounds.center;

        var room = GameObject.Find("LabRoom");
        var pedestalTop = room != null ? room.transform.Find("PedestalTop") : null;
        if (pedestalTop != null)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "PedestalGlowRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = pedestalTop.position + Vector3.up * 0.016f;
            ring.transform.localScale = new Vector3(0.5f, 0.004f, 0.5f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = _glowCyan;
            ring.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Exhibit lights: warm key light from the scene plus cool coloured rim lights.
        _brainLight = room != null ? room.transform.Find("Lab Light Brain")?.GetComponent<Light>() : null;
        if (_brainLight != null)
        {
            _brainLightIntensity = _brainLight.intensity;
            _brainLight.intensity = _brainLightIntensity * 0.3f;
        }

        _revealLights.Add(CreateRimLight("Rim Light Cyan", center + new Vector3(-1.1f, 0.6f, -0.4f), new Color(0.35f, 0.85f, 1f)));
        _revealLights.Add(CreateRimLight("Rim Light Violet", center + new Vector3(1.1f, 0.6f, 0.5f), new Color(0.7f, 0.45f, 1f)));

        CreateOrbit(null, center, 0.36f, 7, 0.022f, 22f);
        CreateMotes(new Vector3(0f, 1.5f, 8.2f), new Vector3(4.8f, 2.8f, 5.4f), 16f);
        CreateMotes(new Vector3(0f, 1.5f, 1.7f), new Vector3(1.8f, 2.6f, 7f), 5f);

        if (brain != null)
        {
            _hum = BrainLabAudio.AttachSpatialLoop(brain, "hum_brain_loop", 0.12f, 7f);
        }

        // Trigger collider across the hall entrance, just behind the door.
        var zoneGo = new GameObject("HallEntranceTrigger", typeof(BoxCollider));
        zoneGo.transform.position = new Vector3(0f, 1.5f, 6.15f);
        ((BoxCollider)zoneGo.GetComponent<Collider>()).size = new Vector3(5f, 3f, 1.1f);
        _hallZone = zoneGo.AddComponent<BrainLabTriggerZone>();
        _hallZone.Entered += () => StartCoroutine(RevealHall(true));

        // Fallback: if the trigger is never crossed (for example a teleport straight past it), light up after the door opens.
        var door = FindFirstObjectByType<BrainLabDoor>();
        if (door != null)
            door.Toggled += open =>
            {
                if (open)
                    StartCoroutine(RevealAfterDelay());
            };
    }

    Light CreateRimLight(string name, Vector3 position, Color color)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.range = 2.6f;
        light.intensity = 0f;
        light.shadows = LightShadows.None;
        return light;
    }

    IEnumerator RevealAfterDelay()
    {
        yield return new WaitForSeconds(6f);
        if (!_revealed)
            yield return RevealHall(false);
    }

    IEnumerator RevealHall(bool announce)
    {
        if (_revealed)
            yield break;

        _revealed = true;
        _hallZone?.MarkFired();

        if (announce)
        {
            BrainLabAudio.PlayUi(BrainLabSound.Zone, 0.7f);
            BrainLabToast.Show("Анатомический зал", "Наведите луч на модель мозга, чтобы увидеть названия структур");
        }

        const float duration = 1.8f;
        for (var t = 0f; t <= 1f; t += Time.deltaTime / duration)
        {
            var k = Mathf.SmoothStep(0f, 1f, t);
            if (_brainLight != null)
                _brainLight.intensity = Mathf.Lerp(_brainLightIntensity * 0.3f, _brainLightIntensity, k);
            foreach (var light in _revealLights)
                light.intensity = Mathf.Lerp(0f, 1.4f, k);
            if (_hum != null)
                _hum.volume = Mathf.Lerp(0.12f, 0.3f, k);
            yield return null;
        }
    }

    // ---------- shared builders ----------

    void CreateOrbit(Transform parent, Vector3 center, float radius, int count, float size, float speed)
    {
        var pivot = new GameObject("NeuronOrbit").transform;
        pivot.SetParent(parent, true);
        pivot.position = center;
        pivot.gameObject.AddComponent<BrainLabFloat>().Configure(0f, 0f, speed);

        var materials = new[] { _glowCyan, _glowViolet, _glowAmber };
        for (var i = 0; i < count; i++)
        {
            var angle = i * Mathf.PI * 2f / count;
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Neuron";
            Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(pivot, false);
            sphere.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle * 2f) * radius * 0.35f, Mathf.Sin(angle) * radius);
            sphere.transform.localScale = Vector3.one * size * (i % 2 == 0 ? 1f : 0.7f);
            var renderer = sphere.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = materials[i % materials.Length];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            sphere.AddComponent<BrainLabFloat>().Configure(0.02f, 0.8f + i * 0.13f, 0f);
        }
    }

    void CreateMotes(Vector3 center, Vector3 size, float rate)
    {
        if (_glowSoft == null || _sphereMesh == null)
            return;

        var go = new GameObject("FloatingMotes");
        go.transform.position = center;
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 10f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f);
        main.maxParticles = BrainLabOptimizer.Enabled ? 120 : 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.002f;

        var emission = particles.emission;
        emission.rateOverTime = BrainLabOptimizer.Enabled ? rate : rate * 3f;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;

        var noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.04f;
        noise.frequency = 0.25f;

        var sizeOverLifetime = particles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = _sphereMesh;
        renderer.sharedMaterial = _glowSoft;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        particles.Play();
    }

    static void CreateSignText(Transform parent, Vector3 localPosition, string value)
    {
        var go = new GameObject("PortalSign", typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.localPosition = localPosition;
        rect.sizeDelta = new Vector2(600f, 140f);
        rect.localScale = Vector3.one * 0.0015f;
        var camera = Camera.main;
        var toEye = (camera != null ? camera.transform.position : new Vector3(0f, 1.5f, -5.45f)) - rect.position;
        toEye.y = 0f;
        if (toEye.sqrMagnitude > 0.001f)
            rect.rotation = Quaternion.LookRotation(-toEye.normalized, Vector3.up);
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        var label = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        label.transform.SetParent(go.transform, false);
        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var text = label.GetComponent<TMPro.TextMeshProUGUI>();
        var font = FindFirstObjectByType<TMPro.TextMeshProUGUI>();
        if (font != null && font != text)
            text.font = font.font;
        text.text = value;
        text.fontSize = 34f;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.color = new Color(0.8f, 0.7f, 1f);
        text.raycastTarget = false;
    }

    static bool TryGetBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        var found = false;
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
        {
            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
    }
}
