
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Takoyaki_Takoasi : UdonSharpBehaviour
{
    public GameObject TakoasiPar;
    public GameObject TakoasiPos;
    void Start()
    {

    }

    public override void OnPickupUseDown()
    {
        SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "TruePar");
    }

    public override void OnPickupUseUp()
    {
        SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "FalsePar");
    }

    public override void OnDrop()
    {
        SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "DropRes");
    }

    public void TruePar()
    {
        TakoasiPar.SetActive(true);
    }

    public void FalsePar()
    {
        TakoasiPar.SetActive(false);
    }

    public void DropRes()
    {
        this.transform.position = TakoasiPos.transform.position;
    }
}
