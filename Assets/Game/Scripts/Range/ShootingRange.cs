using System.Globalization;
using TMPro;
using UnityEngine;

// A practice level where every campaign mechanic can be tried and swapped on the spot.
// It runs its own shots, so hitting, missing or firing again never ends the level.
public class ShootingRange : RangeRoom
{
    public RangeStation[] stations;
    public int current;

    [Header("Board")]
    public TextMeshPro titleText;
    public TextMeshPro ruleText;
    public TextMeshPro controlsText;

    [Header("Console")]
    public Renderer[] stationButtons;
    public TextMeshPro[] stationLabels;
    public Renderer speedButton;
    public TextMeshPro speedLabel;
    public Renderer menuButton;
    public Material buttonMaterial;
    public Material chosenMaterial;
    public Color labelColor = Color.white;
    public Color chosenLabelColor = Color.black;
    public float touchDepth = 0.05f;

    private bool stickCentred = true;
    private bool leftTouching = true; // a hand that is already at a button when the range opens has to leave it first
    private bool rightTouching = true;
    private bool leaving;

    public override RangeStation Station { get { return stations[current]; } }

    protected override void Awake()
    {
        base.Awake();
        foreach (RangeStation station in stations)
        {
            station.range = this;
            station.gameObject.SetActive(false);
        }
    }

    protected override void Start()
    {
        base.Start();
        for (int i = 0; i < stations.Length; i++)
        {
            stationLabels[i].text = (i + 1) + "  " + stations[i].title;
        }
        Choose(current);
    }

    private void Update()
    {
        if (leaving)
        {
            return; // the blocks are closing in
        }
        ReadHands();
        if (UseConsole())
        {
            return; // back to the menu
        }
        RunShots(Time.deltaTime);
        statusText.text = Station.dualShots ? DualStatus() : Station.Board(rightTake.Status());
        KeepHands();
    }

    // ---------------------------------------------------------------- the board

    // Each pistol has its own line of work, so the board follows both.
    private string DualStatus()
    {
        float gap = Mathf.Abs(leftTake.hitMoment - rightTake.hitMoment);
        if (leftTake.result != "" && rightTake.result != "" && gap < 2f)
        {
            return "Both hit, " + gap.ToString("0.00", CultureInfo.InvariantCulture) + " s apart";
        }
        string leftStatus = leftTake.Status();
        string rightStatus = rightTake.Status();
        return "Left: " + (leftStatus == "" ? "ready" : leftStatus) + "  |  Right: " + (rightStatus == "" ? "ready" : rightStatus);
    }

    // ---------------------------------------------------------------- choosing a mechanic

    public void Choose(int index)
    {
        if (Station.gameObject.activeSelf)
        {
            rightTake.GetReady();
            leftTake.GetReady();
            Station.Leave();
        }
        rightTake.Forget();
        leftTake.Forget();
        Station.gameObject.SetActive(false);
        current = (index + stations.Length) % stations.Length;
        OpenStation();
        for (int i = 0; i < stationButtons.Length; i++)
        {
            stationButtons[i].sharedMaterial = i == current ? chosenMaterial : buttonMaterial;
            stationLabels[i].color = i == current ? chosenLabelColor : labelColor;
        }
        titleText.text = (current + 1) + "  " + Station.title + "  <size=60%>Levels " + Station.levels + "</size>";
        ruleText.text = Station.rule;
        controlsText.text = Station.controls;
        ShowSpeed();
    }

    private void ShowSpeed()
    {
        speedLabel.text = "Playback: " + Station.playback + (Station.speedLocked ? " (fixed)" : "");
    }

    // Returns true when the player leaves for the menu. Nothing can be pressed while a shot is recorded,
    // and a stick or hand that was already there when it ends has to let go first.
    private bool UseConsole()
    {
        bool recording = rightTake.phase == RangePhase.Recording || leftTake.phase == RangePhase.Recording;
        if (Mathf.Abs(right.stick.x) < 0.3f)
        {
            stickCentred = true;
        }
        else if (stickCentred && Mathf.Abs(right.stick.x) > 0.7f)
        {
            stickCentred = false;
            if (!recording)
            {
                Choose(current + (right.stick.x > 0f ? 1 : -1));
            }
        }
        // a hand that holds the grip is flying or pulling something, not pressing buttons
        return Touch(LeftHand, true, !recording && !left.grip, ref leftTouching)
            || Touch(rightHand, false, !recording && !right.grip, ref rightTouching);
    }

    private bool Touch(Transform hand, bool leftHand, bool canPress, ref bool touching)
    {
        Renderer touched = null;
        foreach (Renderer button in stationButtons)
        {
            touched = IsTouching(hand, button) ? button : touched;
        }
        touched = IsTouching(hand, speedButton) ? speedButton : touched;
        touched = IsTouching(hand, menuButton) ? menuButton : touched;
        bool pressed = touched != null && !touching && canPress;
        touching = touched != null;
        if (!pressed)
        {
            return false;
        }
        Buzz(leftHand, 0.4f, 0.05f);
        if (touched == menuButton)
        {
            leaving = true;
            HideMarker();
            gameController.LeaveLevel();
            return true;
        }
        if (touched == speedButton)
        {
            if (!Station.speedLocked)
            {
                Station.playback = (RangeSpeed)(((int)Station.playback + 1) % 3);
                ShowSpeed();
            }
            return false;
        }
        Choose(System.Array.IndexOf(stationButtons, touched));
        return false;
    }

    private bool IsTouching(Transform hand, Renderer button)
    {
        Vector3 point = button.transform.InverseTransformPoint(hand.position + hand.forward * 0.04f);
        return Mathf.Abs(point.x) < 0.5f && Mathf.Abs(point.y) < 0.5f
            && Mathf.Abs(point.z) * button.transform.lossyScale.z < touchDepth;
    }
}
