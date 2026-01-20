

using UnityEngine;

public class testes : MonoBehaviour()
{
    public attackType atkType;
    void Start()
    {
        switch (atkType)
        {
            case attackType.melee:
                Debug.Log("Melee Attack Selected");
                break;
            case attackType.ranged:
                Debug.Log("Ranged Attack Selected");
                break;
            case attackType.magic:
                Debug.Log("Magic Attack Selected");
                break;
            default:
                Debug.Log("No Attack Selected");
                break;
        }
    }
}
public enum attackType
{
    melee,
    ranged,
    magic
}	
