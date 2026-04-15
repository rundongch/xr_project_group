
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Kusi_Col : UdonSharpBehaviour
{
    public GameObject KusiPre;

    private Animator KusiAni;
    void Start()
    {
        KusiAni = KusiPre.GetComponent<Animator>();
    }

    public void OnTriggerEnter(Collider col)
    {
        if (col.gameObject.layer == 11 && col.GetComponent<Utuwa_Col>().PackNow == 2)
        {
            col.GetComponent<Utuwa_Col>().PackNow = 3;
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "KusiPU");
        }
       
    }
    public void KusiPU()
    {
        KusiAni.SetBool("Takoyaki_Kusi", true);
    }

}
