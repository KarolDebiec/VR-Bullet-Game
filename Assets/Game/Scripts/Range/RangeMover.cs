using UnityEngine;

public enum RangeMotion { Route, Swing, Spin }

// Something in a room that moves by itself. Where it is depends on nothing but its own clock,
// so for each of them time can stop, run twice as fast or be played again.
public class RangeMover : MonoBehaviour
{
    public RangeMotion motion;
    public string title;
    public bool steered = true; // time can be taken from it and given to it
    public bool waitsForShot; // stands at its start until a shot is fired
    public RangeMover driver; // runs on the clock of something else
    public float offset; // seconds ahead

    [Header("Route")]
    public Vector3[] stops;
    public float[] waits; // at each stop, in seconds
    public float travelTime = 2f; // to the next stop
    public bool loops = true; // off: it stays at the last stop
    public bool walks; // looks where it goes and moves its legs

    [Header("Swing and Spin")]
    public Vector3 axis = Vector3.forward;
    public float angle = 40f; // to each side for a swing, every second for a spin
    public float period = 2f;

    private const float TurnTime = 0.3f;
    private static readonly int movingProperty = Animator.StringToHash("Moving");

    private Quaternion home;
    private Animator animator;
    private Renderer[] looks;

    public float Clock { get; private set; }
    public Renderer[] Looks { get { return looks; } }

    public Bounds Bounds
    {
        get
        {
            Bounds all = looks[0].bounds;
            for (int i = 1; i < looks.Length; i++)
            {
                all.Encapsulate(looks[i].bounds);
            }
            return all;
        }
    }

    private void Awake()
    {
        home = transform.localRotation;
        animator = GetComponentInChildren<Animator>(true);
        looks = GetComponentsInChildren<Renderer>(true);
    }

    // Rate is how fast its time runs, for the legs.
    public void Show(float clock, float rate)
    {
        Clock = clock;
        bool moving = Place(transform, clock);
        if (animator == null || !animator.isActiveAndEnabled)
        {
            return;
        }
        animator.speed = rate;
        if (walks)
        {
            animator.SetBool(movingProperty, moving);
        }
    }

    // Puts an item where this one is at that moment. Returns whether it is on its way then.
    public bool Place(Transform item, float clock)
    {
        float time = clock + offset;
        if (motion == RangeMotion.Swing)
        {
            item.localRotation = home * Quaternion.AngleAxis(angle * Mathf.Sin(time * 2f * Mathf.PI / period), axis);
            return true;
        }
        if (motion == RangeMotion.Spin)
        {
            item.localRotation = home * Quaternion.AngleAxis(angle * time, axis);
            return true;
        }
        int legs = loops ? stops.Length : stops.Length - 1;
        float lap = legs * travelTime;
        foreach (float wait in waits)
        {
            lap += wait;
        }
        time = loops ? Mathf.Repeat(time, lap) : Mathf.Clamp(time, 0f, lap);
        for (int i = 0; i < legs; i++)
        {
            float wait = i < waits.Length ? waits[i] : 0f;
            if (time < wait)
            {
                return Stand(item, i);
            }
            time -= wait;
            if (time < travelTime)
            {
                Vector3 from = stops[i];
                Vector3 to = stops[(i + 1) % stops.Length];
                item.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / travelTime));
                Vector3 way = to - from;
                way.y = 0f;
                if (walks && way != Vector3.zero)
                {
                    float turned = Mathf.Clamp01(Mathf.Min(time, travelTime - time) / TurnTime);
                    item.localRotation = Quaternion.Slerp(home, Quaternion.LookRotation(way), turned);
                }
                return true;
            }
            time -= travelTime;
        }
        return Stand(item, stops.Length - 1);
    }

    private bool Stand(Transform item, int stop)
    {
        item.localPosition = stops[stop];
        if (walks)
        {
            item.localRotation = home;
        }
        return false;
    }
}
