
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Takoyaki_Kusi : UdonSharpBehaviour
{
    private Animator KusiAni;

    void Start()
    {
        KusiAni = this.GetComponent<Animator>();
    }

    public override void OnPickupUseDown()
    {
        SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "TEat");
    }

    public void TEat()
    {
        KusiAni.SetBool("Takoyaki_Kusi", false);
    }
}
