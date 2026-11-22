using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>Limits the shared floor's teleport destinations to reachable room interiors.</summary>
public sealed class BrainLabTeleportationArea : TeleportationArea
{
    const float Clearance = 0.22f;

    public override bool IsSelectableBy(IXRSelectInteractor interactor)
    {
        return base.IsSelectableBy(interactor)
            && interactor is XRRayInteractor ray
            && ray.TryGetCurrent3DRaycastHit(out var hit)
            && IsReachable(hit.point);
    }

    protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit hit, ref TeleportRequest request)
    {
        return base.GenerateTeleportRequest(interactor, hit, ref request) && IsReachable(request.destinationPosition);
    }

    bool IsReachable(Vector3 destination)
    {
        var x = Mathf.Abs(destination.x);
        var z = destination.z;
        var inside = gameObject.scene.name == "BrainLab_Hub"
            ? x < 2.3f && z > -6.7f && z < -2.3f
            : (x < 0.75f && z > -1.7f && z < 10.7f)
                || (x < 2.3f && z > 5.7f && z < 10.7f);
        var camera = teleportationProvider?.mediator?.xrOrigin?.Camera;
        if (!inside || camera == null)
            return false;

        // The aiming arc can clear a wall or the door. Check the direct path at body height as well.
        var start = camera.transform.position;
        start.y = destination.y + 0.30f;
        var end = destination + Vector3.up * 0.30f;
        var direction = end - start;
        const int blockers = 1; // Environment colliders in the Default physics layer.
        if (Physics.CheckSphere(end, Clearance, blockers, QueryTriggerInteraction.Ignore))
            return false;

        return direction.sqrMagnitude < 0.0001f
            || !Physics.SphereCast(start, Clearance, direction.normalized, out _, direction.magnitude,
                blockers, QueryTriggerInteraction.Ignore);
    }
}
