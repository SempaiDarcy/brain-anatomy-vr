using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Furnishes the rooms as a clinical neuroanatomy lab: wall panels and rails, ceiling light panels,
/// tiled floor, cabinets, lab tables with instruments, a medical cart, MRI and EEG screens,
/// an X-ray light box, a wall clock and wayfinding signs. Static pieces go under LabRoom so the
/// optimizer can batch them; animated pieces (EEG traces, clock hands) live under their own root.
/// </summary>
public sealed class BrainLabInterior : MonoBehaviour
{
    const float RoomHeight = 3.05f;

    Transform _static;
    readonly List<LineRenderer> _eegLines = new();
    readonly List<float> _eegSeeds = new();
    Transform _hourHand;
    Transform _minuteHand;
    Transform _secondHand;

    public static BrainLabInterior Build(Transform room, bool hub)
    {
        var go = new GameObject("BrainLabInterior");
        var interior = go.AddComponent<BrainLabInterior>();
        interior._static = new GameObject("InteriorStatic").transform;
        interior._static.SetParent(room != null ? room : go.transform, false);

        if (room != null)
        {
            interior.DressWalls(room);
            interior.TileFloor();
        }

        if (hub)
            interior.FurnishHub();
        else
            interior.FurnishLab(room);
        return interior;
    }

    void Update()
    {
        // EEG: four channels of slow alpha/theta rhythm with a little noise, scrolling to the left.
        var time = Time.time;
        for (var i = 0; i < _eegLines.Count; i++)
        {
            var line = _eegLines[i];
            var seed = _eegSeeds[i];
            var count = line.positionCount;
            for (var p = 0; p < count; p++)
            {
                var x = p / (count - 1f);
                var t = time * 1.4f + x * 6f + seed;
                var y = Mathf.Sin(t * 10f) * 0.45f
                        + Mathf.Sin(t * 4.3f + seed) * 0.3f
                        + (Mathf.PerlinNoise(t * 3f, seed) - 0.5f) * 0.6f;
                line.SetPosition(p, new Vector3(x - 0.5f, y * 0.5f, 0f));
            }
        }

        if (_secondHand != null)
        {
            var now = DateTime.Now;
            _secondHand.localRotation = Quaternion.Euler(0f, 0f, -6f * (now.Second + now.Millisecond / 1000f));
            _minuteHand.localRotation = Quaternion.Euler(0f, 0f, -6f * (now.Minute + now.Second / 60f));
            _hourHand.localRotation = Quaternion.Euler(0f, 0f, -30f * (now.Hour % 12 + now.Minute / 60f));
        }
    }

    // ---------- rooms ----------

    void DressWalls(Transform room)
    {
        var panel = BrainLabLook.Lit(BrainLabLook.WallPanel, 0.35f);
        var rail = BrainLabLook.Lit(BrainLabLook.WallRail, 0.5f);
        foreach (Transform child in room)
        {
            if (!IsWall(child.name))
                continue;

            var scale = child.localScale;
            var thinX = scale.x < scale.z;
            var length = thinX ? scale.z : scale.x;
            var depth = (thinX ? scale.x : scale.z) + 0.03f;
            var size = thinX ? new Vector3(depth, 1f, length) : new Vector3(length, 1f, depth);
            var position = new Vector3(child.position.x, 0.5f, child.position.z);
            Part(_static, "WallPanel", position, Quaternion.identity, size, panel, 0f);
            var railSize = thinX ? new Vector3(depth + 0.02f, 0.05f, length) : new Vector3(length, 0.05f, depth + 0.02f);
            Part(_static, "WallRail", new Vector3(position.x, 1.02f, position.z), Quaternion.identity, railSize, rail, 0.01f);
        }

        // The old blue accent bar and window panel on the back wall make way for the screens.
        foreach (var name in new[] { "AccentNorth", "WindowPanel" })
        {
            var old = room.Find(name);
            if (old != null)
                old.gameObject.SetActive(false);
        }
    }

    static bool IsWall(string name) =>
        name.EndsWith("Wall") || name.Contains("FrontLeft") || name.Contains("FrontRight") ||
        name == "BrainHallDoorLeft" || name == "BrainHallDoorRight";

    void TileFloor()
    {
        var floor = GameObject.Find("Plane");
        var renderer = floor != null ? floor.GetComponent<Renderer>() : null;
        if (renderer == null)
            return;

        var material = BrainLabLook.Lit(BrainLabLook.Floor, 0.55f);
        material = new Material(material) { name = "BrainLab Floor Tiles" };
        material.SetColor("_BaseColor", new Color(0.80f, 0.83f, 0.85f));
        material.SetTexture("_BaseMap", BrainLabLook.FloorTiles);
        var size = renderer.bounds.size;
        material.SetTextureScale("_BaseMap", new Vector2(size.x / 0.6f, size.z / 0.6f));
        renderer.sharedMaterial = material;
    }

    void CeilingPanels(IEnumerable<Vector3> centers)
    {
        var light = BrainLabLook.Emissive(Color.white, new Color(1.35f, 1.38f, 1.42f));
        var frame = BrainLabLook.Lit(BrainLabLook.Steel, 0.5f, 0.6f);
        foreach (var center in centers)
        {
            var position = new Vector3(center.x, RoomHeight - 0.075f, center.z);
            Part(_static, "CeilingFrame", position + Vector3.up * 0.005f, Quaternion.identity, new Vector3(1.24f, 0.02f, 0.64f), frame, 0.005f, false);
            Part(_static, "CeilingLightPanel", position - Vector3.up * 0.006f, Quaternion.identity, new Vector3(1.18f, 0.012f, 0.58f), light, 0.004f, false);
        }
    }

    void FurnishHub()
    {
        CeilingPanels(new[] { new Vector3(-1.3f, 0f, -5.7f), new Vector3(1.3f, 0f, -5.7f), new Vector3(-1.3f, 0f, -3.3f), new Vector3(1.3f, 0f, -3.3f) });

        Cabinet(new Vector3(-1.65f, 0f, -6.71f), Facing.North);
        Cabinet(new Vector3(1.65f, 0f, -6.71f), Facing.North);
        var desk = LabTable(new Vector3(0f, 0f, -6.5f), Facing.North, 1.5f);
        Microscope(desk, new Vector3(-0.4f, 0f, 0f));
        SpecimenJars(desk, new Vector3(0.35f, 0f, 0.05f));

        Monitor("MRI Monitor", new Vector3(-2.53f, 1.72f, -5.0f), Facing.East, new Vector2(1.2f, 0.72f),
            BrainLabLook.AxialMri, "МРТ, аксиальный срез", "Т1-взвешенное изображение");
        EegMonitor(new Vector3(2.53f, 1.72f, -5.6f), Facing.West, new Vector2(1.0f, 0.6f));
        Clock(new Vector3(0f, 2.45f, -6.93f), Facing.North);
        Sign(new Vector3(0.35f, 2.62f, -2.07f), Facing.South, new Vector2(2.8f, 0.34f), "ЛАБОРАТОРИЯ НЕЙРОАНАТОМИИ");
    }

    void FurnishLab(Transform room)
    {
        CeilingPanels(new[]
        {
            new Vector3(0f, 0f, -0.6f), new Vector3(0f, 0f, 1.7f), new Vector3(0f, 0f, 4.0f),
            new Vector3(-1.8f, 0f, 6.6f), new Vector3(1.8f, 0f, 6.6f), new Vector3(0f, 0f, 8.4f),
            new Vector3(-1.8f, 0f, 10.2f), new Vector3(1.8f, 0f, 10.2f), new Vector3(-1.8f, 0f, 12.1f), new Vector3(1.8f, 0f, 12.1f)
        });

        DoorHandle();

        // A lintel over the hall doorway, so the opening is door-height instead of reaching the ceiling.
        var doorWall = room != null ? room.Find("BrainHallDoorLeft") : null;
        if (doorWall != null && doorWall.TryGetComponent<Renderer>(out var doorWallRenderer))
        {
            var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintel.name = "BrainHallDoorLintel";
            Destroy(lintel.GetComponent<Collider>());
            lintel.transform.SetParent(_static, false);
            lintel.transform.position = new Vector3(0f, (2.42f + RoomHeight) * 0.5f, 5.4f);
            lintel.transform.localScale = new Vector3(1.82f, RoomHeight - 2.42f, 0.12f);
            lintel.GetComponent<Renderer>().sharedMaterial = doorWallRenderer.sharedMaterial;
        }

        // Corridor: handrails and an information screen.
        Handrail(-0.97f, -1.7f, 5.1f);
        Handrail(0.97f, -1.7f, 5.1f);
        Monitor("Corridor Screen", new Vector3(0.98f, 1.65f, 1.8f), Facing.West, new Vector2(0.9f, 0.54f),
            BrainLabLook.SagittalMri, "Сагиттальный срез", "мозжечок и ствол мозга внизу справа");
        Sign(new Vector3(0f, 2.62f, 5.33f), Facing.South, new Vector2(1.9f, 0.28f), "АНАТОМИЧЕСКИЙ ЗАЛ");

        // Hall (7.2 x 7.6 m): the showcase brain in the middle of the back wall with the EEG and the X-ray
        // light box either side; the MRI screen above the microscope table on the left wall.
        const float back = 12.93f;
        Monitor("MRI Wall Screen", new Vector3(-3.53f, 1.82f, 10.4f), Facing.East, new Vector2(1.5f, 0.84f),
            BrainLabLook.AxialMri, "МРТ головного мозга", "аксиальный срез на уровне базальных ядер");
        EegMonitor(new Vector3(-2.2f, 1.7f, back), Facing.South, new Vector2(1.1f, 0.66f));
        LightBox(new Vector3(2.2f, 1.7f, back), Facing.South);
        Clock(new Vector3(0f, 2.62f, 5.47f), Facing.North);

        // Furniture along the side walls, leaving the centre of the hall free around the pedestal.
        // Furniture stands against the walls; the 1.5 m around the pedestal, the stands and the door swing stay free.
        var leftTable = LabTable(new Vector3(-3.17f, 0f, 10.4f), Facing.East, 1.4f);
        Microscope(leftTable, new Vector3(-0.3f, 0f, 0f));
        SpecimenJars(leftTable, new Vector3(0.35f, 0f, 0.05f));
        var rightTable = LabTable(new Vector3(3.17f, 0f, 10.2f), Facing.West, 1.4f);
        SpecimenJars(rightTable, new Vector3(-0.35f, 0f, 0.05f));
        Tablet(rightTable, new Vector3(0.25f, 0f, 0.02f));
        Cabinet(new Vector3(3.31f, 0f, 12.2f), Facing.West);
        Cabinet(new Vector3(-3.31f, 0f, 12.2f), Facing.East);
        MedicalCart(new Vector3(-3.1f, 0f, 8.7f), Facing.East);

        // Graphite pedestal so the coloured brain stands out against the light room.
        if (room != null)
        {
            var graphite = BrainLabLook.Lit(BrainLabLook.Graphite, 0.6f, 0.2f);
            foreach (var name in new[] { "PedestalBase", "PedestalColumn" })
            {
                var part = room.Find(name);
                if (part != null && part.TryGetComponent<Renderer>(out var renderer))
                    renderer.sharedMaterial = graphite;
            }

            var top = room.Find("PedestalTop");
            if (top != null && top.TryGetComponent<Renderer>(out var topRenderer))
                topRenderer.sharedMaterial = BrainLabLook.Lit(BrainLabLook.Furniture, 0.8f);
        }
    }

    /// <summary>
    /// Turns the old sphere button into a lever handle on both faces of the hall door.
    /// The handle swings with the door; pressing it (ray + grab) opens or closes the door.
    /// </summary>
    static void DoorHandle()
    {
        var door = FindAnyObjectByType<BrainLabDoor>();
        var button = FindAnyObjectByType<BrainLabDoorButton>();
        if (door == null || door.Leaf == null || button == null)
            return;

        var handle = button.transform;
        if (handle.TryGetComponent<MeshRenderer>(out var oldRenderer))
            Destroy(oldRenderer);
        if (handle.TryGetComponent<MeshFilter>(out var oldFilter))
            Destroy(oldFilter);
        foreach (var oldCollider in handle.GetComponents<Collider>())
            DestroyImmediate(oldCollider);

        // On the free edge of the leaf (the hinge is the door transform itself), at hand height.
        handle.SetParent(door.transform, false);
        handle.localScale = Vector3.one;
        handle.localRotation = Quaternion.identity;
        var leafWidth = door.Leaf.localScale.x;
        var leafThickness = door.Leaf.localScale.z;
        handle.localPosition = new Vector3(door.Leaf.localPosition.x + leafWidth * 0.5f - 0.13f, 1.02f, door.Leaf.localPosition.z);

        var steel = BrainLabLook.Lit(new Color(0.78f, 0.8f, 0.82f), 0.85f, 0.9f);
        var levers = new Transform[2];
        for (var side = 0; side < 2; side++)
        {
            var sign = side == 0 ? -1f : 1f;
            var face = sign * (leafThickness * 0.5f);
            Local(handle, "HandlePlate", new Vector3(0f, -0.02f, face + sign * 0.006f), new Vector3(0.055f, 0.2f, 0.012f), steel, 0.006f, false);

            // The lever turns about the rosette; its free end points towards the hinge.
            var pivot = new GameObject("LeverPivot").transform;
            pivot.SetParent(handle, false);
            pivot.localPosition = new Vector3(0f, 0.03f, face + sign * 0.05f);
            levers[side] = pivot;
            Cylinder(pivot, "HandleNeck", new Vector3(0f, 0f, -sign * 0.022f), 0.012f, 0.05f, steel, new Vector3(90f, 0f, 0f));
            Local(pivot, "HandleLever", new Vector3(-0.065f, 0f, 0f), new Vector3(0.14f, 0.024f, 0.024f), steel, 0.01f, false);

            // Unity Sphere primitive: the rounded end of the lever.
            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob.name = "HandleKnob";
            Destroy(knob.GetComponent<Collider>());
            knob.transform.SetParent(pivot, false);
            knob.transform.localPosition = new Vector3(-0.135f, 0f, 0f);
            knob.transform.localScale = Vector3.one * 0.034f;
            knob.GetComponent<MeshRenderer>().sharedMaterial = steel;
        }
        button.SetLevers(levers);

        // One generous box around both levers, so the ray finds the handle easily.
        var box = handle.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(-0.06f, 0.01f, 0f);
        box.size = new Vector3(0.22f, 0.2f, leafThickness + 0.16f);
        var interactable = button.Interactable;
        if (interactable != null)
        {
            // Re-register with the interaction manager so it knows the new collider.
            interactable.enabled = false;
            interactable.colliders.Clear();
            interactable.colliders.Add(box);
            interactable.enabled = true;
        }
    }

    // ---------- furniture ----------

    enum Facing { North, South, East, West }

    /// <summary>Rotation whose local -Z (the front of every piece) points in the given direction.</summary>
    static Quaternion Rotation(Facing facing) => facing switch
    {
        Facing.North => Quaternion.LookRotation(Vector3.back),
        Facing.South => Quaternion.LookRotation(Vector3.forward),
        Facing.East => Quaternion.LookRotation(Vector3.left),
        _ => Quaternion.LookRotation(Vector3.right)
    };

    Transform Root(string name, Vector3 position, Facing facing, Transform parent = null)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent != null ? parent : _static, false);
        root.SetPositionAndRotation(position, Rotation(facing));
        return root;
    }

    static GameObject Part(Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 size, Material material, float radius, bool castShadows = true)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        go.GetComponent<MeshFilter>().sharedMesh = BrainLabLook.RoundedBox(size, radius);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    static GameObject Local(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, float radius, bool castShadows = true)
    {
        var go = Part(parent, name, Vector3.zero, Quaternion.identity, size, material, radius, castShadows);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        return go;
    }

    static GameObject Cylinder(Transform parent, string name, Vector3 localPosition, float radius, float height, Material material, Vector3? axisEuler = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(axisEuler ?? Vector3.zero);
        go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    /// <summary>Lab table; returns a transform on the table top for placing items (local X along the table).</summary>
    Transform LabTable(Vector3 position, Facing facing, float length)
    {
        var root = Root("LabTable", position, facing);
        var top = BrainLabLook.Lit(BrainLabLook.Furniture, 0.45f);
        var steel = BrainLabLook.Lit(BrainLabLook.Steel, 0.6f, 0.8f);
        const float depth = 0.7f;
        const float height = 0.9f;
        Local(root, "Top", new Vector3(0f, height - 0.02f, 0f), new Vector3(length, 0.04f, depth), top, 0.012f);
        Local(root, "Shelf", new Vector3(0f, 0.22f, 0f), new Vector3(length - 0.1f, 0.025f, depth - 0.12f), steel, 0.006f);
        for (var sx = -1; sx <= 1; sx += 2)
        for (var sz = -1; sz <= 1; sz += 2)
            Cylinder(root, "Leg", new Vector3(sx * (length * 0.5f - 0.06f), (height - 0.04f) * 0.5f, sz * (depth * 0.5f - 0.06f)), 0.022f, height - 0.04f, steel);

        var surface = new GameObject("TableSurface").transform;
        surface.SetParent(root, false);
        surface.localPosition = new Vector3(0f, height, 0f);
        return surface;
    }

    void Cabinet(Vector3 position, Facing facing)
    {
        var root = Root("Cabinet", position, facing);
        var body = BrainLabLook.Lit(BrainLabLook.Furniture, 0.4f);
        var glass = BrainLabLook.Lit(BrainLabLook.Glass, 0.95f, 0.1f);
        var steel = BrainLabLook.Lit(BrainLabLook.Steel, 0.6f, 0.8f);
        var plinth = BrainLabLook.Lit(BrainLabLook.Graphite, 0.4f);
        const float width = 0.9f;
        const float depth = 0.45f;
        const float height = 2.0f;
        Local(root, "Plinth", new Vector3(0f, 0.04f, 0f), new Vector3(width - 0.04f, 0.08f, depth - 0.04f), plinth, 0.01f);
        Local(root, "Body", new Vector3(0f, 0.08f + (height - 0.08f) * 0.5f, 0f), new Vector3(width, height - 0.08f, depth), body, 0.02f);
        var front = -depth * 0.5f - 0.008f;
        for (var side = -1; side <= 1; side += 2)
        {
            var x = side * width * 0.25f;
            Local(root, "GlassDoor", new Vector3(x, 1.45f, front), new Vector3(width * 0.5f - 0.04f, 0.95f, 0.02f), glass, 0.008f);
            Local(root, "LowerDoor", new Vector3(x, 0.5f, front), new Vector3(width * 0.5f - 0.04f, 0.78f, 0.02f), body, 0.008f);
            Local(root, "Handle", new Vector3(-side * 0.04f, 0.95f, front - 0.02f), new Vector3(0.016f, 0.16f, 0.02f), steel, 0.006f);
        }
    }

    void Microscope(Transform surface, Vector3 localPosition)
    {
        var root = new GameObject("Microscope").transform;
        root.SetParent(surface, false);
        root.localPosition = localPosition;
        var dark = BrainLabLook.Lit(BrainLabLook.Graphite, 0.5f, 0.3f);
        var white = BrainLabLook.Lit(BrainLabLook.Furniture, 0.6f);
        var steel = BrainLabLook.Lit(BrainLabLook.Steel, 0.7f, 0.9f);
        Local(root, "Base", new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.04f, 0.24f), white, 0.015f);
        Local(root, "Arm", new Vector3(0f, 0.17f, 0.08f), new Vector3(0.05f, 0.28f, 0.06f), white, 0.015f);
        Local(root, "Stage", new Vector3(0f, 0.13f, -0.01f), new Vector3(0.14f, 0.012f, 0.12f), dark, 0.004f);
        Cylinder(root, "Tube", new Vector3(0f, 0.3f, 0.02f), 0.022f, 0.16f, dark, new Vector3(-25f, 0f, 0f));
        Cylinder(root, "Objective", new Vector3(0f, 0.2f, -0.01f), 0.014f, 0.05f, steel);
        Cylinder(root, "Eyepiece", new Vector3(0f, 0.385f, 0.06f), 0.016f, 0.05f, steel, new Vector3(-25f, 0f, 0f));
    }

    void SpecimenJars(Transform surface, Vector3 localPosition)
    {
        var glass = BrainLabLook.Lit(new Color(0.78f, 0.88f, 0.9f), 0.95f);
        var liquid = BrainLabLook.Lit(new Color(0.85f, 0.78f, 0.62f), 0.8f);
        var lid = BrainLabLook.Lit(BrainLabLook.Teal, 0.5f);
        for (var i = 0; i < 3; i++)
        {
            var offset = localPosition + new Vector3(i * 0.13f - 0.13f, 0f, (i % 2) * 0.08f);
            var height = 0.14f + 0.03f * i;
            var root = new GameObject("SpecimenJar").transform;
            root.SetParent(surface, false);
            root.localPosition = offset;
            Cylinder(root, "Glass", new Vector3(0f, height * 0.5f, 0f), 0.05f, height, glass);
            Cylinder(root, "Specimen", new Vector3(0f, height * 0.38f, 0f), 0.035f, height * 0.5f, liquid);
            Cylinder(root, "Lid", new Vector3(0f, height + 0.01f, 0f), 0.053f, 0.02f, lid);
        }
    }

    void Tablet(Transform surface, Vector3 localPosition)
    {
        var dark = BrainLabLook.Lit(BrainLabLook.Graphite, 0.7f);
        var tablet = Local(surface, "Tablet", localPosition + new Vector3(0f, 0.006f, 0f), new Vector3(0.26f, 0.012f, 0.18f), dark, 0.005f).transform;
        tablet.localRotation = Quaternion.Euler(0f, 18f, 0f);
        var screen = Local(tablet, "TabletScreen", new Vector3(0f, 0.007f, 0f), new Vector3(0.23f, 0.002f, 0.15f), BrainLabLook.Emissive(Color.black, Color.white * 0.9f, BrainLabLook.SagittalMri), 0f, false);
        screen.transform.localRotation = Quaternion.identity;
    }

    void MedicalCart(Vector3 position, Facing facing)
    {
        var root = Root("MedicalCart", position, facing);
        var white = BrainLabLook.Lit(BrainLabLook.Furniture, 0.5f);
        var steel = BrainLabLook.Lit(BrainLabLook.Steel, 0.6f, 0.8f);
        var dark = BrainLabLook.Lit(BrainLabLook.Graphite, 0.4f);
        Local(root, "LowerTray", new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.05f, 0.42f), white, 0.015f);
        Local(root, "UpperTray", new Vector3(0f, 0.82f, 0f), new Vector3(0.55f, 0.05f, 0.42f), white, 0.015f);
        Local(root, "Drawer", new Vector3(0f, 0.68f, -0.205f), new Vector3(0.5f, 0.14f, 0.02f), BrainLabLook.Lit(BrainLabLook.Teal, 0.5f), 0.008f);
        for (var sx = -1; sx <= 1; sx += 2)
        for (var sz = -1; sz <= 1; sz += 2)
        {
            Cylinder(root, "Post", new Vector3(sx * 0.24f, 0.5f, sz * 0.18f), 0.014f, 0.66f, steel);
            Cylinder(root, "Wheel", new Vector3(sx * 0.24f, 0.04f, sz * 0.18f), 0.04f, 0.03f, dark, new Vector3(0f, 0f, 90f));
        }

        Cylinder(root, "Pole", new Vector3(0.15f, 1.05f, 0.1f), 0.015f, 0.42f, steel);
        var monitor = Monitor("Vitals Monitor", root.TransformPoint(new Vector3(0.05f, 1.36f, 0.02f)), facing, new Vector2(0.4f, 0.26f), null, "ЭЭГ  α 10 Гц", "", root);
        AddEegTraces(monitor, new Vector2(0.4f, 0.26f), 2);
    }

    void Handrail(float x, float zStart, float zEnd)
    {
        var steel = BrainLabLook.Lit(BrainLabLook.Steel, 0.75f, 0.9f);
        var root = new GameObject("Handrail").transform;
        root.SetParent(_static, false);
        var length = zEnd - zStart;
        var rail = Cylinder(root, "Rail", Vector3.zero, 0.02f, length, steel, new Vector3(90f, 0f, 0f));
        rail.transform.position = new Vector3(x, 0.92f, (zStart + zEnd) * 0.5f);
        for (var z = zStart + 0.3f; z < zEnd; z += 1.5f)
        {
            var bracket = Part(root, "RailBracket", new Vector3(x + Mathf.Sign(x) * 0.02f, 0.92f, z), Quaternion.identity, new Vector3(0.05f, 0.03f, 0.03f), steel, 0.008f);
            bracket.transform.SetParent(root, true);
        }
    }

    // ---------- screens and signs ----------

    Transform Monitor(string name, Vector3 position, Facing facing, Vector2 size, Texture image, string title, string subtitle, Transform parent = null)
    {
        var root = Root(name, position, facing, parent);
        var bezel = BrainLabLook.Lit(BrainLabLook.Graphite, 0.65f, 0.2f);
        Local(root, "Bezel", new Vector3(0f, 0f, 0.025f), new Vector3(size.x + 0.06f, size.y + 0.06f, 0.05f), bezel, 0.012f);

        var screenMaterial = image != null
            ? BrainLabLook.Emissive(Color.black, new Color(0.95f, 0.98f, 1f), image)
            : BrainLabLook.Emissive(new Color(0.02f, 0.04f, 0.05f), new Color(0.015f, 0.035f, 0.045f));
        var screen = Local(root, "Screen", new Vector3(0f, 0f, -0.002f), new Vector3(size.x, size.y, 0.002f), screenMaterial, 0f, false);
        var textWidth = size.x;
        if (image != null)
        {
            // Square MRI image on the right of a dark wide screen, text in the column on the left.
            var side = size.y * 0.94f;
            screen.transform.localScale = new Vector3(side / size.x, side / size.y, 1f);
            screen.transform.localPosition = new Vector3(size.x * 0.5f - side * 0.5f - size.y * 0.03f, 0f, -0.002f);
            Local(root, "ScreenBackground", new Vector3(0f, 0f, -0.0015f), new Vector3(size.x, size.y, 0.001f),
                BrainLabLook.Emissive(new Color(0.01f, 0.015f, 0.02f), new Color(0.012f, 0.02f, 0.026f)), 0f, false);
            textWidth = size.x - side - size.y * 0.1f;
        }

        if (!string.IsNullOrEmpty(title))
            ScreenText(root, size, textWidth, title, subtitle);
        return root;
    }

    void EegMonitor(Vector3 position, Facing facing, Vector2 size)
    {
        var monitor = Monitor("EEG Monitor", position, facing, size, null, "ЭЭГ  ·  4 отведения", "Fp1   C3   O1   T4");
        AddEegTraces(monitor, size, 4);
    }

    void AddEegTraces(Transform monitor, Vector2 size, int channels)
    {
        var material = BrainLabLook.Emissive(BrainLabLook.TealLight, BrainLabLook.TealLight * 1.6f);
        for (var i = 0; i < channels; i++)
        {
            var go = new GameObject("EegTrace");
            go.transform.SetParent(monitor, false);
            var usable = size.y * 0.62f;
            var y = size.y * 0.16f - usable * 0.5f + usable * (i + 0.5f) / channels;
            go.transform.localPosition = new Vector3(0f, -y + size.y * 0.06f, -0.006f);
            go.transform.localScale = new Vector3(size.x * 0.9f, usable / channels * 0.8f, 1f);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 96;
            line.widthMultiplier = 0.004f;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.TransformZ;
            _eegLines.Add(line);
            _eegSeeds.Add(i * 7.3f + _eegLines.Count * 1.7f);
        }
    }

    void LightBox(Vector3 position, Facing facing)
    {
        var root = Root("XRayLightBox", position, facing);
        var frame = BrainLabLook.Lit(BrainLabLook.Furniture, 0.4f);
        Local(root, "Frame", new Vector3(0f, 0f, 0.03f), new Vector3(0.96f, 0.72f, 0.06f), frame, 0.015f);
        Local(root, "LightPanel", new Vector3(0f, 0f, -0.001f), new Vector3(0.88f, 0.62f, 0.002f),
            BrainLabLook.Emissive(Color.white, new Color(1.25f, 1.3f, 1.35f)), 0f, false);
        // Two X-ray films clipped to the panel.
        for (var i = 0; i < 2; i++)
        {
            var film = Local(root, "Film", new Vector3(-0.21f + i * 0.42f, -0.01f, -0.004f), new Vector3(0.38f, 0.5f, 0.001f),
                BrainLabLook.Emissive(Color.black, new Color(0.9f, 0.95f, 1f), i == 0 ? BrainLabLook.SagittalMri : BrainLabLook.AxialMri), 0f, false);
            Local(root, "Clip", new Vector3(-0.21f + i * 0.42f, 0.27f, -0.008f), new Vector3(0.08f, 0.025f, 0.01f), BrainLabLook.Lit(BrainLabLook.Steel, 0.7f, 0.9f), 0.004f);
            film.name = "XRayFilm";
        }

        var caption = new GameObject("Caption").transform;
        caption.SetParent(root, false);
        caption.localPosition = new Vector3(0f, -0.43f, 0f);
        WorldText(caption, new Vector2(0.9f, 0.08f), "Негатоскоп: сагиттальный и аксиальный срезы", 0.032f, BrainLabLook.TextMuted, FontStyles.Normal);
    }

    void Clock(Vector3 position, Facing facing)
    {
        var root = Root("WallClock", position, facing, transform);
        var white = BrainLabLook.Lit(Color.white, 0.6f);
        var dark = BrainLabLook.Lit(BrainLabLook.Graphite, 0.5f);
        var accent = BrainLabLook.Lit(BrainLabLook.Teal, 0.5f);
        Cylinder(root, "Rim", new Vector3(0f, 0f, 0.02f), 0.19f, 0.04f, dark, new Vector3(90f, 0f, 0f));
        Cylinder(root, "Face", new Vector3(0f, 0f, -0.001f), 0.175f, 0.01f, white, new Vector3(90f, 0f, 0f));
        for (var h = 0; h < 12; h++)
        {
            var mark = Local(root, "Mark", Vector3.zero, new Vector3(0.008f, h % 3 == 0 ? 0.035f : 0.02f, 0.004f), dark, 0f, false).transform;
            var angle = h * 30f * Mathf.Deg2Rad;
            mark.localPosition = new Vector3(Mathf.Sin(angle) * 0.15f, Mathf.Cos(angle) * 0.15f, -0.008f);
            mark.localRotation = Quaternion.Euler(0f, 0f, -h * 30f);
        }

        _hourHand = Hand(root, 0.085f, 0.012f, dark, -0.010f);
        _minuteHand = Hand(root, 0.13f, 0.008f, dark, -0.012f);
        _secondHand = Hand(root, 0.14f, 0.003f, accent, -0.014f);
    }

    static Transform Hand(Transform clock, float length, float width, Material material, float z)
    {
        var pivot = new GameObject("ClockHand").transform;
        pivot.SetParent(clock, false);
        pivot.localPosition = new Vector3(0f, 0f, z);
        Local(pivot, "HandMesh", new Vector3(0f, length * 0.4f, 0f), new Vector3(width, length, 0.003f), material, 0f, false);
        return pivot;
    }

    void Sign(Vector3 position, Facing facing, Vector2 size, string text)
    {
        var root = Root("Sign", position, facing);
        Local(root, "SignPlate", new Vector3(0f, 0f, 0.012f), new Vector3(size.x, size.y, 0.024f), BrainLabLook.Lit(BrainLabLook.Navy, 0.5f), 0.01f);
        Local(root, "SignStripe", new Vector3(-size.x * 0.5f + 0.03f, 0f, -0.001f), new Vector3(0.02f, size.y * 0.6f, 0.002f), BrainLabLook.Lit(BrainLabLook.TealLight, 0.5f), 0f, false);
        var label = new GameObject("SignText").transform;
        label.SetParent(root, false);
        label.localPosition = new Vector3(0.02f, 0f, -0.003f);
        WorldText(label, new Vector2(size.x - 0.12f, size.y), text, size.y * 0.3f, BrainLabLook.TextLight, FontStyles.Bold);
    }

    static void ScreenText(Transform monitor, Vector2 size, float width, string title, string subtitle)
    {
        var margin = size.y * 0.06f;
        var columnWidth = width - margin * 2f;
        var left = -size.x * 0.5f + margin + columnWidth * 0.5f;

        var top = new GameObject("ScreenTitle").transform;
        top.SetParent(monitor, false);
        top.localPosition = new Vector3(left, size.y * 0.5f - margin - size.y * 0.07f, -0.004f);
        WorldText(top, new Vector2(columnWidth, size.y * 0.14f), title, size.y * 0.075f, BrainLabLook.TealLight, FontStyles.Bold, TextAlignmentOptions.TopLeft, true);

        if (string.IsNullOrEmpty(subtitle))
            return;
        var bottom = new GameObject("ScreenSubtitle").transform;
        bottom.SetParent(monitor, false);
        bottom.localPosition = new Vector3(left, -size.y * 0.5f + margin + size.y * 0.12f, -0.004f);
        WorldText(bottom, new Vector2(columnWidth, size.y * 0.24f), subtitle, size.y * 0.055f, new Color(0.7f, 0.78f, 0.82f), FontStyles.Normal, TextAlignmentOptions.BottomLeft, true);
    }

    /// <summary>3D TextMeshPro (no canvas) facing the same way as its parent's front.</summary>
    static void WorldText(Transform parent, Vector2 size, string value, float height, Color color, FontStyles style, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool wrap = false)
    {
        var text = parent.gameObject.AddComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = size;
        text.text = value;
        text.fontSize = height * 10f;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.enableAutoSizing = !wrap;
        text.fontSizeMax = height * 10f;
        text.fontSizeMin = height * 4f;
        var font = BrainLabUiStyle.Font;
        if (font != null)
            text.font = font;
    }
}
