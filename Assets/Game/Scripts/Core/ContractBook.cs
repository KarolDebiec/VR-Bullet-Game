using UnityEngine;

// Everything the menu has to know about the numbered contracts. The rooms themselves are only loaded when one is chosen,
// a headset has no room for all of them at once.
public class ContractBook : ScriptableObject
{
    public const int ChapterSize = 10;

    [System.Serializable]
    public class Entry
    {
        public int number;
        public string title;
        [TextArea] public string brief;
        public Mesh figure; // the target
        public Material paint;
        public bool turned; // the figure looks the other way
        public string level; // below a Resources folder
    }

    public string[] chapters;
    public Entry[] entries; // number 1 first, none left out

    public Entry Find(int number)
    {
        return number > 0 && number <= entries.Length ? entries[number - 1] : null;
    }

    public static int ChapterOf(int number)
    {
        return (number - 1) / ChapterSize;
    }

    // The next one of the same chapter that is not finished, going round. The same number when there is no other.
    public int NextUnfinished(int number)
    {
        int first = ChapterOf(number) * ChapterSize + 1;
        for (int step = 1; step < ChapterSize; step++)
        {
            int next = first + (number - first + step) % ChapterSize;
            if (Find(next) != null && !JobRecord.IsDone(next))
            {
                return next;
            }
        }
        return number;
    }
}
