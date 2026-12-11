using TMPro;
using UnityEngine;

public class BrainStructureLabelDisplay : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI labelText;
    [SerializeField] Canvas canvas;
    [SerializeField] Vector3 worldOffset = new(0f, 0.12f, 0f);
    [SerializeField] float billboardSmoothing = 12f;

    Transform _target;
    Camera _camera;

    void Awake()
    {
        if (labelText == null)
            labelText = GetComponentInChildren<TextMeshProUGUI>(true);

        if (canvas == null)
            canvas = GetComponent<Canvas>();

        Hide();
    }

    void LateUpdate()
    {
        if (_target == null || labelText == null || !labelText.gameObject.activeSelf)
            return;

        transform.position = _target.position + worldOffset;
        FaceCamera(snap: false);
    }

    void FaceCamera(bool snap)
    {
        var cam = GetCamera();
        if (cam == null)
            return;

        // World-space UI graphics face the Canvas' -Z side. Turn that side toward the camera
        // so the caption is read from the front instead of appearing mirrored from behind.
        var toCamera = cam.transform.position - transform.position;
        if (toCamera.sqrMagnitude < 0.0001f)
            return;

        var targetRotation = Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
        transform.rotation = snap
            ? targetRotation
            : Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * billboardSmoothing);
    }

    Camera GetCamera()
    {
        if (_camera != null && _camera.isActiveAndEnabled)
            return _camera;

        _camera = Camera.main;
        return _camera;
    }

    public void Show(string russianLabel, Transform target)
    {
        if (labelText == null)
            return;

        _target = target;
        labelText.text = russianLabel;
        labelText.gameObject.SetActive(true);
        gameObject.SetActive(true);
        transform.position = target.position + worldOffset;
        FaceCamera(snap: true);
    }

    public void Hide()
    {
        _target = null;
        if (labelText != null)
            labelText.gameObject.SetActive(false);
    }
}
