using UnityEngine;

public class CreditsUnroll : MonoBehaviour
{
    Animator anim;

    void OnEnable()
    {
        anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.Play("Unroll");
        }
    }
}