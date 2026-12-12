using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Visual and audio dressing of both scenes, applied when a scene loads:
/// a light clinical palette, post-processing (PC), the furnished interior (BrainLabInterior),
/// one UI style for all panels (BrainLabUiStyle), the hall entrance trigger zone with a light reveal,
/// the hub doorway, stands that turn to the learner and the step-by-step guide.
/// Everything is built in code so the scene files produced by the editor setup stay untouched.
/// </summary>
public sealed class BrainLabAtmosphere : MonoBehaviour
{
    const float DimmedLight = 0.55f;

    static readonly Color DoorColor = new(0.80f, 0.84f, 0.86f);

    bool _hub;
    Material _accent;
    Material _accentSoft;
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

        _accent = BrainLabLook.Emissive(BrainLabLook.TealLight, BrainLabLook.TealLight * 0.5f);
        _accentSoft = BrainLabLook.Emissive(Color.white, new Color(0.55f, 0.75f, 0.78f));

        var camera = Camera.main;
        BrainLabPlayerProbe.AttachTo(camera);
        ConfigureCamera(camera);
        CreatePostProcessing();
        RestylePalette();

        var room = GameObject.Find("LabRoom");
        BrainLabInterior.Build(room != null ? room.transform : null, _hub);

        if (_hub)
            BuildHub();
        else
            BuildLab();

        MakeStands();
        BrainLabUiStyle.ApplyToScene();
        BrainLabOptimizer.Apply(room != null ? room.transform : null);
        BrainLabGuide.Create(_hub);
    }

    /// <summary>Free-standing panels get a post and turn to the learner; wall boards stay where they are.</summary>
    void MakeStands()
    {
        if (_hub)
        {
            var menu = GameObject.Find("StartMenu");
            if (menu != null)
                BrainLabStand.Make(menu.transform, menu.transform);
            var board = GameObject.Find("BestTimeBoard");
            if (board != null)
                BrainLabStand.Make(board.transform, board.transform);
            return;
        }

        foreach (var (anchorName, panelName) in new[] { ("TaskPanelAnchor", "TaskPanel"), ("ChallengeMenuAnchor", "ChallengeMenu"), ("ReturnAllButtonAnchor", null) })
        {
            var anchor = GameObject.Find(anchorName);
            if (anchor == null)
                continue;
            var panel = panelName != null ? anchor.transform.Find(panelName) : anchor.transform;
            BrainLabStand.Make(anchor.transform, panel != null ? panel : anchor.transform);
        }
    }

    // ---------- camera and post-processing ----------

    static void ConfigureCamera(Camera camera)
    {
        if (camera == null)
            return;

        camera.backgroundColor = new Color(0.82f, 0.86f, 0.88f);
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
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.55f);

        // Neutral tonemapping keeps the whites of a clinical room white instead of yellowish.
        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.Neutral);

        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.15f);
        color.contrast.Override(8f);
        color.saturation.Override(-4f);

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.18f);
        vignette.smoothness.Override(0.5f);
#endif
    }

    // ---------- palette ----------

    static void RestylePalette()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.74f, 0.77f, 0.80f);
        RenderSettings.ambientEquatorColor = new Color(0.64f, 0.66f, 0.69f);
        RenderSettings.ambientGroundColor = new Color(0.66f, 0.67f, 0.69f);
        RenderSettings.fog = false;

        var replacements = new Dictionary<Material, Material>();
        foreach (var renderer in FindObjectsByType<MeshRenderer>())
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
            case "LabWall": color = BrainLabLook.Wall; smoothness = 0.2f; break;
            case "LabFloor": color = BrainLabLook.Floor; smoothness = 0.55f; break;
            case "LabCeiling": color = BrainLabLook.Ceiling; smoothness = 0.1f; break;
            case "LabPedestal": color = DoorColor; smoothness = 0.45f; break;
            case "LabAccent": color = BrainLabLook.Teal; smoothness = 0.4f; break;
            default: return null;
        }

        // A copy, so the material assets in the project are never modified in Play Mode.
        var material = new Material(source) { name = source.name + " (Clinic)", enableInstancing = true };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);
        if (color == BrainLabLook.Ceiling)
        {
            // The ceiling only sees light from below; a faint glow keeps it white instead of grey.
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.42f, 0.43f, 0.44f));
        }
        return material;
    }

    // ---------- hub ----------

    void BuildHub()
    {
        // The way into the laboratory is a lit doorway in the front wall: walk through it.
        BuildDoorway("LabPortal", new Vector3(-1.65f, 0f, -2.13f), 0f, "ВХОД В ЛАБОРАТОРИЮ\nпройдите в проём", 0.9f, () =>
        {
            BrainLabAchievements.Unlock(BrainLabAchievements.Id.Traveller);
            BrainLabToast.Show("Переход в лабораторию", "Анатомический зал загружается...");
            BrainLabSceneFlow.GoToLab();
        });
    }

    /// <summary>
    /// A lit doorway with a trigger in front of it. The hub has one into the laboratory and the laboratory
    /// one back into the hub, at the start of the corridor, so the two scenes join like two rooms:
    /// the learner comes out of the doorway they would walk back through.
    /// </summary>
    void BuildDoorway(string name, Vector3 position, float yaw, string sign, float triggerDepth, System.Action enter)
    {
        var portalRoot = new GameObject(name);
        portalRoot.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        const float width = 1.0f;
        const float height = 2.15f;
        var frame = BrainLabLook.Lit(BrainLabLook.Teal, 0.55f, 0.1f);
        AddRounded(portalRoot.transform, "PortalFrameLeft", new Vector3(-width * 0.5f - 0.05f, height * 0.5f, 0f), new Vector3(0.1f, height + 0.1f, 0.16f), frame);
        AddRounded(portalRoot.transform, "PortalFrameRight", new Vector3(width * 0.5f + 0.05f, height * 0.5f, 0f), new Vector3(0.1f, height + 0.1f, 0.16f), frame);
        AddRounded(portalRoot.transform, "PortalFrameTop", new Vector3(0f, height + 0.05f, 0f), new Vector3(width + 0.2f, 0.1f, 0.16f), frame);

        // Glowing doorway: brighter at the floor, fading towards the top.
        var glow = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "PortalGlow" };
        for (var y = 0; y < 64; y++)
        for (var x = 0; x < 4; x++)
        {
            var t = y / 63f;
            glow.SetPixel(x, y, Color.Lerp(new Color(0.75f, 0.97f, 0.98f), new Color(0.2f, 0.62f, 0.66f), t));
        }
        glow.Apply();
        var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
        panel.name = "PortalDoorway";
        Destroy(panel.GetComponent<Collider>());
        panel.transform.SetParent(portalRoot.transform, false);
        panel.transform.localPosition = new Vector3(0f, height * 0.5f, 0.02f);
        panel.transform.localScale = new Vector3(width, height, 1f);
        panel.GetComponent<MeshRenderer>().sharedMaterial = BrainLabLook.Emissive(Color.white, new Color(0.55f, 0.6f, 0.6f), glow);

        // Trigger Collider in front of the doorway: stepping in leads to the other room. It is armed a moment after
        // loading, so a learner who arrives standing in it is not sent straight back.
        var trigger = new GameObject("PortalTrigger");
        trigger.transform.SetParent(portalRoot.transform, false);
        trigger.transform.localPosition = new Vector3(0f, 1.1f, -triggerDepth * 0.5f);
        var box = trigger.AddComponent<BoxCollider>();
        box.size = new Vector3(width, 2.2f, triggerDepth);
        var zone = trigger.AddComponent<BrainLabTriggerZone>();
        zone.ArmAfterSeconds = 1.5f;
        zone.Entered += () => StartCoroutine(PortalRoutine(panel.transform.position, enter));

        var light = new GameObject("PortalLight").AddComponent<Light>();
        light.transform.SetParent(portalRoot.transform, false);
        light.transform.localPosition = new Vector3(0f, 1.2f, -0.5f);
        light.type = LightType.Point;
        light.color = BrainLabLook.TealLight;
        light.intensity = 1.2f;
        light.range = 2.6f;
        light.shadows = LightShadows.None;

        CreateSignText(portalRoot.transform, new Vector3(0f, height + 0.32f, -0.1f), sign);
    }

    static void AddRounded(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.GetComponent<MeshFilter>().sharedMesh = BrainLabLook.RoundedBox(size, 0.02f);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static IEnumerator PortalRoutine(Vector3 position, System.Action enter)
    {
        if (BrainLabFade.IsSwitching)
            yield break;
        BrainLabAudio.PlayAt(BrainLabSound.Portal, position);
        yield return new WaitForSeconds(0.25f);
        enter?.Invoke();
    }

    // ---------- laboratory ----------

    void BuildLab()
    {
        // The doorway the learner has just come through: at the start of the corridor, right behind the start point.
        BuildDoorway("HubPortal", new Vector3(0f, 0f, -1.86f), 180f, "ВЫХОД В ХАБ\nпройдите в проём", 0.5f, () =>
        {
            BrainLabToast.Show("Возвращение в хаб", "Прогресс и достижения сохранены");
            BrainLabSceneFlow.GoToHub();
        });

        var brain = GameObject.Find("MainBrain");
        var center = new Vector3(0f, 1.12f, 8.4f);
        if (brain != null && TryGetBounds(brain.transform, out var bounds))
            center = bounds.center;

        var room = GameObject.Find("LabRoom");
        var pedestalTop = room != null ? room.transform.Find("PedestalTop") : null;
        if (pedestalTop != null)
        {
            // A thin teal trim under the white top of the pedestal.
            var trim = new GameObject("PedestalTrim", typeof(MeshFilter), typeof(MeshRenderer));
            trim.transform.position = pedestalTop.position - Vector3.up * 0.022f;
            trim.GetComponent<MeshFilter>().sharedMesh = BrainLabLook.RoundedBox(new Vector3(0.47f, 0.014f, 0.47f), 0.004f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = _accent;
            trim.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Exhibit lights: warm key light from the scene plus cool coloured rim lights.
        _brainLight = room != null ? room.transform.Find("Lab Light Brain")?.GetComponent<Light>() : null;
        if (_brainLight != null)
        {
            _brainLightIntensity = _brainLight.intensity;
            _brainLight.intensity = _brainLightIntensity * DimmedLight;
        }

        // Exam-light style rim lights: cool white from the front left, a faint teal from the back right.
        _revealLights.Add(CreateRimLight("Rim Light Front", center + new Vector3(-1.1f, 0.6f, -0.4f), new Color(0.92f, 0.96f, 1f)));
        _revealLights.Add(CreateRimLight("Rim Light Back", center + new Vector3(1.1f, 0.6f, 0.5f), new Color(0.6f, 0.9f, 0.92f)));

        if (brain != null)
        {
            _hum = BrainLabAudio.AttachSpatialLoop(brain, "hum_brain_loop", 0.12f, 7f);
        }

        // Trigger collider across the hall entrance, just behind the door.
        var zoneGo = new GameObject("HallEntranceTrigger", typeof(BoxCollider));
        zoneGo.transform.position = new Vector3(0f, 1.5f, 6.15f);
        ((BoxCollider)zoneGo.GetComponent<Collider>()).size = new Vector3(7f, 3f, 1.1f);
        _hallZone = zoneGo.AddComponent<BrainLabTriggerZone>();
        _hallZone.Entered += () => StartCoroutine(RevealHall(true));

        // Fallback: if the trigger is never crossed (for example a teleport straight past it), light up after the door opens.
        var door = FindAnyObjectByType<BrainLabDoor>();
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
                _brainLight.intensity = Mathf.Lerp(_brainLightIntensity * DimmedLight, _brainLightIntensity, k);
            foreach (var light in _revealLights)
                light.intensity = Mathf.Lerp(0f, 1.1f, k);
            if (_hum != null)
                _hum.volume = Mathf.Lerp(0.12f, 0.3f, k);
            yield return null;
        }
    }

    // ---------- shared builders ----------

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
        text.text = value;
        text.fontSize = 34f;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.color = BrainLabLook.TextLight;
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
