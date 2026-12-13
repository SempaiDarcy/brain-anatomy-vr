using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// One visual language for every world-space panel: the Inter font, light clinical cards with teal buttons,
/// dark readable text, and a solid graphite back plate so a panel seen from behind shows no mirrored text.
/// </summary>
public static class BrainLabUiStyle
{
    static TMP_FontAsset _font;
    static bool _fontLoaded;

    /// <summary>Inter (SIL OFL) as a dynamic SDF font with the project's original font as glyph fallback.</summary>
    public static TMP_FontAsset Font
    {
        get
        {
            if (_fontLoaded)
                return _font;

            _fontLoaded = true;
            var source = Resources.Load<Font>("BrainLabFonts/Inter");
            if (source == null)
                return null;

            _font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            if (_font == null)
                return null;

            _font.name = "Inter SDF (runtime)";
            if (TMP_Settings.defaultFontAsset != null)
                _font.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return _font;
        }
    }

    /// <summary>Restyles every world-space canvas currently in the scene.</summary>
    public static void ApplyToScene()
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.WorldSpace)
                continue;
            if (canvas.GetComponent<BrainLabToast>() != null || canvas.GetComponent<BrainLabInfoCard>() != null || canvas.GetComponent<BrainLabProgressBoard>() != null
                || canvas.GetComponent<BrainLabChallengeMenu>() != null)
                continue;

            var floating = canvas.GetComponentInParent<BrainStructureLabelDisplay>(true) != null;
            Restyle(canvas.transform, !floating);
        }

        // 3D text (signs, screens) and structure labels also switch to Inter.
        var font = Font;
        if (font != null)
            foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
                text.font = font;
    }

    static void Restyle(Transform canvas, bool addBackPlate)
    {
        var font = Font;
        var buttonImages = new HashSet<Image>();
        foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            if (button.targetGraphic is Image image)
                buttonImages.Add(image);

        var roles = new Dictionary<Image, Role>();
        foreach (var image in canvas.GetComponentsInChildren<Image>(true))
        {
            var role = Classify(image, buttonImages.Contains(image));
            roles[image] = role;
            if (role is Role.Panel or Role.Primary or Role.Secondary or Role.Warning)
            {
                // Rounded corners, like the cards of a medical device interface.
                image.sprite = Rounded;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = role == Role.Panel ? 1f : 1.6f;
            }
            switch (role)
            {
                case Role.Panel: image.color = BrainLabLook.Panel; break;
                case Role.Primary: image.color = BrainLabLook.Teal; break;
                case Role.Secondary: image.color = BrainLabLook.Navy; break;
                case Role.Warning: image.color = BrainLabLook.Amber; break;
                case Role.Header: image.color = BrainLabLook.Teal; break;
            }
        }

        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (font != null)
                text.font = font;
            if (text.name == "Title" && BackgroundOf(text.transform, roles) == Role.Panel)
            {
                // Headings in the deep teal of the interface, semibold, with letter spacing.
                text.color = TitleColor;
                text.fontStyle |= FontStyles.Bold;
                text.characterSpacing = 2f;
                continue;
            }

            var background = BackgroundOf(text.transform, roles);
            text.color = background switch
            {
                Role.Panel => IsMuted(text.color) ? BrainLabLook.TextMuted : BrainLabLook.TextDark,
                Role.None => addBackPlate ? BrainLabLook.TextLight : text.color,
                _ => Color.white
            };
        }

        if (addBackPlate)
        {
            // Cards get a light frame like a mounted display; bare text (a sign) gets a navy plate.
            var root = canvas.GetComponent<Image>();
            var card = root != null && roles.TryGetValue(root, out var rootRole) && rootRole == Role.Panel;
            AddBackPlate((RectTransform)canvas, card ? Bezel : BrainLabLook.Navy, card);
        }
    }

    enum Role { None, Panel, Primary, Secondary, Warning, Header, Keep }

    static Role Classify(Image image, bool isButton)
    {
        var c = image.color;
        Color.RGBToHSV(c, out var hue, out var saturation, out var value);
        if (c.a < 0.05f)
            return Role.Keep;

        if (isButton)
        {
            if (saturation < 0.2f)
                return Role.Keep;
            if (hue > 0.02f && hue < 0.14f)
                return Role.Warning; // orange: "optimizations off"
            if (hue >= 0.25f && hue < 0.5f && c.g > c.b)
                return Role.Secondary; // green: second mode
            return Role.Primary;
        }

        if (saturation > 0.35f && value > 0.3f)
            return Role.Header;
        if (value < 0.35f || value > 0.85f)
            return Role.Panel;
        return Role.Keep;
    }

    static Role BackgroundOf(Transform text, Dictionary<Image, Role> roles)
    {
        for (var t = text.parent; t != null; t = t.parent)
        {
            if (t.TryGetComponent<Image>(out var image) && roles.TryGetValue(image, out var role) && role != Role.Keep)
                return role;
            if (t.GetComponent<Canvas>() != null && t.GetComponent<Canvas>().isRootCanvas)
                break;
        }

        return Role.None;
    }

    static bool IsMuted(Color color)
    {
        Color.RGBToHSV(color, out _, out var saturation, out var value);
        return saturation < 0.25f && value > 0.3f && value < 0.6f;
    }

    static readonly Color TitleColor = new(0.03f, 0.33f, 0.37f);
    static readonly Color Bezel = new(0.19f, 0.22f, 0.26f);
    static Sprite _rounded;

    /// <summary>A white rounded rectangle for 9-slicing (corner radius 20 canvas units).</summary>
    public static Sprite Rounded
    {
        get
        {
            if (_rounded != null)
                return _rounded;
            const int size = 64;
            const float radius = 20f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Rounded UI", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                // Distance outside the rounded rectangle, anti-aliased over one pixel.
                var cx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                var cy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                var alpha = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(cx * cx + cy * cy));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(22, 22, 22, 22));
            return _rounded;
        }
    }

    /// <summary>The graphite housing with a light strip and the lab emblem on its back, for a self-styled panel.</summary>
    public static void AddDeviceBackPlate(RectTransform canvas) => AddBackPlate(canvas, Bezel, true);

    static void AddBackPlate(RectTransform canvas, Color color, bool card = false)
    {
        if (canvas.Find("BackPlate") != null)
            return;

        var scale = canvas.lossyScale;
        if (scale.z <= 0f)
            return;

        var size = canvas.rect.size;
        var margin = 0.02f / scale.x;
        var depth = 0.025f / scale.z;
        var plate = new GameObject("BackPlate", typeof(MeshFilter), typeof(MeshRenderer));
        plate.transform.SetParent(canvas, false);
        var center = canvas.rect.center;
        plate.transform.localPosition = new Vector3(center.x, center.y, depth * 0.5f + 0.002f / scale.z);
        plate.transform.localRotation = Quaternion.identity;
        plate.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        var worldSize = new Vector3((size.x + margin * 2f) * scale.x, (size.y + margin * 2f) * scale.y, 0.025f);
        plate.GetComponent<MeshFilter>().sharedMesh = BrainLabLook.RoundedBox(worldSize, 0.01f);
        plate.GetComponent<MeshRenderer>().sharedMaterial = BrainLabLook.Lit(color, 0.5f, 0.1f);
        if (!card)
            return;

        // A device housing: a thin teal light strip along the top edge and the lab emblem on the back.
        var strip = new GameObject("BezelStrip", typeof(MeshFilter), typeof(MeshRenderer));
        strip.transform.SetParent(plate.transform, false);
        strip.transform.localPosition = new Vector3(0f, worldSize.y * 0.5f - 0.006f, -0.0131f);
        strip.GetComponent<MeshFilter>().sharedMesh = BrainLabLook.RoundedBox(new Vector3(worldSize.x * 0.4f, 0.005f, 0.002f), 0.001f);
        strip.GetComponent<MeshRenderer>().sharedMaterial = BrainLabLook.Emissive(BrainLabLook.TealLight, BrainLabLook.TealLight * 1.2f);

        var emblem = new GameObject("BackEmblem", typeof(TextMeshPro));
        emblem.transform.SetParent(plate.transform, false);
        emblem.transform.localPosition = new Vector3(0f, 0f, 0.0135f);
        emblem.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var text = emblem.GetComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = new Vector2(worldSize.x * 0.9f, worldSize.y * 0.6f);
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 0.05f;
        text.fontSizeMax = 0.6f;
        text.color = new Color(0.55f, 0.82f, 0.84f);
        if (Font != null)
            text.font = Font;
        text.text = "<b>НЕЙРОАНАТОМИЯ</b>\n<size=60%>лаборатория VR</size>";
    }
}
