using System.Runtime.CompilerServices;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDKBase;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BeginGame : UdonSharpBehaviour
{
    public GameObject airWall;
    public GameObject panel;
    public GameObject noticeManager;
    public GameObject roleManager;
    public GameObject scoreManager;
    public float duration = 3.0f;

    [UdonSynced] public bool hasStarted = false;

    private NoticeManager _noticeManager;
    private RoleManager _roleManager;
    private ScoreManager _scoreManager;

    private void Start()
    {
        ApplyState();
        _noticeManager = noticeManager.GetComponent<NoticeManager>();
        _roleManager = roleManager.GetComponent<RoleManager>();
        _scoreManager = scoreManager.GetComponent<ScoreManager>();
    }

    public override void OnDeserialization()
    {
        ApplyState();
    }

    public void OnClick()
    {
        if (Networking.LocalPlayer == null) return;
        if (!Networking.IsMaster)
        {
            _noticeManager.ShowNotice("You are not the owner.");
            return;
        }

        if (_roleManager.HasEmptyRoll())
        {
            _noticeManager.ShowNotice("There exists at least one unassigned role.");
            return;
        }

        StartGame();
    }

    public void StartGame()
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (hasStarted) return;

        hasStarted = true;
        RequestSerialization();
        ApplyState();

        _scoreManager.RefreshScoreUI();
    }

    private void ApplyState()
    {
        bool showLobby = !hasStarted;

        if (airWall != null) airWall.SetActive(showLobby);
        if (panel != null) panel.SetActive(showLobby);
    }
}