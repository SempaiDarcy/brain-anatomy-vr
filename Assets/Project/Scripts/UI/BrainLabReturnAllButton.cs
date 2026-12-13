using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BrainLabReturnAllButton : MonoBehaviour
{
    [SerializeField] BrainModelManager brainManager;
    [SerializeField] Button returnAllButton;
    [SerializeField] string buttonLabel = "Вернуть все части";

    void Awake()
    {
        if (returnAllButton == null)
            returnAllButton = GetComponent<Button>();

        if (returnAllButton != null)
            returnAllButton.onClick.AddListener(OnReturnAllClicked);

        var label = GetComponentInChildren<TextMeshProUGUI>();
        if (label != null && !string.IsNullOrEmpty(buttonLabel))
            label.text = buttonLabel;
    }

    void OnDestroy()
    {
        if (returnAllButton != null)
            returnAllButton.onClick.RemoveListener(OnReturnAllClicked);
    }

    void OnReturnAllClicked()
    {
        if (brainManager == null)
            return;
        var anyAway = false;
        foreach (var part in brainManager.Parts)
            anyAway |= part != null && part.IsAway;
        brainManager.PutBackAllParts();
        if (anyAway)
            BrainLabAchievements.Unlock(BrainLabAchievements.Id.Tidy);
    }
}
