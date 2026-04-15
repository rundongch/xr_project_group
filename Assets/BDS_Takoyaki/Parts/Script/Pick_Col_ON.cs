
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Pick_Col_ON : UdonSharpBehaviour
{

    [SerializeField] private GameObject Kiri_Pre;
    private Animator Kiri_Ani;

    void Start()
    {
        Kiri_Ani = Kiri_Pre.GetComponent<Animator>();
    }

    public void OnTriggerEnter(Collider col)
    {

        if (col.gameObject.layer == 11 && col.GetComponent<Utuwa_Col>().PackNow == 0)
        {
            col.GetComponent<Utuwa_Col>().PackNow = 4;
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "Put_Takoyaki");
        }

    }

   
    public void Put_Takoyaki()
    {
        Kiri_Ani.SetBool("Takoyaki_Pick", false);
    }
}
