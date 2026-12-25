using TMPro;
using UnityEngine;

// A contract that is played with one or more of the mechanics from the range. It has as many shots as every other level
// and ends the same way: all targets in one shot win it, no shots left or harm to something protected loses it.
// With two pistols each of them has its own shots, and both have to hit at nearly the same time.
public class ContractRoom : RangeRoom
{
    public RangeStation station;
    public float together = 1f; // seconds between the hits of two pistols
    public BlockedSign[] signs = new BlockedSign[0]; // on what is in the way, one for each pistol

    private PistolController leftPistol;
    private int leftShots;
    private bool over;

    public override RangeStation Station { get { return station; } }
    public override bool HasVerdict { get { return true; } }
    public bool Over { get { return over; } }

    protected override void Awake()
    {
        base.Awake();
        foreach (RangeStation part in station.GetComponentsInChildren<RangeStation>(true))
        {
            part.range = this;
        }
        station.gameObject.SetActive(false);
    }

    protected override void Start()
    {
        base.Start();
        OpenStation();
        leftShots = gameController.maxBulletsAmount;
        if (station.dualShots)
        {
            leftPistol = gameController.playerController.leftController.pistol.GetComponent<PistolController>();
            leftPistol.ResetPistol();
        }
    }

    private void Update()
    {
        if (over)
        {
            station.Live(Time.deltaTime); // what is still glowing goes out while the level disappears
            return;
        }
        ReadHands();
        RangePhase rightBefore = rightTake.phase;
        RangePhase leftBefore = leftTake.phase;
        RunShots(Time.deltaTime);
        if (rightBefore == RangePhase.Recording && rightTake.phase == RangePhase.Playback)
        {
            gameController.bulletsAmount--;
            gameController.pistolController.PistolShot();
        }
        if (leftBefore == RangePhase.Recording && leftTake.phase == RangePhase.Playback)
        {
            leftShots--;
            leftPistol.PistolShot();
        }
        bool rightEnded = rightBefore == RangePhase.Playback && rightTake.phase == RangePhase.Result;
        bool leftEnded = leftBefore == RangePhase.Playback && leftTake.phase == RangePhase.Result;
        if (station.dualShots)
        {
            JudgeBoth(rightEnded, leftEnded);
        }
        else if (rightEnded)
        {
            Judge();
        }
        string words = station.dualShots ? DualStatus() : station.Board(rightTake.Status());
        if (rightTake.phase == RangePhase.Ready && signs.Length > 0 && signs[0].Blocked)
        {
            words = "The straight line is blocked";
        }
        statusText.text = words + (over ? "" : "  |  " + ShotsLeft());
        KeepHands();
    }

    public override bool CanFire(bool leftHand)
    {
        return (leftHand ? leftShots : gameController.bulletsAmount) > 0;
    }

    private string ShotsLeft()
    {
        int left = gameController.bulletsAmount;
        if (station.dualShots)
        {
            return leftShots + " + " + left + " shots left";
        }
        return left + (left == 1 ? " shot left" : " shots left");
    }

    private void Judge()
    {
        if (rightTake.Harmed != null)
        {
            End(false);
        }
        else if (rightTake.TargetsHit >= TargetCount)
        {
            End(true);
        }
        else if (gameController.bulletsAmount <= 0)
        {
            End(false);
        }
        else
        {
            gameController.obstacleHit();
        }
    }

    private void JudgeBoth(bool rightEnded, bool leftEnded)
    {
        bool all = true;
        foreach (Collider target in targets)
        {
            all &= rightTake.HasStruck(target) || leftTake.HasStruck(target);
        }
        if (rightTake.Harmed != null || leftTake.Harmed != null)
        {
            End(false);
        }
        else if (all && Mathf.Abs(rightTake.hitMoment - leftTake.hitMoment) <= together)
        {
            End(true);
        }
        else if (IsSpent(rightTake, gameController.bulletsAmount) || IsSpent(leftTake, leftShots))
        {
            End(false);
        }
        else if ((rightEnded && rightTake.TargetsHit == 0) || (leftEnded && leftTake.TargetsHit == 0))
        {
            gameController.obstacleHit();
        }
    }

    // This pistol is empty, and its last shot is too long ago for the other one to join in.
    private bool IsSpent(RangeTake take, int shots)
    {
        return shots <= 0 && take.phase != RangePhase.Recording && take.phase != RangePhase.Playback
            && Time.time - take.hitMoment > together;
    }

    private void End(bool won)
    {
        over = true;
        HideMarker();
        if (won)
        {
            gameController.targetHit();
        }
        else
        {
            gameController.outOfBullets();
        }
    }
}
