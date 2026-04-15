using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using UnityEngine.Rendering.PostProcessing;
using System.Collections.Generic;
using TMPro;
using VRC.SDK3.Data;
using BestHTTP.SecureProtocol.Org.BouncyCastle.Asn1.X509;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class RoleManager : UdonSharpBehaviour
{
    public TextMeshProUGUI roleText;

    [UdonSynced]
    private string roleString;

    private DataDictionary rolePlayersTable;

    private void Start()
    {
        rolePlayersTable = new DataDictionary();
        rolePlayersTable["Chef"] = new DataList();
        rolePlayersTable["Waiter"] = new DataList();
        rolePlayersTable["Receptor"] = new DataList();
    }

    public void SelectChef()
    {
        SelectRole("Chef");
    }

    public void SelectReceptor()
    {
        SelectRole("Receptor");
    }

    public void SelectWaiter()
    {
        SelectRole("Waiter");
    }

    public bool HasEmptyRoll()
    {
        DataList roleTypes = rolePlayersTable.GetKeys();

        for(int i = 0; i < roleTypes.Count; i++)
        {
            DataToken roleType = roleTypes[i];
            DataList names = rolePlayersTable[roleType].DataList;
            if(names.Count == 0) return true;
        }

        return false;
    }

    public override void OnDeserialization()
    {
        UpdateData();
        UpdatePanel();
    }

    public bool IsChef(string name)
    {
        return IsRole(name, "Chef");
    }

    public bool IsWaiter(string name)
    {
        return IsRole(name, "Waiter");
    }

    public bool IsReceptor(string name)
    {
        return IsRole(name, "Receptor");
    }

    private bool IsRole(string name, string role)
    {
        return rolePlayersTable[role].DataList.Contains(name);
    }

    private void SelectRole(string role)
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;

        string playerName = localPlayer.displayName;
        Networking.SetOwner(localPlayer, gameObject);

        DataList roleTypes = rolePlayersTable.GetKeys();

        for (int i = 0; i < roleTypes.Count; i++)
        {
            DataToken roleType = roleTypes[i];
            DataList names = rolePlayersTable[roleType].DataList;
            int idx = names.IndexOf(playerName);
            if (idx != -1) 
                names.RemoveAt(idx);
        }
        DataList targetRole = rolePlayersTable[role].DataList;
        targetRole.Add(playerName);

        VRCJson.TrySerializeToJson(rolePlayersTable, JsonExportType.Minify, out DataToken result);
        roleString = result.ToString();

        RequestSerialization();
        UpdatePanel();
    }

    public string GetRole(string name)
    {
        DataList roles = rolePlayersTable.GetKeys();
        for (int i = 0;i < roles.Count;i++)
        {
            DataToken role = roles[i]; 
            DataList names = rolePlayersTable[role].DataList;
            if (names.Contains(name)) return role.ToString();
        }

        return null;
    }

    private void UpdatePanel()
    {
        string notice = "";
        DataList roleTypes = rolePlayersTable.GetKeys();
        for (int i = 0; i < roleTypes.Count; i++)
        {
            string roleType = roleTypes[i].ToString();
            notice += roleType + ":\n";

            DataList names = rolePlayersTable[roleType].DataList;

            if (names.Count > 0)
                for (int j = 0; j < names.Count; j++)
                {
                    string name = names[j].ToString();
                    notice += name + "\n";
                }
            else notice += "EMPTY NAME LIST\n";

            notice += "\n";
        }

        roleText.text = notice;
    }

    private void UpdateData()
    {
        VRCJson.TryDeserializeFromJson(roleString, out DataToken result);
        rolePlayersTable = result.DataDictionary;
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        DataList roleTypes = rolePlayersTable.GetKeys();
        for(int i = 0; i <  rolePlayersTable.Count; i++)
        {
            string roleType = roleTypes[i].ToString();
            DataList names = rolePlayersTable[roleType].DataList;
            names.Remove(player.displayName);
        }
    }
}