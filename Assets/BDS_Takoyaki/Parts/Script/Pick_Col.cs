
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Pick_Col : UdonSharpBehaviour
{

    [SerializeField] private GameObject Kiri_Pre;
    private Animator Kiri_Ani;

    void Start()
    {
        Kiri_Ani = Kiri_Pre.GetComponent<Animator>();
    }

    public void OnTriggerEnter(Collider col)
    {

        if (col.gameObject.layer == 15)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "Pick_Takoyaki");
        }
       

    }

    public void Pick_Takoyaki()
    {       
        Kiri_Ani.SetBool("Takoyaki_Pick", true);
    }

}
