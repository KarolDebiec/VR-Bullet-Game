using TMPro;
using UnityEngine;

// A screen that shows what a camera in the room sees.
public class RangeMonitor : MonoBehaviour
{
    public Camera feed;
    public Renderer screen;
    public TextMeshPro caption;
    public int width = 640;
    public int height = 360;

    private RenderTexture picture;

    public bool On { get { return feed.enabled; } }

    private void Awake()
    {
        picture = new RenderTexture(width, height, 16);
        feed.targetTexture = picture;
        screen.material.mainTexture = picture;
        TurnOff();
    }

    public void TurnOn()
    {
        feed.enabled = true;
        screen.enabled = true;
    }

    public void TurnOff()
    {
        feed.enabled = false;
        screen.enabled = false;
        caption.text = "Live during playback";
    }

    private void OnDestroy()
    {
        feed.targetTexture = null;
        picture.Release();
        Destroy(picture);
    }
}
