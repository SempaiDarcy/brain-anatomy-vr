using System;
using UnityEngine;

/// <summary>
/// Invisible trigger volume (Collider.isTrigger) that reacts when the player's head probe enters it.
/// Used for the laboratory hall entrance and for the portal sphere in the hub.
/// </summary>
[RequireComponent(typeof(Collider))]
public sealed class BrainLabTriggerZone : MonoBehaviour
{
    [SerializeField] bool fireOnce = true;

    bool _fired;

    public event Action Entered;

    public bool FireOnce
    {
        get => fireOnce;
        set => fireOnce = value;
    }

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        gameObject.layer = BrainLabPlayerProbe.IgnoreRaycastLayer;

        var body = GetComponent<Rigidbody>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    /// <summary>Entries in the first seconds after the scene loads are ignored (the learner may arrive inside).</summary>
    public float ArmAfterSeconds { get; set; }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<BrainLabPlayerProbe>() == null)
            return;
        if (Time.timeSinceLevelLoad < ArmAfterSeconds || BrainLabFade.IsSwitching)
            return;
        if (fireOnce && _fired)
            return;

        _fired = true;
        Entered?.Invoke();
    }

    /// <summary>Marks the zone as already used, for example when the same effect was started another way.</summary>
    public void MarkFired() => _fired = true;
}
