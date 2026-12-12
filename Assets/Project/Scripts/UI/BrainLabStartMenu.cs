using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public sealed class BrainLabStartMenu : MonoBehaviour
{
    [SerializeField] Button startButton;

    void Awake()
    {
        if (startButton != null)
            startButton.onClick.AddListener(StartExperience);

        if (gameObject.scene.name == "BrainLab_Hub")
            AddControlsHint();
    }

    void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(StartExperience);
    }

    /// <summary>The start button: to the laboratory.</summary>
    public void StartExperience() => BrainLabSceneFlow.GoToLab();

    void AddControlsHint()
    {
        var title = transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (title == null || startButton == null || startButton.transform is not RectTransform button)
            return;

        title.rectTransform.anchorMin = new Vector2(0.08f, 0.76f);
        title.fontSize = 30f;
        button.anchorMin = new Vector2(0.2f, 0.08f);
        button.anchorMax = new Vector2(0.8f, 0.30f);

        var hint = new GameObject("ControlsHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        hint.transform.SetParent(transform, false);
        var label = hint.GetComponent<TextMeshProUGUI>();
        label.rectTransform.anchorMin = new Vector2(0.08f, 0.35f);
        label.rectTransform.anchorMax = new Vector2(0.92f, 0.73f);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = title.font;
        label.fontSize = 24f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
#if UNITY_EDITOR
        label.text = "Shift + I J K L — движение\n] и ПКМ + мышь — прицел правой рукой\nT — меню, G — дверь и захват\nТелепорт: наведите луч на пол, удерживая I, и отпустите";
#else
        label.text = "Левый стик — движение\nПравый стик вперёд — прицел телепорта\nОтпустите стик для прыжка\nТриггер — меню, захват — дверь и части мозга";
#endif
    }
}
