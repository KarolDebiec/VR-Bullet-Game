using UnityEngine;

// Puts the same things in other places every time the level is opened, so knowing the way from last time does not help.
public class RangeShuffle : MonoBehaviour
{
    public Transform[] items;
    public Vector3[] places; // at least one for each of them

    public int Shift { get; private set; }

    private void Awake()
    {
        Arrange(Random.Range(0, places.Length));
    }

    // Every thing goes this many places further.
    public void Arrange(int shift)
    {
        Shift = shift;
        for (int i = 0; i < items.Length; i++)
        {
            items[i].localPosition = places[(i + shift) % places.Length];
        }
    }
}
