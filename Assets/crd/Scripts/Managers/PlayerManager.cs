using System.Collections.Generic;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class PlayerManager : UdonSharpBehaviour
{
    public GameObject noticeUi;
    public float duration = 3.0f;

    private void Start()
    {
        HidePanel();
    }

    public override void OnPlayerJoined(VRCPlayerApi player)
    {
        string notice = player.displayName + " has joined the game!";
        ShowPanel(notice);
        
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        string notice = player.displayName + " has left the game!";
        ShowPanel(notice);
    }

    private void ShowPanel(string notice)
    {
        TextMeshProUGUI noticeUiText = noticeUi.GetComponentInChildren<TextMeshProUGUI>();
        noticeUiText.text = notice;
        noticeUi.SetActive(true);

        SendCustomEventDelayedSeconds(nameof(HidePanel), duration);
    }

    public void HidePanel()
    {
        noticeUi.SetActive(false);
    }
}
