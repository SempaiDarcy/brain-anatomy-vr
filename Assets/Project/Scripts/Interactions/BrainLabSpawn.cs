using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Puts the learner's eyes at the scene's start point, looking along the room, right after a scene loads.
/// The headset (or the editor's simulated headset, which survives scene loads) keeps its tracked offset
/// from the rig, so moving only the rig could leave the learner outside the walls.
/// </summary>
public sealed class BrainLabSpawn : MonoBehaviour
{
    Vector3 _point;
    Vector3 _forward;

    public static void Place(GameObject rig, Vector3 point, Vector3 forward)
    {
        if (rig == null)
            return;
        var spawn = rig.GetComponent<BrainLabSpawn>();
        if (spawn == null)
            spawn = rig.AddComponent<BrainLabSpawn>();
        spawn._point = point;
        spawn._forward = forward;
        spawn.StopAllCoroutines();
        spawn.StartCoroutine(spawn.Apply());
    }

    IEnumerator Apply()
    {
        var origin = GetComponent<XROrigin>();
        // Do it now and again once tracking has delivered its first poses.
        for (var i = 0; i < 3; i++)
        {
            if (origin != null && origin.Camera != null)
            {
                origin.MatchOriginUpCameraForward(Vector3.up, _forward);
                var eye = origin.Camera.transform.position;
                origin.MoveCameraToWorldLocation(new Vector3(_point.x, eye.y, _point.z));
            }
            yield return null;
        }
    }
}
