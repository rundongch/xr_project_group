
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

public class EatFood : UdonSharpBehaviour
{
    public GameObject noticeManager;
    public GameObject scoreManager;
    public GameObject recipeManager;
    public GameObject roleManager;

    public GameObject[] foods;
    public float thres = 2.0f;

    private NoticeManager _noticeManager;
    private ScoreManager _scoreManager;
    private RecipeManager _recipeManager;
    private NPCStateMachine _npcStateMachine;
    private RoleManager _roleManager;

    private void Start()
    {
        _noticeManager = noticeManager.GetComponent<NoticeManager>();
        _scoreManager = scoreManager.GetComponent<ScoreManager>();
        _recipeManager = recipeManager.GetComponent<RecipeManager>();
        _roleManager = roleManager.GetComponent<RoleManager>();
        _npcStateMachine = GetComponent<NPCStateMachine>();
    }

    public override void Interact()
    {
        string playerName = Networking.LocalPlayer.displayName;
        string chefName = "";

        if (
            (NpcActionState)_npcStateMachine.GetStateInt() != NpcActionState.Seated ||
            !_roleManager.IsWaiter(playerName)
           )
            return;

        bool hasEaten = false;
        bool hasValidDish = false;
        int recipeId = _npcStateMachine.CurrentRecipeInt;

        foreach (var f in foods)
        {
            float dis = Vector3.Distance(f.transform.position, gameObject.transform.position);
            Food food = f.GetComponent<Food>();
            if (food.IsOwnerWaiter(playerName) && dis < thres)
            {
                hasValidDish = true;
                if (IsRightFood(food.GetFoodId(), recipeId))
                {
                    chefName = food.GetChef();
                    food.ConsumeFood();
                    food.ResetFood();
                    hasEaten = true;
                    VRCObjectSync sync = f.GetComponent<VRCObjectSync>();
                    sync.Respawn();
                    break;
                }
            }
        }

        if (hasEaten)
        {
            _npcStateMachine.CompleteMeal();
            _scoreManager.SyncPlayerScore(chefName, _recipeManager.GetRecipeScore((RecipeItemID)recipeId));
            _scoreManager.SyncPlayerScore(playerName, 30);
            _noticeManager.ShowNotice("The guest is satisfied with your food!");
        }
        else if(hasValidDish)
        {
            _noticeManager.ShowNotice("There is no correct food.");
        }
        else
        {
            _noticeManager.ShowNotice("There is no your food nearby.");
        }
    }

    private bool IsRightFood(int targetId, int sourceId)
    {
        if(targetId == -1 ||  sourceId == -1) return false;

        return sourceId == targetId;
    }
}
