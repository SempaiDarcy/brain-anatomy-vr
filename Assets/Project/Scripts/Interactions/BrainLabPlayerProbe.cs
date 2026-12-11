using UnityEngine;

/// <summary>
/// Small kinematic sphere collider that follows the VR camera, so trigger zones can detect the player's head
/// both after continuous movement and after teleportation.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public sealed class BrainLabPlayerProbe : MonoBehaviour
{
    public const int IgnoreRaycastLayer = 2;

    public static void AttachTo(Camera camera)
    {
        if (camera == null || camera.GetComponentInChildren<BrainLabPlayerProbe>() != null)
            return;

        var probe = new GameObject("PlayerProbe", typeof(SphereCollider), typeof(Rigidbody), typeof(BrainLabPlayerProbe));
        probe.transform.SetParent(camera.transform, false);
    }

    void Awake()
    {
        gameObject.layer = IgnoreRaycastLayer;

        var sphere = GetComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 0.15f;

        var body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.None;
    }
}
