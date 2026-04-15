
using System.Runtime.CompilerServices;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;
using VRC.Udon.Security;

public class ScoreManager : UdonSharpBehaviour
{
    public TextMeshProUGUI playerSocreTableUi;
    public GameObject roleManager;

    [UdonSynced]
    private string _playerScoreTableString;
    [UdonSynced]
    private int _totalScore = 0;

    private DataDictionary _playerScoreTable;
    private RoleManager _roleManager;
    private VRCPlayerApi _localPlayer;
    void Start()
    {
        _playerScoreTableString = "Format | Player: Role: Score";
        _playerScoreTable = new DataDictionary();
        _roleManager = roleManager.GetComponent<RoleManager>();
    }

    public void AddPlayer(string playerName)
    {
        if (!Networking.IsOwner(gameObject)) return;

        if (_playerScoreTable.ContainsKey(playerName)) return;

        _playerScoreTable[playerName] = 0;

        _SyncPlayerScoreTable();
    }

    public void RemovePlayer(string playerName)
    {
        if(!Networking.IsOwner(gameObject)) return;

        _playerScoreTable.Remove(playerName);

        _SyncPlayerScoreTable();
    }

    public void SyncPlayerScore(string playerName, int deltaScore)
    {
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(_SyncTableWithOwner), playerName, deltaScore);
    }

    [NetworkCallable]
    public void _SyncTableWithOwner(string playerName, int deltaScore)
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (!_playerScoreTable.ContainsKey(playerName)) return;

        _playerScoreTable[playerName] = _playerScoreTable[playerName].Int + deltaScore;
        _totalScore += deltaScore;

        _SyncPlayerScoreTable();
    }

    public override void OnDeserialization()
    {
        VRCJson.TryDeserializeFromJson(_playerScoreTableString, out DataToken result);
        _playerScoreTable = result.DataDictionary;
        RefreshScoreUI();
    }

    public override void OnPlayerJoined(VRCPlayerApi player)
    {
        AddPlayer(player.displayName);
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        RemovePlayer(player.displayName);
    }

    public void RefreshScoreUI()
    {
        string notice = "Format | Player: Role: Socre\n\n";
        DataList players = _playerScoreTable.GetKeys();
        for (int i = 0; i < _playerScoreTable.Count; i++)
        {
            string player = players[i].ToString();
            string role = _roleManager.GetRole(player);
            role = role == null ? "No Role" : role;
            notice += $"{player}: {role}: {_playerScoreTable[player]}\n";
        }
        notice += $"\nTotal Score: {_totalScore}\n";
        notice += $"Your team's class: {EvaluateScore()}\n";
        notice += "Rubric: Pass 300 | Merit 500 | Distinction 700\n";
        
        playerSocreTableUi.text = notice;
    }

    private string EvaluateScore()
    {
        if (_totalScore < 300)
            return "Fail";
        if (_totalScore >= 300 && _totalScore < 500)
            return "Pass";
        if (_totalScore >= 500 && _totalScore < 700)
            return "Merit";
        if (_totalScore >=700)
            return "Distinction";
        else
            return "Unknown";
    }

    private void _SyncPlayerScoreTable()
    {
        VRCJson.TrySerializeToJson(_playerScoreTable, JsonExportType.Minify, out DataToken result);
        _playerScoreTableString = result.ToString();
        RequestSerialization();
        RefreshScoreUI();
    }
}
