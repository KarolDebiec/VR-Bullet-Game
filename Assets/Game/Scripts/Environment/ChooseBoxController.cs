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
        Chosen = count > 0 ? commissionsInside[count - 1].GetComponent<CommissionCard>() : null;
        menuLevelController.chosenLevel = count > 0 ? commissionsInside[count - 1].commissionLevel : null;
        menuLevelController.chosenNumber = Chosen != null ? Chosen.number : 0;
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
