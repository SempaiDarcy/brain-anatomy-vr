using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class BrainLabPartConfigurator
{
    public static void ConfigureStructureParts(Transform brainRoot, BrainModelManager manager)
    {
        if (brainRoot == null || manager == null)
            return;

        var renderers = brainRoot.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var meshRenderer in renderers)
        {
            var go = meshRenderer.gameObject;
            var meshFilter = go.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null)
                continue;

            var collider = EnsureCollider(go, meshFilter.sharedMesh);
            EnsureRigidbody(go);
            var grab = EnsureGrabInteractable(go, collider);

            var part = SingleComponent<BrainStructurePart>(go);
            if (grab != null)
                grab.enabled = true;

            manager.RegisterPart(part);
        }
    }

    static MeshCollider EnsureCollider(GameObject go, Mesh mesh)
    {
        var collider = SingleComponent<MeshCollider>(go);
        collider.sharedMesh = mesh;
        collider.convex = true;
        collider.isTrigger = false;
        return collider;
    }

    static void EnsureRigidbody(GameObject go)
    {
        var rb = SingleComponent<Rigidbody>(go);
        rb.useGravity = false;
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }

    static XRGrabInteractable EnsureGrabInteractable(GameObject go, MeshCollider collider)
    {
        var grab = SingleComponent<XRGrabInteractable>(go);
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.throwOnDetach = false;
        grab.trackPosition = true;
        grab.trackRotation = true;

        grab.colliders.Clear();
        if (collider != null)
            grab.colliders.Add(collider);

        return grab;
    }

    static T SingleComponent<T>(GameObject go) where T : Component
    {
        var existing = go.GetComponents<T>();
        for (var i = 1; i < existing.Length; i++)
            DestroyComponent(existing[i]);

        return existing.Length > 0 ? existing[0] : go.AddComponent<T>();
    }

    static void DestroyComponent(Object component)
    {
        if (Application.isPlaying)
            Object.Destroy(component);
        else
            Object.DestroyImmediate(component);
    }
}
