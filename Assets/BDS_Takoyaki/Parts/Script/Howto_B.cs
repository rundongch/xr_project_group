
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Howto_B : UdonSharpBehaviour
{
    [SerializeField] private GameObject Howto_Pic;

    void Start()
    {
        
    }

    public override void Interact()
    {
        Howto_Pic.SetActive(!Howto_Pic.activeSelf);
    }
}
