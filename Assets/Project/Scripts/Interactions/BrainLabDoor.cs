using UnityEngine;

/// <summary>Slides the laboratory door left and right when activated by its button.</summary>
public sealed class BrainLabDoor : MonoBehaviour
{
    [SerializeField] Transform doorLeaf;
    [SerializeField] Vector3 openOffset = new(-1.75f, 0f, 0f);
    [SerializeField] float openDuration = 1.2f;

    Vector3 _closedLocalPosition;
    bool _isOpen;

    void Awake()
    {
        if (doorLeaf != null)
            _closedLocalPosition = doorLeaf.localPosition;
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
            StartCoroutine(AnimateDoor(open ? _closedLocalPosition + openOffset : _closedLocalPosition));
    }

    System.Collections.IEnumerator AnimateDoor(Vector3 target)
    {
        var start = doorLeaf.localPosition;
        var elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            doorLeaf.localPosition = Vector3.Lerp(start, target, Mathf.Clamp01(elapsed / openDuration));
            yield return null;
        }
        doorLeaf.localPosition = target;
    }
}
