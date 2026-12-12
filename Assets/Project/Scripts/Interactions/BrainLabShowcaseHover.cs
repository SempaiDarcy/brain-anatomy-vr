using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Makes the showcase brain answer the ray like the training brain: the structure under the ray glows and its info
/// card appears beside the showcase. The whole copy is one hover-only interactable (it cannot be grabbed); which
/// structure is pointed at comes from the ray's own hit point.
/// </summary>
public sealed class BrainLabShowcaseHover : MonoBehaviour
{
    const float LingerSeconds = 0.3f;

    readonly RaycastHit[] _hits = new RaycastHit[16];

    XRSimpleInteractable _interactable;
    BrainLabInfoCard _card;
    MeshRenderer _pointed;
    float _lostFor;
    bool _pinned;

    public static BrainLabShowcaseHover Current { get; private set; }

    /// <summary>A structure of the showcase is under the ray (the showcase holds still meanwhile).</summary>
    public bool IsPointed => _pointed != null;

    public string PointedName => _pointed != null ? _pointed.name : null;
    public BrainLabInfoCard Card => _card;
    public XRSimpleInteractable Interactable => _interactable;

    public static BrainLabShowcaseHover Attach(GameObject model)
    {
        var hover = model.AddComponent<BrainLabShowcaseHover>();
        // The colliders are already on the structures, so the interactable picks all of them up.
        hover._interactable = model.AddComponent<XRSimpleInteractable>();
        hover._interactable.hoverEntered.AddListener(hover.OnHoverEntered);
        Current = hover;
        return hover;
    }

    void OnEnable() => BrainLabBrainColors.Changed += OnSchemeChanged;

    void OnDisable() => BrainLabBrainColors.Changed -= OnSchemeChanged;

    // The scheme repaints the showcase; the pointed structure keeps its glow in the new colours.
    void OnSchemeChanged(BrainLabBrainColors.Scheme scheme)
    {
        if (_pointed != null)
            _pointed.sharedMaterial = BrainLabBrainColors.HighlightOf(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(_pointed.name)));
    }

    void OnDestroy()
    {
        if (Current == this)
            Current = null;
        if (_interactable != null)
            _interactable.hoverEntered.RemoveListener(OnHoverEntered);
        if (_card != null)
            Destroy(_card.gameObject);
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        var target = Find(args.interactorObject);
        if (target != null)
        {
            _lostFor = 0f;
            Point(target);
        }
    }

    void Update()
    {
        MeshRenderer target = null;
        if (_interactable != null)
        {
            foreach (var interactor in _interactable.interactorsHovering)
            {
                target = Find(interactor);
                if (target != null)
                    break;
            }
        }

        if (target != null)
        {
            _lostFor = 0f;
            Point(target);
        }
        else if (_pointed != null && !_pinned)
        {
            // A short grace time, so the card does not flicker while the ray crosses a gap between structures.
            _lostFor += Time.deltaTime;
            if (_lostFor > LingerSeconds)
                Point(null);
        }
    }

    /// <summary>The structure the interactor points at: the ray's hit, or the nearest one for a hand.</summary>
    MeshRenderer Find(IXRHoverInteractor interactor)
    {
        if (interactor is IXRRayProvider ray)
        {
            var origin = ray.GetOrCreateRayOrigin();
            if (origin != null)
            {
                var start = origin.position;
                var toEnd = ray.rayEndPoint - start;
                var distance = toEnd.magnitude;
                if (distance > 0.001f)
                {
                    var count = Physics.RaycastNonAlloc(start, toEnd / distance, _hits, distance + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    MeshRenderer nearest = null;
                    var best = float.MaxValue;
                    for (var i = 0; i < count; i++)
                    {
                        var hit = _hits[i];
                        if (hit.collider == null || !hit.collider.transform.IsChildOf(transform) || hit.distance >= best)
                            continue;
                        var renderer = hit.collider.GetComponent<MeshRenderer>();
                        if (renderer == null)
                            continue;
                        nearest = renderer;
                        best = hit.distance;
                    }
                    if (nearest != null)
                        return nearest;
                }
            }
        }

        var hand = (interactor as Component)?.transform;
        return hand != null ? Nearest(hand.position) : null;
    }

    MeshRenderer Nearest(Vector3 position)
    {
        MeshRenderer nearest = null;
        var best = float.MaxValue;
        foreach (var collider in GetComponentsInChildren<MeshCollider>())
        {
            var renderer = collider.GetComponent<MeshRenderer>();
            if (renderer == null)
                continue;
            var distance = (renderer.bounds.center - position).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                nearest = renderer;
            }
        }
        return nearest;
    }

    /// <summary>Points at a structure and keeps it pointed without a ray (screenshots, demonstrations); null releases.</summary>
    public void Pin(MeshRenderer renderer)
    {
        Point(renderer);
        _pinned = renderer != null;
    }

    /// <summary>Lights up a structure of the showcase and shows its card (null clears).</summary>
    public void Point(MeshRenderer renderer)
    {
        _pinned = false;
        if (renderer == _pointed)
            return;

        if (_pointed != null)
            _pointed.sharedMaterial = BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(_pointed.name));
        _pointed = renderer;

        if (renderer == null)
        {
            if (_card != null)
                _card.Hide();
            return;
        }

        renderer.sharedMaterial = BrainLabBrainColors.HighlightOf(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(renderer.name)));
        if (_card == null)
            _card = BrainLabInfoCard.Create("ShowcaseInfoCard");
        _card.Show(renderer.name, BrainStructureRussianNameMap.Resolve(renderer.name), renderer, ModelBounds(), followTarget: false);
        BrainLabAudio.PlayAt(BrainLabSound.Hover, renderer.bounds.center, 0.4f);
        BrainLabAchievements.OnShowcaseStructure(renderer.name);
    }

    Bounds ModelBounds()
    {
        var found = false;
        var bounds = default(Bounds);
        foreach (var collider in GetComponentsInChildren<MeshCollider>())
        {
            var renderer = collider.GetComponent<MeshRenderer>();
            if (renderer == null)
                continue;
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
        return found ? bounds : new Bounds(transform.position, Vector3.one);
    }
}
