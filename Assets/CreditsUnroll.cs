using UnityEngine;

public class CreditsUnroll : MonoBehaviour
{
    public Animator anim;

    void OnEnable()
    {
        if (anim == null)
            anim = GetComponent<Animator>();

        anim.Play("Unroll");
    }

    public void CloseScroll()
    {
        Debug.Log("CloseScroll was called!");

        if (anim == null)
            anim = GetComponent<Animator>();

        anim.Play("RollUp");
        Invoke("HidePanel", 0.6f);
    }

    void HidePanel()
    {
        gameObject.SetActive(false);
    }
}