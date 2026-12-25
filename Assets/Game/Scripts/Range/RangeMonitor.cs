using System.Collections.Generic;
using TMPro;
using UnityEngine;

// A screen that shows what a camera in the room sees, for as long as it is switched on.
public class RangeMonitor : MonoBehaviour
{
    public RangeRoom range;
    public Camera feed;
    public Renderer screen;
    public TextMeshPro caption;
    public Transform finder; // the square that follows the bullet on the screen
    public bool followsLeft; // the bullet of the left pistol
    public int width = 640;
    public int height = 360;

    private static readonly List<RangeMonitor> running = new List<RangeMonitor>();
    private readonly List<Renderer> unseen = new List<Renderer>(); // what stands around the player only costs time here
    private RenderTexture picture;

    private void Awake()
    {
        feed.enabled = false; // drawn by hand below
        picture = new RenderTexture(width, height, 16);
        feed.targetTexture = picture;
        screen.material.mainTexture = picture;
    }

    private void Start()
    {
        foreach (Transform group in range.AroundPlayer())
        {
            unseen.AddRange(group.GetComponentsInChildren<Renderer>(true));
        }
        unseen.AddRange(GetComponentsInChildren<Renderer>(true));
    }

    private void OnEnable()
    {
        running.Add(this);
    }

    private void OnDisable()
    {
        running.Remove(this);
    }

    private void OnDestroy()
    {
        if (feed != null)
        {
            feed.targetTexture = null;
        }
        picture.Release();
        Destroy(picture);
    }

    // The bullet is only a few pixels on a screen this size, so mark it.
    private void LateUpdate()
    {
        // half the frames look the same and cost the headset half as much, and several screens take turns
        if (Time.frameCount % Mathf.Max(2, running.Count) == running.IndexOf(this))
        {
            Draw();
        }
        RangeTake take = followsLeft ? range.LeftTake : range.RightTake;
        RangeShot shot = take.Shot;
        bool visible = shot != null && !shot.done && (take.phase == RangePhase.Recording || take.phase == RangePhase.Playback);
        if (visible)
        {
            Vector3 point = feed.WorldToViewportPoint(shot.position);
            visible = point.z > 0f && point.x > 0.03f && point.x < 0.97f && point.y > 0.05f && point.y < 0.95f
                && !IsHidden(shot.position);
            Vector3 size = screen.transform.localScale;
            finder.localPosition = screen.transform.localPosition
                + new Vector3((point.x - 0.5f) * size.x, (point.y - 0.5f) * size.y, -0.01f);
        }
        finder.gameObject.SetActive(visible);
    }

    // Without shadows, which the headset would otherwise have to draw again for this camera.
    private void Draw()
    {
        float shadowDistance = QualitySettings.shadowDistance;
        QualitySettings.shadowDistance = 0f;
        Hide(true);
        feed.Render();
        Hide(false);
        QualitySettings.shadowDistance = shadowDistance;
    }

    private void Hide(bool hidden)
    {
        foreach (Renderer item in unseen)
        {
            item.forceRenderingOff = hidden;
        }
    }

    private bool IsHidden(Vector3 point)
    {
        RaycastHit hit;
        return Physics.Linecast(feed.transform.position, point, out hit, Physics.AllLayers, QueryTriggerInteraction.Collide)
            && hit.collider.CompareTag("Obstacle");
    }
}
