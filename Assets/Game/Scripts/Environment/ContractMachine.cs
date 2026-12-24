using TMPro;
using UnityEngine;

// Tells the player what is in the machine and what to do next.
public class ContractMachine : MonoBehaviour
{
    public ChooseBoxController box;
    public TextMeshPro title;
    public TextMeshPro brief;
    [TextArea] public string emptyTitle;
    [TextArea] public string emptyBrief;
    public Renderer[] lamps; // lit when the lever will do something
    public Material lampOff;
    public Material lampOn;
    public GameObject leverHint;

    private CommissionCard shown;

    private void OnEnable()
    {
        Show(null);
    }

    private void Update()
    {
        if (box.Chosen != shown)
        {
            Show(box.Chosen);
        }
    }

    private void Show(CommissionCard card)
    {
        ShowFigure(false);
        shown = card;
        ShowFigure(true);
        bool ready = card != null;
        title.text = ready ? card.title : emptyTitle;
        brief.text = ready ? card.brief : emptyBrief;
        leverHint.SetActive(ready);
        foreach (Renderer lamp in lamps)
        {
            lamp.sharedMaterial = ready ? lampOn : lampOff;
        }
    }

    private void ShowFigure(bool visible)
    {
        if (shown != null && shown.figure != null)
        {
            shown.figure.SetActive(visible);
        }
    }
}
