
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Utuwa_Col : UdonSharpBehaviour
{
    public GameObject PackPre;

    private Animator PackAni;

    public int PackNow;
    void Start()
    {
        PackAni = PackPre.GetComponent<Animator>();
        PackNow = 0;
    }

    private void Update()
    {
        if (PackNow == 3)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "PackOFF");
        }
        else if(PackNow == 4)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "Pack1");
        }
    }

    public void OnTriggerEnter(Collider col)
    {
       
        if (col.gameObject.layer == 16 && PackNow == 1)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "Pack2");
        }
        
    }

    public void Pack1()
    {
        PackAni.SetFloat("Pack_Now", 1);
        PackNow = 1;
    }

    public void Pack2()
    {
        PackAni.SetFloat("Pack_Now", 2);
        PackNow = 2;
    }

    public void PackOFF()
    {
        PackAni.SetFloat("Pack_Now", 0);
        PackNow = 0;
    }
}
