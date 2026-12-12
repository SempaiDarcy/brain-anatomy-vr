using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The clinical look of the application in one place: palette, runtime materials,
/// rounded-box meshes for furniture and procedurally drawn MRI images for the wall screens.
/// </summary>
public static class BrainLabLook
{
    // ---------- palette ----------

    public static readonly Color Wall = new(0.90f, 0.92f, 0.93f);
    public static readonly Color WallPanel = new(0.62f, 0.75f, 0.76f);
    public static readonly Color WallRail = new(0.10f, 0.44f, 0.47f);
    public static readonly Color Floor = new(0.72f, 0.75f, 0.77f);
    public static readonly Color Ceiling = new(0.95f, 0.96f, 0.97f);
    public static readonly Color Graphite = new(0.17f, 0.19f, 0.22f);
    public static readonly Color Furniture = new(0.93f, 0.94f, 0.95f);
    public static readonly Color Steel = new(0.62f, 0.65f, 0.68f);
    public static readonly Color Glass = new(0.16f, 0.22f, 0.26f);
    public static readonly Color Teal = new(0.05f, 0.47f, 0.50f);
    public static readonly Color TealLight = new(0.30f, 0.78f, 0.80f);
    public static readonly Color Navy = new(0.14f, 0.24f, 0.37f);
    public static readonly Color Amber = new(0.80f, 0.48f, 0.14f);
    public static readonly Color Panel = new(0.97f, 0.98f, 0.98f);
    public static readonly Color TextDark = new(0.10f, 0.14f, 0.18f);
    public static readonly Color TextMuted = new(0.36f, 0.42f, 0.48f);
    public static readonly Color TextLight = new(0.94f, 0.96f, 0.97f);

    // ---------- materials ----------

    static Material _source;
    static readonly Dictionary<string, Material> Cache = new();

    /// <summary>A URP Lit material that ships in the build; every runtime material is a copy of it.</summary>
    static Material Source
    {
        get
        {
            if (_source == null)
                _source = Resources.Load<Material>("BrainLabMaterials/GlowSoft");
            return _source;
        }
    }

    public static Material Lit(Color color, float smoothness = 0.3f, float metallic = 0f)
    {
        var key = $"lit{color}{smoothness}{metallic}";
        if (Cache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var material = new Material(Source) { name = "BrainLab Lit", enableInstancing = true };
        material.DisableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.black);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        Cache[key] = material;
        return material;
    }

    public static Material Emissive(Color color, Color emission, Texture texture = null)
    {
        var key = $"emi{color}{emission}{(texture != null ? texture.name : "-")}";
        if (texture == null && Cache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var material = new Material(Source) { name = "BrainLab Emissive", enableInstancing = true };
        material.EnableKeyword("_EMISSION");
        material.SetColor("_BaseColor", color);
        material.SetColor("_EmissionColor", emission);
        material.SetFloat("_Smoothness", 0.9f);
        material.SetFloat("_Metallic", 0f);
        if (texture != null)
        {
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_EmissionMap", texture);
        }
        else
        {
            Cache[key] = material;
        }

        return material;
    }

    // ---------- meshes ----------

    static readonly Dictionary<Vector4, Mesh> BoxCache = new();

    /// <summary>A box with rounded edges, centred on the origin (all furniture is built from these).</summary>
    public static Mesh RoundedBox(Vector3 size, float radius)
    {
        radius = Mathf.Min(radius, size.x * 0.49f, size.y * 0.49f, size.z * 0.49f);
        var key = new Vector4(size.x, size.y, size.z, radius);
        if (BoxCache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        const int bevelSteps = 3;
        var half = size * 0.5f;
        var inner = half - Vector3.one * radius;
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();

        // Grid coordinates along one axis: bevel samples on both ends, one flat span in between.
        float[] Axis(float innerHalf)
        {
            var values = new List<float>();
            for (var i = 0; i <= bevelSteps; i++)
                values.Add(-innerHalf - radius * Mathf.Cos(i * Mathf.PI * 0.5f / bevelSteps));
            for (var i = bevelSteps; i >= 0; i--)
                values.Add(innerHalf + radius * Mathf.Cos(i * Mathf.PI * 0.5f / bevelSteps));
            return values.ToArray();
        }

        void Face(Vector3 normal, Vector3 uAxis, Vector3 vAxis, float[] us, float[] vs, float depth)
        {
            var start = vertices.Count;
            foreach (var v in vs)
            foreach (var u in us)
            {
                var point = normal * depth + uAxis * u + vAxis * v;
                var clamped = new Vector3(
                    Mathf.Clamp(point.x, -inner.x, inner.x),
                    Mathf.Clamp(point.y, -inner.y, inner.y),
                    Mathf.Clamp(point.z, -inner.z, inner.z));
                var direction = point - clamped;
                var n = direction.sqrMagnitude > 1e-8f ? direction.normalized : normal;
                vertices.Add(radius > 0f ? clamped + n * radius : point);
                normals.Add(n);
                uvs.Add(new Vector2((u - us[0]) / (us[us.Length - 1] - us[0]), (v - vs[0]) / (vs[vs.Length - 1] - vs[0])));
            }

            var columns = us.Length;
            for (var y = 0; y < vs.Length - 1; y++)
            for (var x = 0; x < columns - 1; x++)
            {
                var a = start + y * columns + x;
                var b = a + 1;
                var c = a + columns;
                var d = c + 1;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
        }

        var xs = Axis(inner.x);
        var ys = Axis(inner.y);
        var zs = Axis(inner.z);
        Face(Vector3.forward, Vector3.left, Vector3.up, xs, ys, half.z);
        Face(Vector3.back, Vector3.right, Vector3.up, xs, ys, half.z);
        Face(Vector3.right, Vector3.forward, Vector3.up, zs, ys, half.x);
        Face(Vector3.left, Vector3.back, Vector3.up, zs, ys, half.x);
        Face(Vector3.up, Vector3.right, Vector3.forward, xs, zs, half.y);
        Face(Vector3.down, Vector3.left, Vector3.forward, xs, zs, half.y);

        var mesh = new Mesh { name = "RoundedBox" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        BoxCache[key] = mesh;
        return mesh;
    }

    // ---------- textures ----------

    static Texture2D _axial;
    static Texture2D _sagittal;
    static Texture2D _floorTiles;

    public static Texture2D AxialMri => _axial != null ? _axial : _axial = DrawMri(false);
    public static Texture2D SagittalMri => _sagittal != null ? _sagittal : _sagittal = DrawMri(true);

    /// <summary>Light floor tiles with thin grout lines, one tile per texture.</summary>
    public static Texture2D FloorTiles
    {
        get
        {
            if (_floorTiles != null)
                return _floorTiles;

            const int size = 128;
            _floorTiles = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "FloorTiles", wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var grout = x < 2 || y < 2;
                var speckle = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.05f;
                var value = grout ? 0.80f : 0.97f - speckle;
                pixels[y * size + x] = new Color(value, value, value * 1.01f);
            }

            _floorTiles.SetPixels32(pixels);
            _floorTiles.Apply(true, true);
            return _floorTiles;
        }
    }

    /// <summary>
    /// A stylised T1-weighted MRI slice drawn from simple shapes: scalp, skull, folded cortex,
    /// white matter and ventricles. Axial (top view) or sagittal (side view with cerebellum and brain stem).
    /// </summary>
    static Texture2D DrawMri(bool sagittal)
    {
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = sagittal ? "MRI Sagittal" : "MRI Axial", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];

        for (var py = 0; py < size; py++)
        for (var px = 0; px < size; px++)
        {
            var x = px / (size - 1f) * 2f - 1f;
            var y = py / (size - 1f) * 2f - 1f;
            var value = sagittal ? SagittalValue(x, y) : AxialValue(x, y);
            value += (Mathf.PerlinNoise(px * 0.21f, py * 0.21f) - 0.5f) * 0.06f;
            var v = (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
            pixels[py * size + px] = new Color32(v, v, v, 255);
        }

        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    /// <summary>
    /// Folded cortex around an outline: rho is the distance to the outline (1 = surface), theta the angle.
    /// Returns -1 outside the brain, otherwise the tissue intensity (CSF dark, grey matter mid, white matter bright).
    /// </summary>
    static float Cortical(float rho, float theta, float gyri, float seed)
    {
        var wobble = 0.022f * Mathf.Sin(theta * 9f + 1.3f * Mathf.Sin(theta * 4f + seed));
        var surface = 1f + wobble;
        if (rho > surface + 0.035f)
            return -1f;
        if (rho > surface)
            return 0.13f; // CSF around the brain

        var fold = Mathf.PerlinNoise(theta * 2.2f + seed, seed * 0.7f);
        var sulcus = Mathf.Abs(Mathf.Sin(theta * gyri * 0.5f + 2.4f * fold));
        var depth = 0.15f + 0.09f * Mathf.PerlinNoise(theta * 3.1f, seed + 3f);
        if (sulcus < 0.085f && rho > surface - depth)
            return 0.14f; // sulcus filled with CSF

        var greyThickness = 0.07f + 0.035f * Mathf.Abs(Mathf.Sin(theta * gyri * 0.5f + 2.4f * fold + 1.57f));
        if (rho > surface - greyThickness)
            return 0.43f; // grey matter
        return 0.73f - 0.05f * (1f - rho); // white matter
    }

    static float Ellipse(float x, float y, float cx, float cy, float a, float b, float tilt = 0f)
    {
        var dx = x - cx;
        var dy = y - cy;
        var cos = Mathf.Cos(tilt);
        var sin = Mathf.Sin(tilt);
        var u = (dx * cos + dy * sin) / a;
        var v = (-dx * sin + dy * cos) / b;
        return Mathf.Sqrt(u * u + v * v);
    }

    static float Head(float rho)
    {
        // Rings outside the brain: meninges/CSF, skull bone (dark on T1), scalp fat (bright).
        if (rho > 1.135f) return 0.02f;
        if (rho > 1.085f) return 0.80f;
        if (rho > 1.045f) return 0.07f;
        return 0.15f;
    }

    static float AxialValue(float x, float y)
    {
        var rho = Ellipse(x, y, 0f, 0f, 0.70f, 0.84f);
        var theta = Mathf.Atan2(y / 0.84f, x / 0.70f);
        var tissue = Cortical(rho, theta, 30f, 1.7f);
        if (tissue < 0f)
            return Head(rho);

        // Interhemispheric fissure, front and back.
        if (Mathf.Abs(x) < 0.011f + 0.01f * Mathf.Abs(y) && Mathf.Abs(y) > 0.2f)
            return 0.12f;
        if (tissue < 0.6f)
            return tissue;

        // Lateral ventricles: slender crescents either side of the septum.
        for (var side = -1; side <= 1; side += 2)
        {
            if (Ellipse(x, y, side * 0.075f, 0.06f, 0.034f, 0.21f, side * 0.22f) < 1f)
                return 0.11f;
            if (Ellipse(x, y, side * 0.13f, -0.2f, 0.04f, 0.07f, side * -0.5f) < 1f)
                return 0.11f; // posterior horn
        }

        // Basal ganglia and thalami: slightly darker than white matter.
        for (var side = -1; side <= 1; side += 2)
        {
            if (Ellipse(x, y, side * 0.2f, 0.06f, 0.075f, 0.13f, side * 0.25f) < 1f)
                return 0.57f;
            if (Ellipse(x, y, side * 0.075f, -0.1f, 0.06f, 0.075f) < 1f)
                return 0.6f;
        }

        return tissue;
    }

    static float SagittalValue(float x, float y)
    {
        // Front of the head on the left.
        var head = Ellipse(x, y, 0.03f, 0.04f, 0.86f, 0.82f);

        // Cerebellum with its fine folia, at the back and bottom.
        var cerebellum = Ellipse(x, y, 0.42f, -0.4f, 0.27f, 0.18f, -0.15f);
        if (cerebellum < 1f)
        {
            var folia = Mathf.Sin(Mathf.Atan2(y + 0.4f, x - 0.42f) * 34f + cerebellum * 6f);
            if (cerebellum > 0.93f) return 0.14f;
            if (cerebellum < 0.4f) return 0.72f;
            return folia > 0.6f ? 0.16f : 0.45f;
        }

        // Brain stem: a slanted bar from under the thalamus down to the spinal cord.
        var stem = Ellipse(x, y, 0.16f, -0.52f, 0.075f, 0.42f, 0.32f);
        if (stem < 1f)
            return stem > 0.8f ? 0.5f : 0.66f;

        var lower = y < 0.08f;
        var cerebrum = Ellipse(x, y, 0f, 0.08f, 0.78f, lower ? 0.46f : 0.62f);
        var theta = Mathf.Atan2((y - 0.08f) / (lower ? 0.46f : 0.62f), x / 0.78f);
        var tissue = Cortical(cerebrum, theta, 26f, 4.2f);
        if (tissue < 0f)
            return head < 1f ? (head > 0.93f ? Head(1f + (head - 0.93f) * 1.3f) : 0.1f) : 0.02f;
        if (tissue < 0.6f)
            return tissue;

        // Corpus callosum (bright arc) with the lateral ventricle under it, thalamus below.
        var callosum = Ellipse(x, y, 0.02f, 0.06f, 0.4f, 0.2f);
        if (y > 0.04f && callosum > 0.84f && callosum < 1f) return 0.9f;
        if (y > 0.06f && callosum > 0.62f && callosum <= 0.84f) return 0.11f;
        if (Ellipse(x, y, 0.06f, -0.06f, 0.14f, 0.09f) < 1f) return 0.58f;
        return tissue;
    }
}
