
using BestHTTP.SecureProtocol.Org.BouncyCastle.Asn1.BC;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDKBase;
using VRC.SDKBase.Midi;
using VRC.Udon;

public class HandStuffRecorder : UdonSharpBehaviour
{
    [UdonSynced]
    private string playerToFoodString;

    private DataDictionary playerToFood;
    void Start()
    {
        playerToFood = new DataDictionary();
    }

    public void AssignFoodToPlayer(string foodType, string playerName)
    {
        playerToFood[playerName] = foodType;
        SendData();
    }

    public void RemoveFoodFromPlayer(string playerName)
    {
        playerToFood.Remove(playerName);
        SendData();
    }

    public bool isWithFood(string playerName)
    {
        return playerToFood.ContainsKey(playerName);
    }

    public string GetFoodType(string playerName)
    {
        if(!isWithFood(playerName)) return "";

        return playerToFood[playerName].ToString();
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        playerToFood.Remove(player.displayName);
        SendData();
    }

    private void SendData()
    {
        VRCJson.TrySerializeToJson(playerToFood, JsonExportType.Minify, out DataToken result);
        playerToFoodString = result.ToString();
        RequestSerialization();
    }

    private void UpdateData()
    {
        VRCJson.TryDeserializeFromJson(playerToFoodString, out DataToken result);
        playerToFood = result.DataDictionary;
    }

    public override void OnDeserialization()
    {
        UpdateData();
    }
}
