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
    public MeshFilter figure; // for the numbered contracts, which have none of their own
    public Vector2 figureSize = new Vector2(0.26f, 0.23f);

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
        if (shown == null)
        {
            return;
        }
        if (shown.figure != null)
        {
            shown.figure.SetActive(visible);
        }
        else if (figure != null && shown.Entry != null)
        {
            Bounds bounds = shown.Entry.figure.bounds;
            float scale = Mathf.Min(figureSize.x / bounds.size.x, figureSize.y / bounds.size.y);
            Quaternion turn = Quaternion.Euler(0f, shown.Entry.turned ? 180f : 0f, 0f);
            figure.sharedMesh = shown.Entry.figure;
            figure.GetComponent<Renderer>().sharedMaterial = shown.Entry.paint;
            figure.transform.localRotation = turn;
            figure.transform.localPosition = turn * -bounds.center * scale;
            figure.transform.localScale = Vector3.one * scale;
            figure.gameObject.SetActive(visible);
        }
    }
}
