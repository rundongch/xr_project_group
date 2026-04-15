
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class AppeaseGuest : UdonSharpBehaviour
{
    public GameObject scoreManager;
    public GameObject roleManager;

    private ScoreManager _scoreManager;
    private RoleManager _roleManager;
    private NPCStateMachine _npcStateMachine;
    void Start()
    {
        _scoreManager = scoreManager.GetComponent<ScoreManager>();
        _roleManager = roleManager.GetComponent<RoleManager>();
        _npcStateMachine = GetComponent<NPCStateMachine>();
    }

    public override void Interact()
    {
        string name = Networking.LocalPlayer.displayName;
        if (_roleManager.IsReceptor(name) && _npcStateMachine.IsInteractable())
            _scoreManager.SyncPlayerScore(name, 1);
    }
}
