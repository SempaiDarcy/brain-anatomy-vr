using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Lets the learner choose the guided or timed anatomy search.</summary>
public sealed class BrainLabChallengeMenu : MonoBehaviour
{
    [SerializeField] BrainLabFindTask task;
    [SerializeField] Button guidedButton;
    [SerializeField] Button speedButton;

    void Awake()
    {
        if (guidedButton != null)
            guidedButton.onClick.AddListener(StartGuided);
        if (speedButton != null)
            speedButton.onClick.AddListener(StartSpeed);

        var hint = transform.Find("Description")?.GetComponent<TextMeshProUGUI>();
        if (hint != null)
        {
            hint.rectTransform.anchorMin = new Vector2(0.08f, 0.57f);
            hint.rectTransform.anchorMax = new Vector2(0.92f, 0.74f);
            hint.fontSize = 22f;
            hint.text = "Наведите луч на часть мозга и нажмите кнопку захвата (в симуляторе это клавиша G).";
#if !UNITY_EDITOR
            hint.text = "Наведите луч на часть мозга и нажмите кнопку захвата.";
#endif
        }
    }

    void OnDestroy()
    {
        if (guidedButton != null)
            guidedButton.onClick.RemoveListener(StartGuided);
        if (speedButton != null)
            speedButton.onClick.RemoveListener(StartSpeed);
    }

    void StartGuided()
    {
        task?.StartStandardChallenge();
        gameObject.SetActive(false);
    }

    void StartSpeed()
    {
        task?.StartSpeedChallenge();
        gameObject.SetActive(false);
    }
}
