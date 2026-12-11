using UnityEngine;

public enum ItemType { Key, Battery }

/// <summary>Collectible (key or battery). Uses a trigger collider.</summary>
public class KeyCollect : MonoBehaviour
{
    public ItemType type = ItemType.Key;
    public AudioClip pickupClip;
    public float batteryAmount = 40f;
    public float spinSpeed = 90f;

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (type == ItemType.Key)
        {
            GameManager.Instance.CollectKey();
        }
        else
        {
            FlashlightController fl = other.GetComponentInChildren<FlashlightController>();
            if (fl != null) fl.AddBattery(batteryAmount);
            UIManager.Instance.ShowMessage("Battery collected!", 2f);
        }

        if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, 1f);
        Destroy(gameObject);
    }
}
