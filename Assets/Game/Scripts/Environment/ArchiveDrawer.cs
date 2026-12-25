using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// The desk shows what can be played next, this drawer what was already played.
// Pull it open and move a hand over the folders: the closest one rises. Let it go anywhere and it opens on the rest,
// with a contract for every finished job in it. Such a contract starts its job the same way a new one does.
public class ArchiveDrawer : MonoBehaviour
{
    public MenuLevelController menu;
    public ContractDesk desk;
    public LevelChange change;
    public Transform drawer;
    public XRSimpleInteractable handle;
    public Collider handleGrip;
    public GameObject contents; // everything that cannot be seen while the drawer is shut
    public ArchiveFolder[] folders;
    public Transform rest; // the fold of the folder that is being read
    public Transform[] arms; // swing up as the drawer opens and hold that folder
    public Transform mouth; // where a finished contract slides in
    public XRDirectInteractor[] hands; // left, right
    public TextMeshPro sign;
    public TextMeshPro heading;
    public string headingAllDone;

    public float travel = 0.17f;
    public float slideTime = 0.3f;
    public Bounds reach = new Bounds(new Vector3(0f, 0.90f, 0.575f), new Vector3(0.62f, 0.20f, 0.29f)); // over the folders, seen from the drawer
    public float stickiness = 0.01f; // how much closer the next folder has to be
    public float restArea = 0.35f; // contracts on the desk behind an open folder cannot be taken by accident
    public float filingPause = 0.5f;

    private const float FolderIsOut = 0.55f; // the drawer does not shut without its folders
    private static readonly XRNode[] nodes = { XRNode.LeftHand, XRNode.RightHand };

    private readonly List<CommissionCard> toFile = new List<CommissionCard>();
    private readonly Dictionary<ArchiveFolder, bool> taken = new Dictionary<ArchiveFolder, bool>(); // in a hand, and whether it left the drawer
    private string headingUsual;
    private Vector3 shut;
    private ArchiveFolder reading;
    private ArchiveFolder chosen;
    private bool pulling;
    private bool wide; // where the drawer goes when it is let go
    private float amount; // 0 shut, 1 open
    private int pullingHand = -1;
    private float pulledFrom;
    private float amountBefore;
    private float pause;

    public float Amount { get { return amount; } }
    public ArchiveFolder Chosen { get { return chosen; } }
    public ArchiveFolder Reading { get { return reading; } }

    private void Awake()
    {
        shut = drawer.localPosition;
        headingUsual = heading.text;
        foreach (ArchiveFolder folder in folders)
        {
            folder.Prepare(drawer);
        }
    }

    private void OnEnable()
    {
        amount = 0f;
        wide = false;
        pulling = false;
        reading = null;
        chosen = null;
        taken.Clear();
        toFile.Clear();
        pause = filingPause;
        foreach (CommissionCard contract in desk.Cards.ToArray())
        {
            bool done = JobRecord.IsDone(contract.number);
            if (done && !contract.Filed)
            {
                toFile.Add(contract); // just finished: the player sees where it goes
            }
            else if (!done && contract.Filed)
            {
                desk.ThrowAway(contract);
            }
        }
        if (toFile.Count == 0)
        {
            desk.Fill();
        }
        CoverDesk();
        MoveDrawer();
        foreach (ArchiveFolder folder in folders)
        {
            folder.PutBack(drawer);
        }
        Count();
    }

    private ArchiveFolder FolderOf(int number)
    {
        foreach (ArchiveFolder folder in folders)
        {
            if (folder.Contains(number))
            {
                return folder;
            }
        }
        return null;
    }

    private void Count()
    {
        int done = 0;
        for (int number = 1; number <= JobRecord.Jobs; number++)
        {
            done += JobRecord.IsDone(number) ? 1 : 0;
        }
        done -= toFile.Count;
        sign.text = "<b>ARCHIVE</b>   " + done + " of " + JobRecord.Jobs + " done";
        heading.text = done < JobRecord.Jobs ? headingUsual : headingAllDone;
        foreach (ArchiveFolder folder in folders)
        {
            folder.Count();
        }
    }

    // Call this before the menu is hidden, or what is held stays in the hand.
    public void LetGo()
    {
        foreach (ArchiveFolder folder in folders)
        {
            Cancel(folder.grab);
        }
        Cancel(handle);
    }

    private static void Cancel(XRBaseInteractable item)
    {
        if (item.isSelected)
        {
            item.interactionManager.CancelInteractableSelection((IXRSelectInteractable)item);
        }
    }

    private void Update()
    {
        FileFinished();
        Pull();
        MoveDrawer();
        if (amount <= 0f)
        {
            return;
        }
        Choose();
        foreach (ArchiveFolder folder in folders)
        {
            Follow(folder);
            folder.Move(drawer, folder == reading ? rest : null, folder == chosen, Time.deltaTime);
        }
        if (reading != null && reading.ShowsContracts)
        {
            Lay(reading);
        }
    }

    // The finished contracts of this folder. New ones are made one at a time, so opening it never makes the picture stop.
    private void Lay(ArchiveFolder folder)
    {
        for (int number = folder.first; number < folder.first + ArchiveFolder.Size; number++)
        {
            CommissionCard contract = JobRecord.IsDone(number) ? desk.Find(number) : null;
            if (contract == null && JobRecord.IsDone(number))
            {
                contract = desk.Make(number);
                contract.File(folder, null);
                contract.PutInPlace();
                return;
            }
            if (contract != null && contract.Filed && !contract.gameObject.activeSelf)
            {
                contract.gameObject.SetActive(true);
            }
        }
    }

    private void FileFinished()
    {
        if (toFile.Count == 0 || (change != null && change.Busy))
        {
            return;
        }
        pause -= Time.deltaTime;
        if (pause > 0f)
        {
            return;
        }
        foreach (CommissionCard contract in toFile)
        {
            contract.File(FolderOf(contract.number), mouth);
        }
        toFile.Clear();
        desk.Fill();
        CoverDesk();
        Count();
    }

    // ---------------------------------------------------------------- the drawer

    private void Pull()
    {
        float before = amount;
        if (handle.isSelected)
        {
            Transform hand = handle.interactorsSelecting[0].transform;
            float z = transform.InverseTransformPoint(hand.position).z;
            if (!pulling)
            {
                pulling = true;
                pullingHand = HandOn(handle);
                pulledFrom = z;
                amountBefore = amount;
            }
            amount = Mathf.Clamp01(amountBefore + (pulledFrom - z) / travel);
            wide = amount > (amountBefore < 0.5f ? 0.35f : 0.65f); // it goes on the way it was moved
        }
        else
        {
            pulling = false;
            amount = Mathf.MoveTowards(amount, wide ? 1f : 0f, Time.deltaTime / slideTime);
        }
        if (!wide && reading != null)
        {
            Read(null);
        }
        if (!wide && before > 0f)
        {
            foreach (ArchiveFolder folder in folders)
            {
                if (!folder.IsHome)
                {
                    amount = Mathf.Max(amount, Mathf.Min(before, FolderIsOut));
                }
            }
        }
        if (amount != before && (amount <= 0f || amount >= 1f))
        {
            Tick(pullingHand, 0.6f, 0.04f); // it clicks into place, also when it was let go halfway
        }
    }

    private void MoveDrawer()
    {
        drawer.localPosition = shut + Vector3.back * travel * amount;
        float turn = 90f * (1f - Mathf.SmoothStep(0f, 1f, amount));
        arms[0].localRotation = Quaternion.Euler(0f, 0f, -turn);
        arms[1].localRotation = Quaternion.Euler(0f, 0f, turn);
        if (contents.activeSelf != amount > 0f)
        {
            contents.SetActive(amount > 0f);
        }
    }

    // ---------------------------------------------------------------- the folders

    // The folder closest to a free hand rises. It stays up until another one is clearly closer.
    private void Choose()
    {
        ArchiveFolder next = null;
        int side = -1;
        float closest = float.MaxValue;
        for (int i = 0; i < hands.Length && wide && amount >= 1f; i++)
        {
            Vector3 hand = drawer.InverseTransformPoint(hands[i].transform.position);
            if (hands[i].hasSelection || !reach.Contains(hand))
            {
                continue;
            }
            foreach (ArchiveFolder folder in folders)
            {
                float distance = Mathf.Abs(hand.x - folder.TabX) - (folder == chosen ? stickiness : 0f);
                if (distance < closest && folder.IsHome)
                {
                    closest = distance;
                    next = folder;
                    side = i;
                }
            }
        }
        if (next != null && next != chosen)
        {
            Tick(side, 0.25f, 0.015f);
        }
        chosen = next;
        handleGrip.enabled = chosen == null || handle.isSelected; // a squeeze over the folders takes a folder
    }

    private void Follow(ArchiveFolder folder)
    {
        bool overDrawer = reach.Contains(drawer.InverseTransformPoint(folder.grip.transform.position));
        bool left;
        bool wasTaken = taken.TryGetValue(folder, out left);
        if (folder.Held)
        {
            if (!wasTaken)
            {
                Tick(HandOn(folder.grab), 0.4f, 0.03f);
            }
            taken[folder] = left || !overDrawer;
            if (folder == reading)
            {
                Read(null);
            }
        }
        else if (wasTaken)
        {
            taken.Remove(folder);
            // brought back to the drawer it goes in, let go anywhere else (or not carried at all) it is opened
            if (wide && !(left && overDrawer))
            {
                Read(folder);
            }
        }
    }

    private void Read(ArchiveFolder folder)
    {
        reading = folder;
        CoverDesk();
    }

    private void CoverDesk()
    {
        foreach (CommissionCard contract in desk.Cards)
        {
            contract.Covered = reading != null && Vector3.Distance(contract.Home, rest.position) < restArea;
        }
    }

    // ---------------------------------------------------------------- what the hands feel

    private int HandOn(XRBaseInteractable item)
    {
        for (int i = 0; i < hands.Length; i++)
        {
            if (item.isSelected && ReferenceEquals(item.interactorsSelecting[0], hands[i]))
            {
                return i;
            }
        }
        return -1;
    }

    private static void Tick(int hand, float strength, float seconds)
    {
        if (hand >= 0)
        {
            InputDevices.GetDeviceAtXRNode(nodes[hand]).SendHapticImpulse(0, strength, seconds);
        }
    }

    [ContextMenu("Forget all finished jobs")]
    private void ForgetAll()
    {
        JobRecord.ForgetAll();
    }
}
