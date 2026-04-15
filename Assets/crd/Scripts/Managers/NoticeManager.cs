
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class NoticeManager : UdonSharpBehaviour
{
    public float duration = 3.0f;
    public GameObject gameNoticeBoard;

    private TextMeshProUGUI gameNoticeText;
    void Start()
    {
        gameNoticeText = gameNoticeBoard.GetComponentInChildren<TextMeshProUGUI>();
        gameNoticeBoard.SetActive(false);
    }

    public void ShowNotice(string notice)
    {
        gameNoticeText.text = notice;
        gameNoticeBoard.SetActive(true);
        SendCustomEventDelayedSeconds(nameof(HideNotice), duration);
    }

    public void HideNotice()
    {
        gameNoticeBoard.SetActive(false);
    }
}
