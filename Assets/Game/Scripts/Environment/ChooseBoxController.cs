using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChooseBoxController : MonoBehaviour
{
    public MenuLevelController menuLevelController;
    private readonly List<CommissionScript> commissionsInside = new List<CommissionScript>();

    public void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Commission")
        {
            Debug.Log("nowa komisja");
            CommissionScript commissionScript = other.GetComponent<CommissionScript>();
            commissionsInside.Remove(commissionScript);
            commissionsInside.Add(commissionScript);
            ChooseLast();
           
        }
    }
    public void OnTriggerExit(Collider other)
    {
        if (other.tag == "Commission" && commissionsInside.Remove(other.GetComponent<CommissionScript>()))
        {
            ChooseLast();
        }
    }

    private void OnDisable()// leaving the menu gives no exit events
    {
        commissionsInside.Clear();
        Chosen = null;
    }

    // The contract the lever would start, if there is one.
    public CommissionCard Chosen { get; private set; }

    private void ChooseLast()
    {
        int count = commissionsInside.Count;
        CommissionScript last = count > 0 ? commissionsInside[count - 1] : null;
        Chosen = last != null ? last.GetComponent<CommissionCard>() : null;
        menuLevelController.Choose(last != null ? last.commissionLevel : null, last != null ? last.levelPath : null, Chosen != null ? Chosen.number : 0);
    }

    public void PulledLever()
    {
        if (Chosen != null)
        {
            Chosen.Approve();
        }
        menuLevelController.ActivatedCommissionBox();
    }


}
