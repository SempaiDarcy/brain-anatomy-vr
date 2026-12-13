using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Keeps the learner's head out of walls, the closed door and furniture with colliders.
/// When the tracked head moves (leaning in a headset, or W/A/S/D of the editor's simulated headset), its path is
/// swept with a small sphere; if it would enter a solid collider, the rig is shifted back by the same amount, so the
/// head slides along the wall instead of going through it. A head that still ends up inside (after a teleport next to
/// a wall, for example) is pushed out, and the view darkens if that is not possible.
/// Without a real headset (editor simulator, desktop) it also keeps the eyes at standing height,
/// because the simulated head can be lowered to the floor with Q and keeps that height across scenes.
/// </summary>
[RequireComponent(typeof(XROrigin))]
[DefaultExecutionOrder(1000)]
public sealed class BrainLabHeadGuard : MonoBehaviour
{
    public const float Radius = 0.16f;
    public const float StandingEyeHeight = 1.6f;
    public const float MinEyeHeight = 1.3f;
    public const float MaxEyeHeight = 1.95f;
    const float Skin = 0.01f;
    const int Mask = Physics.DefaultRaycastLayers & ~(1 << 2) & ~(1 << 5);

    readonly RaycastHit[] _hits = new RaycastHit[24];
    readonly Collider[] _overlaps = new Collider[24];

    XROrigin _origin;
    Behaviour _poseDriver;
    SphereCollider _probe;
    Vector3 _lastHead;
    bool _hasLast;

    /// <summary>How far the head was pushed back during the last frame (for tests and diagnostics).</summary>
    public float LastCorrection { get; private set; }

    /// <summary>No headset: the editor's simulated head or a plain monitor.</summary>
    public static bool SimulatedHead => !UnityEngine.XR.XRSettings.isDeviceActive;

    void Awake()
    {
        _origin = GetComponent<XROrigin>();
        FindPoseDriver();
    }

    void FindPoseDriver()
    {
        if (_origin == null || _origin.Camera == null)
            return;
        foreach (var behaviour in _origin.Camera.GetComponents<Behaviour>())
            if (behaviour != null && behaviour.GetType().Name.Contains("TrackedPoseDriver"))
                _poseDriver = behaviour;
    }

    /// <summary>The camera is driven by tracking (tests that place the camera by hand switch the driver off).</summary>
    bool Tracked => _poseDriver == null || _poseDriver.enabled;

    /// <summary>Forget the last head position, after the rig was placed on purpose.</summary>
    public void Forget() => _hasLast = false;

    /// <summary>Standing eye height for the simulated head (a real headset reports the real one).</summary>
    public void ResetEyeHeight()
    {
        if (SimulatedHead && Tracked)
            SetEyeHeight(StandingEyeHeight);
    }

    void SetEyeHeight(float height)
    {
        if (_origin == null || _origin.Camera == null || _origin.CameraFloorOffsetObject == null)
            return;
        var offset = _origin.CameraFloorOffsetObject.transform;
        var delta = height - _origin.CameraInOriginSpaceHeight;
        offset.localPosition += new Vector3(0f, delta, 0f);
    }

    void LateUpdate()
    {
        LastCorrection = 0f;
        if (_origin == null || _origin.Camera == null)
            return;
        if (!Tracked)
        {
            _hasLast = false;
            return;
        }

        if (SimulatedHead)
        {
            var height = _origin.CameraInOriginSpaceHeight;
            if (height < MinEyeHeight || height > MaxEyeHeight)
                SetEyeHeight(Mathf.Clamp(height, MinEyeHeight, MaxEyeHeight));
        }

        var rig = transform;
        var head = _origin.Camera.transform.position;
        if (_hasLast)
        {
            // Last head position carried along with the rig: locomotion moves the rig, and the character
            // controller already stops that at walls; only the head's own movement is checked here.
            var from = rig.TransformPoint(_lastHead);
            var start = new Vector3(from.x, head.y, from.z);
            var allowed = Sweep(start, head);
            var correction = allowed - head;
            correction.y = 0f;
            if (correction.sqrMagnitude > 0.000001f)
                Shift(correction);
        }

        PushOut();
        _lastHead = rig.InverseTransformPoint(_origin.Camera.transform.position);
        _hasLast = true;
    }

    /// <summary>Where the head can get to on the way from start to end, sliding along what it touches.</summary>
    Vector3 Sweep(Vector3 start, Vector3 end)
    {
        var position = start;
        var remaining = end - start;
        for (var pass = 0; pass < 3; pass++)
        {
            var distance = remaining.magnitude;
            if (distance < 0.0001f)
                break;
            var direction = remaining / distance;
            if (!NearestHit(position, direction, distance, out var hit))
                return position + remaining;

            var travel = Mathf.Max(0f, hit.distance - Skin);
            position += direction * travel;
            // Slide: keep the part of the movement that runs along the surface.
            var normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            remaining = Vector3.ProjectOnPlane(remaining - direction * travel, normal);
            remaining.y = 0f;
        }
        return position;
    }

    bool NearestHit(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
    {
        nearest = default;
        var found = false;
        var count = Physics.SphereCastNonAlloc(origin, Radius, direction, _hits, distance, Mask, QueryTriggerInteraction.Ignore);
        for (var i = 0; i < count; i++)
        {
            var hit = _hits[i];
            // Overlaps at the start come back with distance 0; PushOut deals with those.
            if (hit.distance <= 0f || !IsSolid(hit.collider))
                continue;
            if (!found || hit.distance < nearest.distance)
            {
                nearest = hit;
                found = true;
            }
        }
        return found;
    }

    void PushOut()
    {
        var head = _origin.Camera.transform.position;
        var count = Physics.OverlapSphereNonAlloc(head, Radius, _overlaps, Mask, QueryTriggerInteraction.Ignore);
        var push = Vector3.zero;
        for (var i = 0; i < count; i++)
        {
            var other = _overlaps[i];
            // Non-convex meshes cannot report a way out; the sweep above already keeps the head off them.
            if (!IsSolid(other) || other is MeshCollider { convex: false })
                continue;
            if (Physics.ComputePenetration(Probe, head, Quaternion.identity, other, other.transform.position, other.transform.rotation, out var direction, out var depth))
            {
                var flat = Vector3.ProjectOnPlane(direction, Vector3.up);
                if (flat.sqrMagnitude < 0.0001f)
                    continue;
                push += flat.normalized * (depth + Skin);
            }
        }

        if (push.sqrMagnitude > 0f)
            Shift(Vector3.ClampMagnitude(push, 0.5f));

        // A big push (the head was deep inside something) is hidden behind a short darkening.
        _darkness = push.magnitude > 0.12f ? 0.9f : Mathf.MoveTowards(_darkness, 0f, Time.unscaledDeltaTime * 2.5f);
        BrainLabFade.SetWallDarkness(_darkness);
    }

    float _darkness;

    SphereCollider Probe
    {
        get
        {
            if (_probe != null)
                return _probe;
            var go = new GameObject("HeadGuardSphere");
            go.transform.SetParent(transform, false);
            go.layer = 2;
            _probe = go.AddComponent<SphereCollider>();
            _probe.radius = Radius;
            // Only its shape is used, by ComputePenetration with the head's pose; as a trigger on
            // Ignore Raycast it never blocks rays, the body or the trigger zones (they listen to the head probe).
            _probe.isTrigger = true;
            return _probe;
        }
    }

    void Shift(Vector3 delta)
    {
        LastCorrection += delta.magnitude;
        var body = GetComponent<CharacterController>();
        var wasEnabled = body != null && body.enabled;
        if (wasEnabled)
            body.enabled = false;
        transform.position += delta;
        if (wasEnabled)
            body.enabled = true;
        Physics.SyncTransforms();
    }

    /// <summary>Walls, the door leaf, pedestals: static or kinematic colliders that are not something to grab or press.</summary>
    bool IsSolid(Collider other)
    {
        if (other == null || other.isTrigger || !other.enabled || other is CharacterController)
            return false;
        if (other.transform.IsChildOf(transform))
            return false;
        if (other.GetComponentInParent<XRBaseInteractable>() != null)
            return false;
        var body = other.attachedRigidbody;
        return body == null || body.isKinematic;
    }
}
