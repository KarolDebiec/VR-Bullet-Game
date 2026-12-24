using UnityEngine;

// Which of the jobs were finished. It is kept on the device, so the archive is still there the next day.
public static class JobRecord
{
    public const int Jobs = 110; // a hundred, and the ten on the blacklist

    public static bool IsDone(int number)
    {
        return number > 0 && PlayerPrefs.GetInt(Key(number), 0) != 0;
    }

    public static void Finish(int number)
    {
        if (number > 0 && !IsDone(number))
        {
            PlayerPrefs.SetInt(Key(number), 1);
            PlayerPrefs.Save(); // a headset can close the game at any time
        }
    }

    public static void ForgetAll()
    {
        for (int number = 1; number <= Jobs; number++)
        {
            PlayerPrefs.DeleteKey(Key(number));
        }
        PlayerPrefs.Save();
    }

    private static string Key(int number)
    {
        return "Job " + number + " done";
    }
}
