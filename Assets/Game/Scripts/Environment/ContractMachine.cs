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
    public string replayBrief = "Done. Pull to play it again.";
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
        if (shown != null && shown.Approved && leverHint.activeSelf)
        {
            title.text = shown.stamp.text;
            brief.text = shown.title;
            leverHint.SetActive(false);
        }
    }

    private void Show(CommissionCard card)
    {
        ShowFigure(false);
        shown = card;
        ShowFigure(true);
        bool ready = card != null;
        title.text = ready ? card.title : emptyTitle;
        brief.text = !ready ? emptyBrief : card.Done ? card.brief + "\n" + replayBrief : card.brief;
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
