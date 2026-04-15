
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class T_Making_Col : UdonSharpBehaviour
{
    public GameObject TMakingPre;

    private Animator TMakingAni;

    public int TMaking ;
    private int SteamTime;
    private float SteamTimer;
    private bool SteamTimerSw;
    void Start()
    {
        TMakingAni = TMakingPre.GetComponent<Animator>();
        TMaking = 0;
        SteamTime = 5;
        SteamTimer = 0;
        SteamTimerSw = false;

    }

    private void Update()
    {
        if (SteamTimerSw && TMaking==3)
        {
            SteamTimer += Time.deltaTime;

            if (SteamTimer >= SteamTime)
            {
                TMakingAni.SetFloat("TMaking_Now", 4);
                TMaking = 4;
                SteamTimer = 0;
                SteamTimerSw = false;
                this.gameObject.layer = 15;
            }
        }
    }

    private void OnParticleCollision(GameObject other)
    {

        if (other.gameObject.layer == 15 && TMaking==0)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "TMaking1");
        }
        else if (other.gameObject.layer == 16 && TMaking==1)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "TMaking2");
        }

    }

    public void OnTriggerEnter(Collider col)
    {

        if (col.gameObject.layer == 17 && TMaking==2)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "TMaking3");
        }
        else if (col.gameObject.layer == 17 && TMaking == 4)
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "TMakeEnd");
        }

    }

    public void TMaking1()
    {
        TMakingAni.SetFloat("TMaking_Now", 1);
        TMaking = 1;
    }

    public void TMaking2()
    {
        TMakingAni.SetFloat("TMaking_Now", 2);
        TMaking = 2;
    }

    public void TMaking3()
    {
        TMakingAni.SetFloat("TMaking_Now", 3);
        TMaking = 3;
        SteamTimer = 0;
        SteamTimerSw = true;
    }

    public void TMakeEnd()
    {
        TMakingAni.SetFloat("TMaking_Now", 0);
        TMaking = 0;
        this.gameObject.layer = 17;
    }
}
