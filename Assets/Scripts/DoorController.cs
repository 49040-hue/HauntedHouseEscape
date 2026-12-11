using System.Collections;
using UnityEngine;

/// <summary>Exit door: locked until all keys are collected, then plays the opening animation.</summary>
public class DoorController : MonoBehaviour
{
    public static DoorController Instance { get; private set; }

    public Animator animator;
    public Collider blockingCollider;
    public Renderer panelRenderer;
    public AudioSource audioSource;
    public AudioClip openClip;

    public bool IsOpen { get; private set; }

    void Awake() { Instance = this; }

    public void Unlock()
    {
        if (panelRenderer == null) return;
        Material m = panelRenderer.material;
        m.color = new Color(0.1f, 0.5f, 0.15f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0f, 0.6f, 0.1f));
    }

    public void TryOpen()
    {
        if (IsOpen) return;
        GameManager gm = GameManager.Instance;
        if (gm.KeysCollected >= gm.totalKeys)
        {
            IsOpen = true;
            animator.SetTrigger("Open");
            if (audioSource != null && openClip != null) audioSource.PlayOneShot(openClip);
            UIManager.Instance.ShowMessage("The exit is open! RUN!", 4f);
            StartCoroutine(DisableColliderLater(1.2f));
        }
        else
        {
            int missing = gm.totalKeys - gm.KeysCollected;
            UIManager.Instance.ShowMessage("The door is locked. You need " + missing + " more key(s).", 3f);
        }
    }

    IEnumerator DisableColliderLater(float t)
    {
        yield return new WaitForSeconds(t);
        if (blockingCollider != null) blockingCollider.enabled = false;
    }
}
