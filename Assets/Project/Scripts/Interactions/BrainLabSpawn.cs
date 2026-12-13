using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Puts the learner at the scene's start point, at standing eye height and looking the given way, right after a
/// scene loads, and keeps the body on the floor afterwards.
/// The headset (or the editor's simulated headset, which survives scene loads together with its height) keeps its
/// tracked offset from the rig, so moving only the rig could leave the learner outside the walls or at floor level.
/// </summary>
[RequireComponent(typeof(XROrigin))]
public sealed class BrainLabSpawn : MonoBehaviour
{
    /// <summary>Below this the rig has dropped under the floor (the floor of both scenes is at y = 0).</summary>
    public const float FloorTolerance = 0.3f;

    /// <summary>A body that falls this far is put back at the start point, not just on the floor.</summary>
    public const float LostDepth = 1.5f;

    Vector3 _point;
    Vector3 _forward = Vector3.forward;
    XROrigin _origin;

    public Vector3 StartPoint => _point;

    public static BrainLabSpawn Place(GameObject rig, Vector3 point, Vector3 forward)
    {
        if (rig == null || rig.GetComponent<XROrigin>() == null)
            return null;
        var spawn = rig.GetComponent<BrainLabSpawn>();
        if (spawn == null)
            spawn = rig.AddComponent<BrainLabSpawn>();
        if (rig.GetComponent<BrainLabHeadGuard>() == null)
            rig.AddComponent<BrainLabHeadGuard>();
        spawn._point = new Vector3(point.x, 0f, point.z);
        spawn._forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
        spawn.StopAllCoroutines();
        spawn.StartCoroutine(spawn.Apply());
        return spawn;
    }

    void Awake() => _origin = GetComponent<XROrigin>();

    void Update()
    {
        var y = transform.position.y;
        if (y < -LostDepth)
        {
            // Fell out of the building: back to the start point.
            Teleport(new Vector3(transform.position.x, 0f, transform.position.z));
            StopAllCoroutines();
            StartCoroutine(Apply());
        }
        else if (y < -FloorTolerance)
        {
            // Sank under the floor somewhere: straight back up onto it.
            Teleport(new Vector3(transform.position.x, 0f, transform.position.z));
        }
    }

    /// <summary>Moves the rig without the character controller pulling it back to its old place.</summary>
    public void Teleport(Vector3 position)
    {
        var body = GetComponent<CharacterController>();
        var wasEnabled = body != null && body.enabled;
        if (wasEnabled)
            body.enabled = false;
        transform.position = position;
        if (wasEnabled)
            body.enabled = true;
        Physics.SyncTransforms();
    }

    IEnumerator Apply()
    {
        // Now, and again once tracking has delivered its first poses.
        for (var i = 0; i < 3; i++)
        {
            PlaceNow();
            yield return null;
        }
    }

    void PlaceNow()
    {
        if (_origin == null || _origin.Camera == null)
            return;

        if (transform.position.y != 0f)
            Teleport(new Vector3(transform.position.x, 0f, transform.position.z));
        GetComponent<BrainLabHeadGuard>()?.ResetEyeHeight();
        _origin.MatchOriginUpCameraForward(Vector3.up, _forward);
        var eye = _origin.Camera.transform.position;
        var target = new Vector3(_point.x, eye.y, _point.z);
        var shift = target - eye;
        Teleport(transform.position + shift);
        GetComponent<BrainLabHeadGuard>()?.Forget();
    }
}
