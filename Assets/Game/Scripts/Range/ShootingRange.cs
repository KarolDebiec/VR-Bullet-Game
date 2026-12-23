using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

// What one controller is doing this frame.
[System.Serializable]
public struct RangeHand
{
    public bool trigger;
    public bool grip;
    public bool secondary;
    public Vector2 stick;
}

// A practice level where every campaign mechanic can be tried and swapped on the spot.
// It runs its own shots, so hitting, missing or firing again never ends the level.
public class ShootingRange : MonoBehaviour
{
    public enum Phase { Ready, Recording, Playback, Result }

    public RangeStation[] stations;
    public int current;
    public Phase phase;

    [Header("Shot")]
    public float rehearsalSpeed = 2f;
    public float splitAngle = 15f;
    public float dotSpacing = 0.25f;
    public float secondShotWait = 3f; // Dual Shots: how long the recording waits for the other hand
    public Vector3 bulletSize = new Vector3(0.03f, 0.03f, 0.11f);
    public GameObject rehearsalBullet;
    public GameObject realBullet;
    public GameObject dot;
    public GameObject greenLine;
    public GameObject redLine;
    public GameObject hitParticleEffect;
    public GameObject hitSoundEffect;

    [Header("Board")]
    public TextMeshPro titleText;
    public TextMeshPro ruleText;
    public TextMeshPro controlsText;
    public TextMeshPro statusText;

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

    [Header("Input")]
    public bool readControllers = true; // off: something else fills in left and right
    public RangeHand left;
    public RangeHand right;

    // How much faster than the recording the playback runs. Full is the speed of a normal shot.
    private static readonly float[] speeds = { 1f, 4f, 10f };
    private const float playbackStep = 1f / 60f;

    private readonly List<RangeShot> shots = new List<RangeShot>();
    private readonly List<Collider> targets = new List<Collider>();
    private readonly RaycastHit[] sweepHits = new RaycastHit[32];
    private RangeHand lastLeft;
    private RangeHand lastRight;
    private GameController gameController;
    private PistolController leftPistol;
    private Transform rightHand;
    private Transform floorMarker;
    private Transform leftMuzzle;
    private float clock;
    private float lastFlight;
    private float resultLeft;
    private bool stickCentred = true;
    private bool leftTouching;
    private bool rightTouching;

    public Transform LeftHand { get; private set; }
    public bool LeftTriggerDown { get { return left.trigger && !lastLeft.trigger; } }
    public RangeStation Station { get { return stations[current]; } }
    public RangeShot MainShot { get { return shots.Count > 0 ? shots[0] : null; } }
    public float Clock { get { return clock; } }

    private void Awake()
    {
        gameController = GameObject.FindGameObjectWithTag("GameController").GetComponent<GameController>();
        gameController.canShootMode = false; // the range fires the shots itself
        LeftController leftController = gameController.playerController.leftController;
        rightHand = gameController.rightController.transform;
        LeftHand = leftController.transform;
        leftMuzzle = LeftHand.Find("PistolBulletOriginLeft");
        leftPistol = leftController.pistol.GetComponent<PistolController>();
        floorMarker = GameObject.FindWithTag("Indicator").transform;
        foreach (RangeStation station in stations)
        {
            station.range = this;
            station.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        for (int i = 0; i < stations.Length; i++)
        {
            stationLabels[i].text = (i + 1) + "  " + stations[i].title;
        }
        // a trigger still held from the menu is not a shot
        lastLeft = Read(XRNode.LeftHand);
        lastRight = Read(XRNode.RightHand);
        Choose(current);
    }

    private void OnDestroy()
    {
        if (gameController != null)
        {
            Forget();
        }
    }

    private void Update()
    {
        if (readControllers)
        {
            left = Read(XRNode.LeftHand);
            right = Read(XRNode.RightHand);
        }
        if (UseConsole())
        {
            return; // back to the menu
        }
        switch (phase)
        {
            case Phase.Ready:
                WaitForShot();
                break;
            case Phase.Recording:
                Record();
                break;
            case Phase.Playback:
                PlayBack();
                break;
            case Phase.Result:
                ShowResult();
                break;
        }
        lastLeft = left;
        lastRight = right;
    }

    private static RangeHand Read(XRNode node)
    {
        RangeHand hand = new RangeHand();
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        device.TryGetFeatureValue(CommonUsages.triggerButton, out hand.trigger);
        device.TryGetFeatureValue(CommonUsages.gripButton, out hand.grip);
        device.TryGetFeatureValue(CommonUsages.secondaryButton, out hand.secondary);
        device.TryGetFeatureValue(CommonUsages.primary2DAxis, out hand.stick);
        return hand;
    }

    // ---------------------------------------------------------------- choosing a mechanic

    public void Choose(int index)
    {
        Station.gameObject.SetActive(false);
        Forget();
        current = (index + stations.Length) % stations.Length;
        Station.gameObject.SetActive(true);
        LeftController leftController = gameController.playerController.leftController;
        leftController.pistol.SetActive(Station.dualShots);
        leftController.hand.SetActive(!Station.dualShots);
        for (int i = 0; i < stationButtons.Length; i++)
        {
            stationButtons[i].sharedMaterial = i == current ? chosenMaterial : buttonMaterial;
            stationLabels[i].color = i == current ? chosenLabelColor : labelColor;
        }
        titleText.text = (current + 1) + "  " + Station.title + "  <size=60%>Levels " + Station.levels + "</size>";
        ruleText.text = Station.rule;
        controlsText.text = Station.controls;
        ShowSpeed();
        GetReady();
    }

    private void ShowSpeed()
    {
        speedLabel.text = "Playback: " + Station.playback + (Station.speedLocked ? " (fixed)" : "");
    }

    // Returns true when the player leaves for the menu. Nothing can be pressed while a shot is recorded,
    // and a stick or hand that was already there when it ends has to let go first.
    private bool UseConsole()
    {
        bool recording = phase == Phase.Recording;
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
        return Touch(LeftHand, XRNode.LeftHand, !recording && !left.grip, ref leftTouching)
            || Touch(rightHand, XRNode.RightHand, !recording && !right.grip, ref rightTouching);
    }

    private bool Touch(Transform hand, XRNode node, bool canPress, ref bool touching)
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
        InputDevices.GetDeviceAtXRNode(node).SendHapticImpulse(0, 0.4f, 0.05f);
        if (touched == menuButton)
        {
            gameController.LoadMenuLevel();
            return true;
        }
        if (touched == speedButton)
        {
            if (!Station.speedLocked)
            {
                Station.playback = (RangeSpeed)(((int)Station.playback + 1) % speeds.Length);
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

    // ---------------------------------------------------------------- recording

    private void GetReady()
    {
        phase = Phase.Ready;
        Station.Clear();
        targets.Clear();
        foreach (Collider item in Station.GetComponentsInChildren<Collider>(true))
        {
            if (item.CompareTag("Target"))
            {
                targets.Add(item);
                Animator animator = item.GetComponentInChildren<Animator>();
                if (animator != null && animator.isActiveAndEnabled)
                {
                    animator.Rebind(); // stand up again
                }
            }
        }
        gameController.pistolController.SetDistanceDisplay(1f);
        leftPistol.SetDistanceDisplay(1f);
        statusText.text = Station.dualShots ? "Hold either trigger to fire" : "Hold the right trigger to fire";
    }

    private void WaitForShot()
    {
        bool fireRight = right.trigger && !lastRight.trigger;
        bool fireLeft = Station.dualShots && LeftTriggerDown;
        if (!fireRight && !fireLeft)
        {
            return;
        }
        Forget();
        phase = Phase.Recording;
        clock = 0f;
        lastFlight = 0f;
        if (fireRight)
        {
            Launch(false);
        }
        if (fireLeft)
        {
            Launch(true);
        }
    }

    private void Launch(bool leftHand)
    {
        RangeShot shot = new RangeShot();
        shot.leftHand = leftHand;
        shot.hand = leftHand ? LeftHand : rightHand;
        shot.position = leftHand ? leftMuzzle.position : gameController.pistolBulletOrigin.transform.position;
        shot.rotation = Heading(shot.hand);
        shot.distanceLeft = gameController.maxBulletDistance;
        AddShot(shot);
    }

    private void AddShot(RangeShot shot)
    {
        shot.flying = true;
        shot.nextDot = shot.distanceLeft;
        shot.path.Add(clock, shot.position, shot.rotation);
        shot.bullet = Instantiate(rehearsalBullet, shot.position, shot.rotation, transform);
        if (shot.hand == null)
        {
            shot.bullet.GetComponent<AudioSource>().Stop(); // four at once would be loud
        }
        shots.Add(shot);
    }

    private static Quaternion Heading(Transform hand)
    {
        Vector3 angles = hand.localEulerAngles;
        return Quaternion.Euler(angles.x, angles.y, 0f);
    }

    private void Record()
    {
        float delta = Time.deltaTime;
        clock += delta;
        if (Station.dualShots && shots.Count < 2)
        {
            bool leftFired = shots[0].leftHand;
            if (leftFired ? right.trigger && !lastRight.trigger : LeftTriggerDown)
            {
                Launch(!leftFired);
            }
        }
        foreach (RangeShot shot in shots)
        {
            if (shot.flying)
            {
                shot.rotation = shot.hand != null ? Heading(shot.hand) : shot.rotation;
                float step = Mathf.Min(rehearsalSpeed * delta, shot.distanceLeft);
                shot.position += shot.rotation * Vector3.forward * step;
                shot.distanceLeft -= step;
            }
        }
        Station.Rehearse(clock, delta);
        if (Station.canSplit && shots.Count == 1 && shots[0].flying && right.secondary && !lastRight.secondary)
        {
            Split(shots[0]);
        }
        bool flying = false;
        foreach (RangeShot shot in shots)
        {
            if (shot.flying)
            {
                Sample(shot);
                flying |= shot.flying;
            }
        }
        ShowDistance();
        MarkFloor();
        if (flying)
        {
            lastFlight = clock;
        }
        bool held = right.trigger || (Station.dualShots && left.trigger);
        bool waiting = Station.dualShots && shots.Count < 2 && clock - lastFlight < secondShotWait;
        statusText.text = waiting && !flying
            ? "Fire the " + (shots[0].leftHand ? "right" : "left") + " hand"
            : Join("Recording " + clock.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s", Station.Status());
        if (!flying && !held && !waiting)
        {
            Commit();
        }
    }

    private void Sample(RangeShot shot)
    {
        shot.path.Add(clock, shot.position, shot.rotation);
        shot.bullet.transform.SetPositionAndRotation(shot.position, shot.rotation);
        if (shot.distanceLeft <= shot.nextDot)
        {
            shot.nextDot -= dotSpacing;
            Instantiate(dot, shot.position, Quaternion.identity, gameController.dotsContainer.transform);
        }
        bool held = shot.leftHand ? left.trigger : right.trigger;
        if (!held && shot.hand == null && shot.distanceLeft > 0f)
        {
            // a branch can no longer be steered, so letting go never cuts it short
            Vector3 end = shot.position + shot.rotation * Vector3.forward * shot.distanceLeft;
            shot.path.Add(clock + shot.distanceLeft / rehearsalSpeed, end, shot.rotation);
        }
        shot.flying = held && shot.distanceLeft > 0f;
    }

    private void Split(RangeShot shot)
    {
        shot.path.Add(clock, shot.position, shot.rotation);
        shot.flying = false;
        shot.bullet.SetActive(false);
        Quaternion[] branches =
        {
            Quaternion.Euler(-splitAngle, 0f, 0f), Quaternion.Euler(splitAngle, 0f, 0f),
            Quaternion.Euler(0f, -splitAngle, 0f), Quaternion.Euler(0f, splitAngle, 0f)
        };
        foreach (Quaternion branch in branches)
        {
            RangeShot part = new RangeShot();
            part.parent = shot;
            part.position = shot.position;
            part.rotation = shot.rotation * branch;
            part.distanceLeft = shot.distanceLeft;
            AddShot(part);
        }
    }

    private void ShowDistance()
    {
        foreach (RangeShot shot in shots)
        {
            PistolController pistol = shot.leftHand ? leftPistol : gameController.pistolController;
            pistol.SetDistanceDisplay(shot.distanceLeft / gameController.maxBulletDistance);
        }
    }

    // The disc under the bullet shows how far away it is, as in the other levels.
    private void MarkFloor()
    {
        RaycastHit hit;
        if (shots[0].flying && Physics.Raycast(shots[0].position, Vector3.down, out hit, 10f, Physics.AllLayers, QueryTriggerInteraction.Collide)
            && hit.collider.CompareTag("Obstacle"))
        {
            floorMarker.position = hit.point;
        }
        else
        {
            HideMarker();
        }
    }

    private void HideMarker()
    {
        floorMarker.position = new Vector3(0f, -1000f, 0f);
    }

    // ---------------------------------------------------------------- playback

    private void Commit()
    {
        phase = Phase.Playback;
        clock = 0f;
        HideMarker();
        foreach (RangeShot shot in shots)
        {
            Destroy(shot.bullet);
            shot.bullet = null;
        }
        Station.Replay(0f);
    }

    private void PlayBack()
    {
        // small steps, so moving props and fast bullets meet in the same places at any frame rate
        float remaining = Time.deltaTime * speeds[(int)Station.playback];
        bool flying = true;
        while (remaining > 0f && flying)
        {
            float step = Mathf.Min(remaining, playbackStep);
            remaining -= step;
            clock += step;
            Station.Replay(clock);
            Physics.SyncTransforms();
            flying = false;
            foreach (RangeShot shot in shots)
            {
                if (!shot.done)
                {
                    Advance(shot);
                    flying |= !shot.done;
                }
            }
        }
        Station.Live(Time.deltaTime);
        statusText.text = Join("Playback", Station.Status());
        if (!flying)
        {
            Finish();
        }
    }

    private void Advance(RangeShot shot)
    {
        if (shot.parent != null && shot.parent.stopped)
        {
            shot.done = true; // the bullet never got as far as the split
            return;
        }
        if (clock < shot.path.Start)
        {
            return;
        }
        if (shot.bullet == null)
        {
            shot.path.Read(shot.path.Start, out shot.position, out shot.rotation);
            shot.bullet = Instantiate(realBullet, shot.position, shot.rotation, transform);
            if (shot.hand == null)
            {
                shot.bullet.GetComponent<AudioSource>().Stop();
            }
            shot.line = AddLine(greenLine);
            shot.line.AddPoint(shot.position);
        }
        Vector3 next;
        shot.path.Read(clock, out next, out shot.rotation);
        Collider hit = Sweep(shot, ref next);
        shot.position = next;
        shot.bullet.transform.SetPositionAndRotation(shot.position, shot.rotation);
        shot.line.AddPoint(shot.position);
        if (hit != null)
        {
            shot.stopped = true;
            Hit(shot, hit);
        }
        if (hit != null || clock >= shot.path.End)
        {
            shot.done = true;
            Destroy(shot.bullet);
        }
    }

    private Collider Sweep(RangeShot shot, ref Vector3 next)
    {
        Vector3 move = next - shot.position;
        float distance = move.magnitude;
        if (distance <= 0f)
        {
            return null;
        }
        Vector3 direction = move / distance;
        int count = Physics.BoxCastNonAlloc(shot.position, bulletSize * 0.5f, direction, sweepHits, shot.rotation,
            distance, Physics.AllLayers, QueryTriggerInteraction.Collide);
        Collider closest = null;
        float closestDistance = Mathf.Infinity;
        for (int i = 0; i < count; i++)
        {
            Collider other = sweepHits[i].collider;
            if (sweepHits[i].distance < closestDistance && (other.CompareTag("Target") || other.CompareTag("Obstacle")))
            {
                closest = other;
                closestDistance = sweepHits[i].distance;
            }
        }
        if (closest != null)
        {
            next = shot.position + direction * closestDistance;
        }
        return closest;
    }

    private void Hit(RangeShot shot, Collider other)
    {
        Instantiate(hitParticleEffect, shot.position, shot.rotation, transform);
        Instantiate(hitSoundEffect, shot.position, shot.rotation, transform);
        if (other.CompareTag("Target"))
        {
            shot.target = other;
            shot.hitTime = clock;
            gameController.audioSource.PlayOneShot(gameController.winClip);
            Animator animator = other.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.SetTrigger("Hit");
            }
            return;
        }
        LineController rest = AddLine(redLine);
        rest.AddPoint(shot.position);
        for (float time = clock; time < shot.path.End; time += 0.05f)
        {
            AddPathPoint(rest, shot, time);
        }
        AddPathPoint(rest, shot, shot.path.End);
        ObstacleController obstacle = other.GetComponent<ObstacleController>();
        if (obstacle != null && !obstacle.isJiggle)
        {
            obstacle.ObstacleHit();
        }
        gameController.audioSource.PlayOneShot(gameController.missClip);
    }

    private static void AddPathPoint(LineController line, RangeShot shot, float time)
    {
        Vector3 position;
        Quaternion rotation;
        shot.path.Read(time, out position, out rotation);
        line.AddPoint(position);
    }

    private LineController AddLine(GameObject prefab)
    {
        GameObject line = Instantiate(prefab, Vector3.zero, Quaternion.identity, gameController.bulletTrail.transform);
        return line.GetComponent<LineController>();
    }

    private void Finish()
    {
        phase = Phase.Result;
        resultLeft = Station.resultTime;
        gameController.clearDots();
        int hits = 0;
        foreach (Collider target in targets)
        {
            hits += shots.Exists(shot => shot.target == target) ? 1 : 0;
        }
        statusText.text = Station.Report(shots, hits, targets.Count);
    }

    private void ShowResult()
    {
        Station.Live(Time.deltaTime);
        resultLeft -= Time.deltaTime;
        bool fire = (right.trigger && !lastRight.trigger) || (Station.dualShots && LeftTriggerDown);
        if (fire || resultLeft <= 0f)
        {
            string result = statusText.text;
            GetReady();
            if (fire)
            {
                WaitForShot();
            }
            else
            {
                statusText.text = result; // stays up until the next shot
            }
        }
    }

    // Drops the shot and everything it left in the room.
    private void Forget()
    {
        foreach (RangeShot shot in shots)
        {
            if (shot.bullet != null)
            {
                Destroy(shot.bullet);
            }
        }
        shots.Clear();
        gameController.clearDots();
        gameController.ClearBulletTrail();
        if (floorMarker != null)
        {
            HideMarker();
        }
    }

    private static string Join(string first, string second)
    {
        return second == "" ? first : first + "  |  " + second;
    }
}
