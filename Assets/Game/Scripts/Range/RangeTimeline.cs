using UnityEngine;

// A strip chart of a recording: one red bar for the bullet and one curve for every handle, all on the same clock.
// The needle shows the moment that is being recorded or played, so what the player sees in the room can be checked against it.
public class RangeTimeline : MonoBehaviour
{
    public LineRenderer[] curves;
    public LineRenderer bullet;
    public Transform needle;
    public float seconds = 14f; // what fits on the strip
    public float width = 0.5f;
    public float rowHeight = 0.05f;
    public float spacing = 0.06f; // between two points, in seconds

    private float[] last;

    public void Clear()
    {
        last = new float[curves.Length];
        for (int i = 0; i < curves.Length; i++)
        {
            curves[i].positionCount = 0;
            last[i] = float.NegativeInfinity;
        }
        Bullet(0f);
        Now(0f);
    }

    // Value is 0 at rest and 1 all the way.
    public void Add(int row, float time, float value)
    {
        LineRenderer curve = curves[row];
        bool next = time - last[row] >= spacing;
        if (next)
        {
            last[row] = time;
            curve.positionCount++;
        }
        curve.SetPosition(curve.positionCount - 1, new Vector3(At(time), value * rowHeight, 0f)); // the end follows every frame
    }

    public void Bullet(float time)
    {
        bullet.SetPosition(0, Vector3.zero);
        bullet.SetPosition(1, new Vector3(At(time), 0f, 0f));
    }

    public void Now(float time)
    {
        Vector3 position = needle.localPosition;
        position.x = At(time);
        needle.localPosition = position;
    }

    private float At(float time)
    {
        return Mathf.Clamp01(time / seconds) * width;
    }
}
