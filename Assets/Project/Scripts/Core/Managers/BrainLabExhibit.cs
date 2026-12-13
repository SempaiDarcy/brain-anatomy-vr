using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The two brains of the hall.
/// The training brain on the pedestal is shown 1.5 times larger and stays still, so pointing at it and
/// taking parts never fights a moving model. The showcase brain at the back wall is a separate copy,
/// about 1 m long, that floats above a lit plinth and turns slowly on its own, visible from the door.
/// It cannot be grabbed, but it answers the ray: pointing at a structure lights it up and shows its info card.
/// Its colliders sit far behind the training brain, so they never take the ray from it.
/// </summary>
public sealed class BrainLabExhibit : MonoBehaviour
{
    public const float TrainingScale = 1.5f;
    public const float ShowcaseLength = 1.0f;
    public const float DegreesPerSecond = 12f;
    public static readonly Vector3 ShowcaseCenter = new(0f, 1.55f, 11.75f);

    Transform _spinner;

    public static Transform Showcase { get; private set; }

    /// <summary>The copied structures (under the turning spinner).</summary>
    public static Transform ShowcaseModel { get; private set; }

    /// <summary>Scales the training brain about the bottom centre, so it still stands on the pedestal.</summary>
    public static void EnlargeTrainingBrain(Transform brainRoot)
    {
        if (brainRoot == null || brainRoot.parent != null && brainRoot.parent.name == "TrainingBrainScale")
            return;
        if (!TryGetBounds(brainRoot, out var bounds))
            return;

        var pivot = new GameObject("TrainingBrainScale").transform;
        pivot.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        pivot.SetParent(brainRoot.parent, true);
        brainRoot.SetParent(pivot, true);
        pivot.localScale *= TrainingScale;

        // Interpolation would keep each part at its old physics pose under the scaled parent and pull parts apart.
        foreach (var body in brainRoot.GetComponentsInChildren<Rigidbody>())
            body.interpolation = RigidbodyInterpolation.None;
    }

    /// <summary>Builds the showcase copy from the training brain's meshes.</summary>
    public static BrainLabExhibit CreateShowcase(Transform brainRoot)
    {
        if (brainRoot == null || Showcase != null)
            return null;

        var root = new GameObject("ShowcaseBrain");
        var exhibit = root.AddComponent<BrainLabExhibit>();
        var spinner = new GameObject("ShowcaseSpinner").transform;
        spinner.SetParent(root.transform, false);
        exhibit._spinner = spinner;

        // Copy every mesh with its pose relative to the training brain.
        var model = new GameObject("ShowcaseModel").transform;
        model.SetParent(spinner, false);
        var renderers = new System.Collections.Generic.List<Renderer>();
        var toLocal = brainRoot.worldToLocalMatrix;
        foreach (var source in brainRoot.GetComponentsInChildren<MeshRenderer>())
        {
            var filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;
            var copy = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
            copy.transform.SetParent(model, false);
            var matrix = toLocal * source.transform.localToWorldMatrix;
            copy.transform.localPosition = matrix.GetColumn(3);
            copy.transform.localRotation = matrix.rotation;
            copy.transform.localScale = matrix.lossyScale;
            copy.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var renderer = copy.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderers.Add(renderer);
            // Exact (non-convex) shape for the ray; the spinner's kinematic body moves them as one.
            copy.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        }
        model.localRotation = brainRoot.rotation;

        // Size and centre it over the plinth.
        if (TryGetBounds(model, out var bounds))
        {
            var longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (longest > 0.0001f)
                model.localScale = Vector3.one * (ShowcaseLength / longest);
            TryGetBounds(model, out bounds);
            model.position += spinner.position - bounds.center;
        }
        root.transform.position = ShowcaseCenter;

        var body = spinner.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        BrainLabShowcaseHover.Attach(model.gameObject);

        BrainLabBrainColors.RegisterShowcase(renderers);
        exhibit.BuildPlinth();
        Showcase = root.transform;
        ShowcaseModel = model;
        return exhibit;
    }

    void OnDestroy()
    {
        if (Showcase == transform)
        {
            Showcase = null;
            ShowcaseModel = null;
        }
    }

    void Update()
    {
        if (_spinner == null)
            return;
        // Holds still while the learner reads about a structure, so the pointed part does not turn away.
        if (BrainLabShowcaseHover.Current != null && BrainLabShowcaseHover.Current.IsPointed)
            return;
        _spinner.Rotate(Vector3.up, DegreesPerSecond * Time.deltaTime, Space.World);
        // A slow breathing float, a couple of centimetres.
        _spinner.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 0.7f) * 0.02f, 0f);
    }

    void BuildPlinth()
    {
        var floorY = -ShowcaseCenter.y;
        var graphite = BrainLabLook.Lit(BrainLabLook.Graphite, 0.65f, 0.25f);
        var glow = BrainLabLook.Emissive(BrainLabLook.TealLight, BrainLabLook.TealLight * 1.3f);
        var top = 0.82f;

        Disc("PlinthBase", floorY + 0.03f, 0.78f, 0.06f, graphite);
        Disc("PlinthBody", floorY + top * 0.5f, 0.6f, top - 0.06f, graphite, solid: true);
        Disc("PlinthRing", floorY + top - 0.03f, 0.63f, 0.025f, glow);
        Disc("PlinthTop", floorY + top, 0.6f, 0.03f, BrainLabLook.Lit(BrainLabLook.Furniture, 0.85f));
        // A faint emitter disc the brain seems to float on.
        Disc("PlinthEmitter", floorY + top + 0.02f, 0.32f, 0.01f, BrainLabLook.Emissive(new Color(0.75f, 0.95f, 0.97f), new Color(0.6f, 1.1f, 1.15f)));

        var light = new GameObject("ShowcaseLight").AddComponent<Light>();
        light.transform.SetParent(transform, false);
        light.transform.localPosition = new Vector3(0f, 1.3f, -0.6f);
        light.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -1.3f, 0.6f));
        light.type = LightType.Spot;
        light.spotAngle = 55f;
        light.range = 4f;
        light.intensity = 3.2f;
        light.color = new Color(1f, 0.97f, 0.93f);
        light.shadows = LightShadows.None;

        var rim = new GameObject("ShowcaseRim").AddComponent<Light>();
        rim.transform.SetParent(transform, false);
        rim.transform.localPosition = new Vector3(0f, -0.2f, 0.9f);
        rim.type = LightType.Point;
        rim.range = 2.2f;
        rim.intensity = 1.2f;
        rim.color = new Color(0.55f, 0.9f, 0.95f);
        rim.shadows = LightShadows.None;

        // Caption on the front of the plinth.
        var caption = new GameObject("ShowcaseCaption", typeof(TextMeshPro));
        caption.transform.SetParent(transform, false);
        caption.transform.localPosition = new Vector3(0f, floorY + top * 0.55f, -0.612f);
        var text = caption.GetComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = new Vector2(0.95f, 0.3f);
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 0.5f;
        text.color = new Color(0.92f, 0.95f, 0.96f);
        if (BrainLabUiStyle.Font != null)
            text.font = BrainLabUiStyle.Font;
        text.text = "<b>ГОЛОВНОЙ МОЗГ ЧЕЛОВЕКА</b>\n<size=70%><color=#7fd3d6>демонстрационная модель · 110 структур</color></size>";
    }

    void Disc(string name, float y, float radius, float height, Material material, bool solid = false)
    {
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name;
        Destroy(disc.GetComponent<Collider>());
        // The plinth body is solid: neither the body nor the head goes through it.
        if (solid)
            disc.AddComponent<BoxCollider>().size = new Vector3(1f, 2f, 1f);
        disc.transform.SetParent(transform, false);
        disc.transform.localPosition = new Vector3(0f, y, 0f);
        disc.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        disc.GetComponent<MeshRenderer>().sharedMaterial = material;
        disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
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
