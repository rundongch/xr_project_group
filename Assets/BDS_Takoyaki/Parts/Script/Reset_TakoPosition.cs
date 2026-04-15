
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Reset_TakoPosition : UdonSharpBehaviour
{
    public GameObject[] Takoyaki_Parts = new GameObject[8];
    private Vector3[] PositionMemo = new Vector3[8];
    private Vector3[] RoteMemo = new Vector3[8];

    void Start()
    {
        for(int a = 0; a < 8; a++)
        {
            if (Takoyaki_Parts[a] == null)
            {
                break;
            }

            PositionMemo[a] = Takoyaki_Parts[a].transform.position;
            RoteMemo[a] = Takoyaki_Parts[a].transform.eulerAngles;
        }
    }

    public override void Interact()
    {
        SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "PositionReset");
    }

    public void PositionReset()
    {
        for (int a = 0; a < 8; a++)
        {
            if (Takoyaki_Parts[a] == null)
            {
                break;
            }

            Takoyaki_Parts[a].transform.position = PositionMemo[a];
            Takoyaki_Parts[a].transform.eulerAngles = RoteMemo[a];
        }
    }
}
