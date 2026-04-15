
using Newtonsoft.Json.Converters;
using System.ComponentModel;
using System.Drawing;
using UdonSharp;
using UnityEngine;
using UnityEngine.InputSystem;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

public class Food : UdonSharpBehaviour
{
    public string foodType = "";
    public GameObject roleManager;
    public GameObject noticeManager;
    public GameObject scoreManager;

    [UdonSynced]
    private string _waiter = "NULL";
    [UdonSynced]
    private string _chef = "NULL";
    [UdonSynced]
    private bool _done = false;
    [UdonSynced]
    private int _respawnVersion = 0;

    private int _lastAppliedSpawnVersion = 0;

    private RoleManager _roleManager;
    private NoticeManager _noticeManager;
    private ScoreManager _scoreManager;
    private VRCPickup _pickup;

    void Start()
    {
        _roleManager = roleManager.GetComponent<RoleManager>();
        _noticeManager = noticeManager.GetComponent<NoticeManager>();
        _scoreManager = scoreManager.GetComponent<ScoreManager>();
        _pickup = GetComponent<VRCPickup>();
    }

    public int GetFoodId()
    {
        if (foodType == "Takoyaki")
            return (int)RecipeItemID.Takoyaki;
        else if (foodType == "Tea")
            return (int)RecipeItemID.Tea;
        else
            return -1;
    }

    public void ClearWaiter()
    {
        _waiter = "NULL";
    }

    public bool HasWaiter()
    {
        return _waiter != "NULL";
    }

    public string GetWaiter()
    {
        return _waiter;
    }

    public bool IsOwnerWaiter(string name)
    {
        return name == _waiter;
    }

    public void ClearChef()
    {
        _chef = "NULL";
    }

    public string GetChef()
    {
        return _chef;
    }

    private bool HasChef()
    {
        return _chef != "NULL";
    }

    public override void OnPickup()
    {
        string name = Networking.LocalPlayer.displayName;

        if(_roleManager.IsChef(name))
            SetChef(name);
        else if (_roleManager.IsWaiter(name))
        {
            bool alreadyDone = CheckFoodDone();
            if (IsDone())
            {
                if (!alreadyDone)
                    _scoreManager.SyncPlayerScore(_chef, 5);

                if(HasChef())
                    SetOwnerWaiter(name);
                else
                {
                    _pickup.Drop();
                    _noticeManager.ShowNotice("A food must be done by a chef");
                }
            }
            else
            {
                _pickup.Drop();
                _noticeManager.ShowNotice("The food is not done");
            }
        }
        else
        {
            _pickup.Drop();
        }
    }

    public bool IsDone()
    {
        return _done;
    }

    public void ConsumeFood()
    {
        _respawnVersion = _respawnVersion + 1;
        _done = false;
        _waiter = "NULL";
        _chef = "NULL";
    }

    public void ResetFood()
    {
        if (foodType == "Takoyaki")
            ResetTakoyaki();
        else if (foodType == "Tea")
            ResetTea();
    }

    public override void OnDeserialization()
    {
        if (_lastAppliedSpawnVersion != _respawnVersion)
        {
            _lastAppliedSpawnVersion = _respawnVersion;
            ResetFood();
        }
    }

    private void ResetTakoyaki()
    {
        Transform plate = gameObject.GetComponent<Transform>();
        for (int i = 0; i < plate.childCount; i++)
        {
            GameObject slot = plate.GetChild(i).gameObject;
            slot.SetActive(false);
            slot.SetActive(true);
        }
    }

    private void ResetTea()
    {
        gameObject.SetActive(false);
        gameObject.SetActive(true);
    }

    private bool CheckFoodDone()
    {
        if (foodType == "Takoyaki")
            return CheckTakoyakiDone();
        else if (foodType == "Tea")
            return CheckTeaDone();
        else return false;
    }

    private bool CheckTeaDone()
    {
        if(foodType != "Tea") return false;

        bool alreadyDone = _done;

        Transform cup = GetComponent<Transform>();
        int count = 0;
        for (int i = 0; i < cup.childCount; i++)
        {
            GameObject slot = cup.GetChild(i).gameObject;
            if (slot.name.Contains("Surface") && slot.activeSelf)
                count++;
        }

        _done = count == 1;
        return alreadyDone;
    }


    private bool CheckTakoyakiDone()
    {
        if (foodType != "Takoyaki") return false;

        bool alreadyDone = _done;

        Transform plate = GetComponent<Transform>();
        int count = 0;
        for (int i = 0; i < plate.childCount; i++)
        {
            Transform slot = plate.GetChild(i);
            for(int j = 0; j < slot.childCount; j++)
            {
                GameObject food = slot.GetChild(j).gameObject;
                if (food.name.Contains("Sauce") && food.activeSelf)
                    count++;
            }
        }

        _done = count == 6;
        return alreadyDone;
    }

    private void SetOwnerWaiter(string newOwner)
    {
        _waiter = newOwner;
        RequestSerialization();
    }

    private void SetChef(string name)
    {
        _chef = name;
        RequestSerialization();
    }
}
