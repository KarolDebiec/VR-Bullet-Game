using UnityEngine;

public enum RangeReactionKind { Stay, Press, Drop, Topple, Pop, Swing }

// What something red does when it is hit. People and animals have their own animations. Buttons, lamps and balloons have this.
public class RangeReaction : MonoBehaviour
{
    public RangeReactionKind kind;
    public Transform part; // what moves, never the thing with the collider itself
    public Vector3 move; // for Press and Drop, and where it lands when it topples
    public float seconds = 0.45f;
    public Renderer[] lit; // their red goes out
    public Material unlit;

    private const float SwingAngle = 24f;
    private const float Swings = 5f;

    private Material[] looks;
    private Vector3 home;
    private Quaternion homeTurn;
    private Vector3 homeSize;
    private float time;
    private bool running;

    private void Awake()
    {
        home = part.localPosition;
        homeTurn = part.localRotation;
        homeSize = part.localScale;
        looks = new Material[lit.Length];
        for (int i = 0; i < lit.Length; i++)
        {
            looks[i] = lit[i].sharedMaterial;
        }
    }

    public void React()
    {
        time = 0f;
        running = kind != RangeReactionKind.Stay;
        for (int i = 0; i < lit.Length; i++)
        {
            lit[i].sharedMaterial = unlit;
        }
    }

    public void Restore()
    {
        running = false;
        part.localPosition = home;
        part.localRotation = homeTurn;
        part.localScale = homeSize;
        for (int i = 0; i < lit.Length; i++)
        {
            lit[i].sharedMaterial = looks[i];
        }
    }

    private void Update()
    {
        if (!running)
        {
            return;
        }
        time += Time.deltaTime;
        float way = Mathf.Clamp01(time / seconds);
        switch (kind)
        {
            case RangeReactionKind.Press:
                part.localPosition = home + move * Mathf.Sqrt(way);
                break;
            case RangeReactionKind.Drop:
                part.localPosition = home + move * way * way;
                part.localRotation = homeTurn * Quaternion.Euler(70f * way, 0f, 35f * way);
                break;
            case RangeReactionKind.Topple:
                part.localPosition = home + move * way * way;
                part.localRotation = Quaternion.Euler(88f * way * way, 0f, 0f) * homeTurn; // away from the player
                break;
            case RangeReactionKind.Pop:
                part.localScale = homeSize * (way < 0.35f ? 1f + way : Mathf.Max(0f, 1.35f - (way - 0.35f) * 4f));
                break;
            case RangeReactionKind.Swing:
                part.localRotation = homeTurn * Quaternion.Euler(SwingAngle * Mathf.Sin(way * Swings * 2f * Mathf.PI) * (1f - way), 0f, 0f);
                break;
        }
        running = way < 1f;
    }
}
