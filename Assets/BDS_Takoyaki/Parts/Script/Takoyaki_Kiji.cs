
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Takoyaki_Kiji : UdonSharpBehaviour
{
    public GameObject KijiPar;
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

    public void TruePar()
    {
        KijiPar.SetActive(true);
    }

    public void FalsePar()
    {
        KijiPar.SetActive(false);
    }
}
