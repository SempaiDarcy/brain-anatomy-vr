using UnityEngine;

/// <summary>
/// The hall door. It swings into the hall on its hinge (this transform sits on the hinge edge)
/// when its handle is pressed; with a non-zero slideOffset it slides instead (the old sliding door).
/// </summary>
public sealed class BrainLabDoor : MonoBehaviour
{
    [SerializeField] Transform doorLeaf;
    [SerializeField] Vector3 slideOffset = Vector3.zero;
    [SerializeField] float swingAngle = -100f;
    [SerializeField] float openDuration = 1.2f;

    Vector3 _closedLocalPosition;
    Quaternion _closedRotation;
    bool _isOpen;

    public Transform Leaf => doorLeaf;

    void Awake()
    {
        if (doorLeaf != null)
            _closedLocalPosition = doorLeaf.localPosition;
        _closedRotation = transform.localRotation;
    }

    public event System.Action<bool> Toggled;

    public bool IsOpen => _isOpen;

    public void ToggleDoor() => SetOpen(!_isOpen);

    public void SetOpen(bool open)
    {
        _isOpen = open;
        StopAllCoroutines();
        if (doorLeaf != null)
            BrainLabAudio.PlayAt(BrainLabSound.Door, doorLeaf.position);
        Toggled?.Invoke(open);
        if (doorLeaf != null)
            StartCoroutine(AnimateDoor(open));
    }

    System.Collections.IEnumerator AnimateDoor(bool open)
    {
        var startPosition = doorLeaf.localPosition;
        var targetPosition = open ? _closedLocalPosition + slideOffset : _closedLocalPosition;
        var startRotation = transform.localRotation;
        var targetRotation = open && slideOffset == Vector3.zero ? _closedRotation * Quaternion.Euler(0f, swingAngle, 0f) : _closedRotation;

        // A short pause while the handle is pressed down, then an eased swing.
        yield return new WaitForSeconds(0.2f);
        var elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / openDuration));
            doorLeaf.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
            transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
            yield return null;
        }
        doorLeaf.localPosition = targetPosition;
        transform.localRotation = targetRotation;
    }
}
