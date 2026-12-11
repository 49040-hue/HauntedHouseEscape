using UnityEngine;

/// <summary>Trigger outside the exit door. Reaching it wins the game.</summary>
public class EscapeZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) GameManager.Instance.Win();
    }
}
