using TMPro;
using UnityEngine;

/// <summary>
/// Shows what the learner points at on the training brain. The old one-line caption drawn over the model is
/// replaced by the info card (BrainLabInfoCard) beside the model; this component stays in the scene as the
/// manager's entry point so the scene set-up does not change.
/// </summary>
public class BrainStructureLabelDisplay : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI labelText;
    [SerializeField] Canvas canvas;

    BrainLabInfoCard _card;

    /// <summary>The card beside the training brain (created on first use).</summary>
    public BrainLabInfoCard Card
    {
        get
        {
            if (_card == null)
                _card = BrainLabInfoCard.Create("BrainInfoCard");
            return _card;
        }
    }

    void Awake()
    {
        if (labelText == null)
            labelText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (canvas == null)
            canvas = GetComponent<Canvas>();

        // The caption over the model is retired: it covered the structure it named.
        if (labelText != null)
            labelText.gameObject.SetActive(false);
        if (canvas != null)
            canvas.enabled = false;
    }

    void OnDestroy()
    {
        if (_card != null)
            Destroy(_card.gameObject);
    }

    /// <summary>Card for a structure of the model whose bounds are <paramref name="model"/>.</summary>
    public void ShowStructure(string technicalName, string displayName, Renderer target, Bounds model, bool followTarget)
    {
        if (!Application.isPlaying || target == null)
            return;
        Card.Show(technicalName, displayName, target, model, followTarget);
    }

    /// <summary>Kept for callers that only know a name and a transform.</summary>
    public void Show(string russianLabel, Transform target)
    {
        var renderer = target != null ? target.GetComponent<Renderer>() : null;
        if (renderer != null)
            ShowStructure(target.name, russianLabel, renderer, renderer.bounds, followTarget: true);
    }

    public void Hide()
    {
        if (_card != null)
            _card.Hide();
    }
}
