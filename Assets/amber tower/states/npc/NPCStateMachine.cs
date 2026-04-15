using UdonSharp;
using UnityEngine;
using UnityEngine.AI;
using VRC.SDKBase;
using VRC.Udon;
using TMPro;

public enum NpcActionState { Idle, Ordering, Seated, Leaving }
public enum NpcEmotionState { Normal, Nervous, Angry, Satisfied }

public class NPCStateMachine : UdonSharpBehaviour
{
    [Header("全局系统依赖")]
    public OrderManager orderManager;
    public RecipeManager recipeManager;
    public RoleManager roleManager;

    [Header("动画配置")]
    public Animator animator;
    public float moveThreshold = 0.03f;

    [Header("队列与移动配置")]
    public float walkSpeed = 2f;

    [Header("就餐座位配置")]
    public Transform tableNode;

    [Header("隐藏停车点（必须在 NavMesh 上，留空则传送到地下）")]
    public Transform hiddenParkingPoint;

    [Header("UI 状态栏配置")]
    public GameObject statusCanvas;
    public TextMeshProUGUI textState;
    public TextMeshProUGUI textEmotion;
    public TextMeshProUGUI textRecipe;

    [Header("NavMesh 设置")]
    public bool useNavMesh = true;
    public float navSampleDistance = 2f;
    public float reachThreshold = 0.02f;

    [Header("Agent 精细参数")]
    public float agentRadius = 0.25f;
    public float agentStoppingDistance = 0.0f;
    public float agentAcceleration = 8f;
    public float finalSnapDistance = 0.2f;
    public float finalSnapMoveSpeed = 3.5f;
    public float finalSnapRotateSpeed = 10f;

    [Header("碰撞控制")]
    public bool disablePhysicalCollisions = true;

    [UdonSynced] private int _actionStateInt = (int)NpcActionState.Idle;
    [UdonSynced] private int _emotionStateInt = (int)NpcEmotionState.Normal;
    [UdonSynced] private int _currentRecipeInt = -1;
    [UdonSynced] private Vector3 _targetPosition;
    [UdonSynced] private Quaternion _targetRotation;
    [UdonSynced] private bool _isSpawned = false;

    public int CurrentRecipeInt => _currentRecipeInt;

    private int _prevActionState = -1;
    private int _prevEmotionState = -1;
    private int _prevRecipeInt = -1;
    private bool _prevIsSpawned = false;

    private float _waitStartTime = 0f;
    private bool _isWaitingTimerActive = false;
    private bool _isWalkingToTableOwner = false;
    private QueueManager _queueManager;

    private NavMeshAgent _agent;
    private Collider[] _allColliders;
    private Vector3 _lastPosition;

    private const float NERVOUS_THRESHOLD = 5f;
    private const float ANGRY_THRESHOLD = 10f;
    private const float LEAVE_THRESHOLD = 15f;

    void Start()
    {
        _agent = GetComponent<NavMeshAgent>();
        _allColliders = GetComponentsInChildren<Collider>(true);

        if (animator == null)
            animator = GetComponent<Animator>();

        SetupAgent();
        SetupColliders();

        if (Networking.IsOwner(gameObject))
        {
            _targetPosition = transform.position;
            _targetRotation = transform.rotation;
            _isSpawned = false;
            _currentRecipeInt = -1;
            RequestSerialization();
        }

        if (statusCanvas != null)
            statusCanvas.SetActive(false);

        HideNPCOffscreenImmediate();

        _lastPosition = transform.position;

        ForceIdleAnimation();
        RefreshStatusUI();

        _prevActionState = _actionStateInt;
        _prevEmotionState = _emotionStateInt;
        _prevRecipeInt = _currentRecipeInt;
        _prevIsSpawned = _isSpawned;
    }

    public override void OnDeserialization()
    {
        if (_isSpawned != _prevIsSpawned)
        {
            _prevIsSpawned = _isSpawned;

            if (_isSpawned)
            {
                if (statusCanvas != null) statusCanvas.SetActive(true);
                RefreshStatusUI();
                SyncAgentToTransform();
                StartMoveToTarget();
            }
            else
            {
                HideNPCOffscreen();
            }
        }

        if (_actionStateInt != _prevActionState)
        {
            NpcActionState oldState = (NpcActionState)_prevActionState;
            NpcActionState newState = (NpcActionState)_actionStateInt;
            OnActionStateChangedLocally(oldState, newState);
            _prevActionState = _actionStateInt;
        }

        if (_emotionStateInt != _prevEmotionState)
        {
            UpdateEmotionUI((NpcEmotionState)_emotionStateInt);
            _prevEmotionState = _emotionStateInt;
        }

        if (_currentRecipeInt != _prevRecipeInt)
        {
            UpdateRecipeUI(_currentRecipeInt);
            _prevRecipeInt = _currentRecipeInt;
        }

        if (_isSpawned)
        {
            StartMoveToTarget();
        }

        if (_isSpawned)
        {
            UpdateAnimationByStateAndMovement();
        }
    }

    public void CompleteMeal()
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null) return;

        Networking.SetOwner(localPlayer, gameObject);

        _isWaitingTimerActive = false;
        ChangeState(NpcActionState.Leaving, NpcEmotionState.Satisfied);
    }

    void Update()
    {
        // 核心修复1：未生成时直接截断循环，防止动画被帧覆盖
        if (!_isSpawned)
        {
            return;
        }

        if (CanUseNavMeshMovement())
        {
            _agent.speed = walkSpeed;
        }
        else
        {
            MoveWithoutNavMesh();
        }

        TryEnterSeatedState();

        bool isMoving = IsMoving();

        if (isMoving)
        {
            if (_actionStateInt == (int)NpcActionState.Idle)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    _targetRotation,
                    Time.deltaTime * 8f
                );
            }
            else
            {
                Vector3 dir = GetCurrentMoveDirection();
                dir.y = 0f;

                if (dir.sqrMagnitude > 0.0001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 180f, 0f);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        lookRot,
                        Time.deltaTime * 5f
                    );
                }
            }
        }
        else
        {
            if (ShouldDoFinalSnap())
            {
                DoFinalSnap();
            }
            else
            {
                if (Quaternion.Angle(transform.rotation, _targetRotation) > 1f)
                {
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        _targetRotation,
                        Time.deltaTime * 8f
                    );
                }
            }
        }

        UpdateStatusCanvasFacing();

        if (Networking.IsOwner(gameObject) && _isWaitingTimerActive)
        {
            float waitDuration = Time.timeSinceLevelLoad - _waitStartTime;

            if (waitDuration >= LEAVE_THRESHOLD)
            {
                _isWaitingTimerActive = false;
                ChangeState(NpcActionState.Leaving, NpcEmotionState.Angry);
            }
            else if (waitDuration >= ANGRY_THRESHOLD &&
                     _emotionStateInt != (int)NpcEmotionState.Angry)
            {
                ChangeState((NpcActionState)_actionStateInt, NpcEmotionState.Angry);
            }
            else if (waitDuration >= NERVOUS_THRESHOLD &&
                     _emotionStateInt != (int)NpcEmotionState.Nervous)
            {
                ChangeState((NpcActionState)_actionStateInt, NpcEmotionState.Nervous);
            }
        }

        UpdateAnimationByStateAndMovement();
    }

    private void OnActionStateChangedLocally(NpcActionState oldState, NpcActionState newState)
    {
        UpdateStateUI(newState);

        if (newState == NpcActionState.Seated)
        {
            SetSitting(true);

            if (orderManager != null && _currentRecipeInt != -1)
            {
                orderManager.AddOrder(this);
            }
        }
        else
        {
            SetSitting(false);
        }

        if (newState == NpcActionState.Leaving)
        {
            SetSitting(false);
            ForceIdleAnimation();

            if (orderManager != null)
            {
                orderManager.RemoveOrder(this);
            }

            SendCustomEventDelayedSeconds(nameof(ExecuteLeaveDespawn), 2f);
        }
    }

    private void UpdateStateUI(NpcActionState state)
    {
        if (textState == null) return;

        switch (state)
        {
            case NpcActionState.Idle:
                textState.text = "State: Queuing";
                break;
            case NpcActionState.Ordering:
                textState.text = "State: Ordering";
                break;
            case NpcActionState.Seated:
                textState.text = "State: Seated";
                break;
            case NpcActionState.Leaving:
                textState.text = "State: Leaving";
                break;
        }
    }

    private void UpdateEmotionUI(NpcEmotionState emotion)
    {
        if (textEmotion == null) return;

        switch (emotion)
        {
            case NpcEmotionState.Normal:
                textEmotion.text = "Emotion: Calm :)";
                textEmotion.color = Color.white;
                break;
            case NpcEmotionState.Nervous:
                textEmotion.text = "Emotion: Nervous :/";
                textEmotion.color = Color.yellow;
                break;
            case NpcEmotionState.Angry:
                textEmotion.text = "Emotion: Angry >:(";
                textEmotion.color = Color.red;
                break;
            case NpcEmotionState.Satisfied:
                textEmotion.text = "Emotion: Satisfied ^_^";
                textEmotion.color = Color.green;
                break;
        }
    }

    private void UpdateRecipeUI(int recipeId)
    {
        if (textRecipe == null) return;

        if (recipeId >= 0 && recipeManager != null)
        {
            string recipeName = recipeManager.GetRecipeName((RecipeItemID)recipeId);
            textRecipe.text = "Order: " + recipeName;
        }
        else
        {
            textRecipe.text = "Order: (Thinking...)";
        }
    }

    private void RefreshStatusUI()
    {
        UpdateStateUI((NpcActionState)_actionStateInt);
        UpdateEmotionUI((NpcEmotionState)_emotionStateInt);
        UpdateRecipeUI(_currentRecipeInt);
    }

    private void UpdateAnimationByStateAndMovement()
    {
        if (animator == null) return;

        bool isMoving = DetectActualMovement();
        bool isSitting = ((NpcActionState)_actionStateInt == NpcActionState.Seated);

        animator.SetBool("isSitting", isSitting);

        if (isSitting)
        {
            animator.SetBool("isWalking", false);
        }
        else
        {
            animator.SetBool("isWalking", isMoving);
        }
    }

    private bool DetectActualMovement()
    {
        bool isMoving = false;

        if (CanUseNavMeshMovement())
        {
            isMoving = !_agent.isStopped &&
                       (_agent.pathPending ||
                        _agent.velocity.sqrMagnitude > moveThreshold * moveThreshold ||
                        _agent.remainingDistance > Mathf.Max(_agent.stoppingDistance, reachThreshold));
        }
        else
        {
            Vector3 delta = transform.position - _lastPosition;
            isMoving = delta.sqrMagnitude > moveThreshold * moveThreshold;
        }

        _lastPosition = transform.position;
        return isMoving;
    }

    public void SetSitting(bool value)
    {
        if (animator == null) return;

        animator.SetBool("isSitting", value);

        if (value)
        {
            animator.SetBool("isWalking", false);
        }
    }

    public void ForceIdleAnimation()
    {
        if (animator == null) return;

        animator.SetBool("isWalking", false);
        animator.SetBool("isSitting", false);
    }

    public void ForceIdleAnimationAfterRespawn()
    {
        if (animator == null) return;
        animator.Play("Idle", 0, 0f);
    }

    public override void Interact()
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null) return;

        string playerName = localPlayer.displayName;

        if (roleManager != null && !roleManager.IsReceptor(playerName))
            return;

        Networking.SetOwner(localPlayer, gameObject);

        NpcActionState currentState = (NpcActionState)_actionStateInt;

        if (currentState == NpcActionState.Seated)
        {
            _emotionStateInt = (int)NpcEmotionState.Normal;
            _waitStartTime = Time.timeSinceLevelLoad;
            _isWaitingTimerActive = true;

            RequestSerialization();
            OnDeserialization();
            return;
        }

        ChangeState(NpcActionState.Ordering, NpcEmotionState.Normal);
        _isWaitingTimerActive = false;

        if ((NpcActionState)_actionStateInt == NpcActionState.Ordering)
            _currentRecipeInt = Random.Range(0, (int)RecipeItemID.Count);

        if (_queueManager != null)
        {
            _queueManager.NotifyFrontNpcOrdered(this);
            _queueManager = null;
        }

        if (tableNode != null)
        {
            Vector3 targetPos = tableNode.position;
            Vector3 validTarget;
            if (TryGetValidNavMeshPosition(targetPos, out validTarget))
            {
                _targetPosition = validTarget;
            }
            else
            {
                _targetPosition = targetPos;
            }

            _targetRotation = tableNode.rotation * Quaternion.Euler(0f, 180f, 0f);
            _isWalkingToTableOwner = true;

            SetSitting(false);
            StartMoveToTarget();
        }

        RequestSerialization();
        OnDeserialization();
    }

    private void ChangeState(NpcActionState action, NpcEmotionState emotion)
    {
        _actionStateInt = (int)action;
        _emotionStateInt = (int)emotion;

        RequestSerialization();
        OnDeserialization();
    }

    public bool IsSpawned => _prevIsSpawned;

    public void SpawnAndMoveTo(Vector3 startPos, Vector3 targetPos, Quaternion targetRot, QueueManager manager)
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null) return;

        Networking.SetOwner(localPlayer, gameObject);

        //activate agent again if it was disabled for hiding
        if (_agent != null && !_agent.enabled)
        {
            _agent.enabled = true;
        }

        if (animator != null)
        {
            animator.SetBool("isSitting", false);
            animator.SetBool("isWalking", false);
        }

        Vector3 validStart;
        Vector3 validTarget;

        bool hasValidStart = TryGetValidNavMeshPosition(startPos, out validStart);
        bool hasValidTarget = TryGetValidNavMeshPosition(targetPos, out validTarget);

        if (!hasValidStart) validStart = startPos;
        if (!hasValidTarget) validTarget = targetPos;

        SetSitting(false);
        ForceIdleAnimation();

        MoveAgentOrTransformTo(validStart);
        _lastPosition = transform.position;

        _targetPosition = validTarget;
        _targetRotation = targetRot;
        _queueManager = manager;
        _isSpawned = true;
        _isWaitingTimerActive = false;
        _isWalkingToTableOwner = false;

        if (statusCanvas != null)
        {
            statusCanvas.SetActive(true);
            RefreshStatusUI();
        }

        ChangeState(NpcActionState.Idle, NpcEmotionState.Normal);
        StartMoveToTarget();
    }

    public void MoveToTarget(Vector3 newTargetPos, Quaternion newTargetRot)
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null) return;

        Networking.SetOwner(localPlayer, gameObject);

        Vector3 validTarget;
        if (TryGetValidNavMeshPosition(newTargetPos, out validTarget))
        {
            _targetPosition = validTarget;
        }
        else
        {
            _targetPosition = newTargetPos;
        }

        _targetRotation = newTargetRot;

        SetSitting(false);
        StartMoveToTarget();
        RequestSerialization();
        OnDeserialization();
    }

    public void ExecuteLeaveDespawn()
    {
        if (Networking.IsOwner(gameObject))
        {
            _isSpawned = false;
            RequestSerialization();
            OnDeserialization();
        }
    }


    private void HideNPCOffscreenImmediate()
    {
        PerformHideLogic();
    }


    private void HideNPCOffscreen()
    {
        PerformHideLogic();
    }

    private void PerformHideLogic()
    {
        _isWaitingTimerActive = false;
        _isWalkingToTableOwner = false;
        _currentRecipeInt = -1;

        if (_agent != null && _agent.enabled)
        {
            _agent.isStopped = true;
            _agent.enabled = false;
        }

        if (hiddenParkingPoint != null)
        {
            transform.position = hiddenParkingPoint.position;
            transform.rotation = hiddenParkingPoint.rotation;
            _targetRotation = hiddenParkingPoint.rotation;
        }
        else
        {
            transform.position = new Vector3(0, -1000, 0);
        }

        _targetPosition = transform.position;
        _lastPosition = transform.position;

        if (statusCanvas != null)
            statusCanvas.SetActive(false);

        _actionStateInt = (int)NpcActionState.Idle;
        SetSitting(false);
        ForceIdleAnimation();
    }

    public void SetState(NpcActionState action, NpcEmotionState emotion)
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null) return;

        Networking.SetOwner(localPlayer, gameObject);
        ChangeState(action, emotion);
    }

    private void SetupAgent()
    {
        if (_agent == null) return;

        _agent.speed = walkSpeed;
        _agent.angularSpeed = 120f;
        _agent.stoppingDistance = Mathf.Max(0f, agentStoppingDistance);
        _agent.acceleration = Mathf.Max(0.1f, agentAcceleration);
        _agent.updateRotation = false;
        _agent.updateUpAxis = true;
        _agent.isStopped = true;

        if (agentRadius > 0f)
        {
            _agent.radius = agentRadius;
        }

        _agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        _agent.avoidancePriority = Random.Range(20, 80);
    }

    private void SetupColliders()
    {
        if (!disablePhysicalCollisions || _allColliders == null) return;

        int count = _allColliders.Length;
        for (int i = 0; i < count; i++)
        {
            Collider c = _allColliders[i];
            if (c != null)
            {
                c.isTrigger = true;
            }
        }
    }

    private void StartMoveToTarget()
    {
        if (!_isSpawned) return;

        Vector3 validTarget;
        bool hasValidTarget = TryGetValidNavMeshPosition(_targetPosition, out validTarget);
        if (hasValidTarget)
        {
            _targetPosition = validTarget;
        }

        if (_agent != null && useNavMesh && _agent.enabled)
        {
            if (!EnsureAgentOnNavMeshNear(transform.position))
            {
                return;
            }

            if (!hasValidTarget)
            {
                _agent.isStopped = true;
                return;
            }

            _agent.isStopped = false;
            _agent.SetDestination(validTarget);
        }
    }

    private bool TryGetValidNavMeshPosition(Vector3 rawPos, out Vector3 result)
    {
        result = rawPos;

        if (!useNavMesh)
        {
            return true;
        }

        NavMeshHit hit;
        if (NavMesh.SamplePosition(rawPos, out hit, navSampleDistance, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }

        return false;
    }

    private void SyncAgentToTransform()
    {
        if (_agent == null || !useNavMesh || !_agent.enabled) return;
        EnsureAgentOnNavMeshNear(transform.position);
    }

    private bool EnsureAgentOnNavMeshNear(Vector3 aroundPos)
    {
        if (_agent == null || !useNavMesh || !_agent.enabled) return false;
        if (_agent.isOnNavMesh) return true;

        Vector3 validPos;
        if (TryGetValidNavMeshPosition(aroundPos, out validPos))
        {
            bool warped = _agent.Warp(validPos);
            if (warped)
            {
                transform.position = validPos;
                return true;
            }
        }

        return false;
    }

    private void MoveAgentOrTransformTo(Vector3 desiredPos)
    {
        Vector3 targetPos = desiredPos;
        Vector3 sampledPos;

        if (TryGetValidNavMeshPosition(desiredPos, out sampledPos))
        {
            targetPos = sampledPos;
        }

        if (_agent != null && useNavMesh && _agent.enabled)
        {
            _agent.isStopped = true;

            bool warped = false;
            if (TryGetValidNavMeshPosition(targetPos, out sampledPos))
            {
                warped = _agent.Warp(sampledPos);
                if (warped)
                {
                    transform.position = sampledPos;
                    return;
                }

                targetPos = sampledPos;
            }
        }

        transform.position = targetPos;
    }

    private bool CanUseNavMeshMovement()
    {
        return _agent != null && useNavMesh && _agent.enabled && _agent.isOnNavMesh;
    }

    private bool IsMoving()
    {
        if (CanUseNavMeshMovement())
        {
            if (_agent.pathPending) return true;
            if (_agent.remainingDistance > Mathf.Max(_agent.stoppingDistance, reachThreshold)) return true;
            if (_agent.velocity.sqrMagnitude > 0.001f) return true;
            return false;
        }

        return Vector3.Distance(transform.position, _targetPosition) > reachThreshold;
    }

    private void MoveWithoutNavMesh()
    {
        Vector3 newPos = Vector3.MoveTowards(
            transform.position,
            _targetPosition,
            walkSpeed * Time.deltaTime
        );

        transform.position = newPos;
    }

    private Vector3 GetCurrentMoveDirection()
    {
        if (CanUseNavMeshMovement())
        {
            Vector3 vel = _agent.velocity;
            if (vel.sqrMagnitude > 0.0001f)
                return vel.normalized;
        }

        Vector3 dir = _targetPosition - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            return Vector3.forward;

        return dir.normalized;
    }

    private bool ShouldDoFinalSnap()
    {
        float dist = Vector3.Distance(transform.position, _targetPosition);
        return dist <= finalSnapDistance && dist > 0.01f;
    }

    private void DoFinalSnap()
    {
        if (_agent != null && _agent.enabled)
        {
            _agent.isStopped = true;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            _targetPosition,
            finalSnapMoveSpeed * Time.deltaTime
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            _targetRotation,
            finalSnapRotateSpeed * Time.deltaTime
        );
    }

    private void UpdateStatusCanvasFacing()
    {
        if (statusCanvas == null || !statusCanvas.activeSelf) return;

        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null) return;

        Vector3 playerHeadPos = localPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Vector3 lookDir = statusCanvas.transform.position - playerHeadPos;
        lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.0001f)
        {
            statusCanvas.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
        }
    }

    private void TryEnterSeatedState()
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (!_isSpawned) return;
        if (!_isWalkingToTableOwner) return;

        bool arrived = false;

        float distToTarget = Vector3.Distance(transform.position, _targetPosition);
        if (distToTarget <= Mathf.Max(finalSnapDistance, 0.25f))
        {
            arrived = true;
        }

        if (!arrived && CanUseNavMeshMovement() && !_agent.pathPending)
        {
            if (_agent.remainingDistance <= Mathf.Max(_agent.stoppingDistance, 0.08f))
            {
                arrived = true;
            }
        }

        if (!arrived) return;

        _isWalkingToTableOwner = false;

        if (_agent != null && _agent.enabled)
        {
            _agent.isStopped = true;
        }

        MoveAgentOrTransformTo(_targetPosition);
        transform.rotation = _targetRotation;

        ChangeState(NpcActionState.Seated, NpcEmotionState.Normal);
        SetSitting(true);

        _waitStartTime = Time.timeSinceLevelLoad;
        _isWaitingTimerActive = true;
    }

    public int GetStateInt()
    {
        return _actionStateInt;
    }

    public bool IsInteractable()
    {
        NpcActionState state = (NpcActionState)_actionStateInt;

        return state == NpcActionState.Idle ||
               state == NpcActionState.Seated;
    }
}