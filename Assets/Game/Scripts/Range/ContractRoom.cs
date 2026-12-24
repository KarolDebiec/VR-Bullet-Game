using TMPro;
using UnityEngine;

// A contract that is played with one of the mechanics from the range. It has as many shots as every other level
// and ends the same way: all targets in one shot win it, no shots left or harm to something protected loses it.
public class ContractRoom : RangeRoom
{
    public RangeStation station;

    private bool over;

    public override RangeStation Station { get { return station; } }
    public override bool HasVerdict { get { return true; } }
    public bool Over { get { return over; } }

    protected override void Awake()
    {
        base.Awake();
        station.range = this;
        station.gameObject.SetActive(false);
    }

    protected override void Start()
    {
        base.Start();
        OpenStation();
    }

    private void Update()
    {
        if (over)
        {
            station.Live(Time.deltaTime); // what is still glowing goes out while the level disappears
            return;
        }
        ReadHands();
        RangePhase before = Phase;
        RunShots(Time.deltaTime);
        if (before == RangePhase.Recording && Phase == RangePhase.Playback)
        {
            gameController.bulletsAmount--;
            gameController.pistolController.PistolShot();
        }
        else if (before == RangePhase.Playback && Phase == RangePhase.Result)
        {
            Judge();
        }
        statusText.text = station.Board(rightTake.Status()) + (over ? "" : "  |  " + ShotsLeft());
        KeepHands();
    }

    private string ShotsLeft()
    {
        int left = gameController.bulletsAmount;
        return left + (left == 1 ? " shot left" : " shots left");
    }

    private void Judge()
    {
        if (rightTake.Harmed != null)
        {
            over = true;
            gameController.outOfBullets();
        }
        else if (rightTake.TargetsHit >= TargetCount)
        {
            over = true;
            gameController.targetHit();
        }
        else if (gameController.bulletsAmount <= 0)
        {
            over = true;
            gameController.outOfBullets();
        }
        else
        {
            gameController.obstacleHit();
        }
        if (over)
        {
            HideMarker();
        }
    }
}
