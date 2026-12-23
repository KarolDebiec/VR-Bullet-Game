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
    }

    private void ChooseLast()
    {
        int count = commissionsInside.Count;
        menuLevelController.chosenLevel = count > 0 ? commissionsInside[count - 1].commissionLevel : null;
    }

    public void PulledLever()
    {
        menuLevelController.ActivatedCommissionBox();
    }


}
