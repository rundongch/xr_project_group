using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;

public class QueueManager : UdonSharpBehaviour
{
    [Header("对象池配置")]
    public NPCStateMachine[] npcPool;

    [Header("排队节点配置 (Node 0 是队首)")]
    public Transform[] queueNodes;

    [Header("生成时间间隔")]
    public float spawnInterval = 5f;

    private NPCStateMachine[] _currentQueue;
    private int _currentQueueSize = 0;
    private float _timer = 0f;

    void Start()
    {
        _currentQueue = new NPCStateMachine[queueNodes.Length];
    }

    void Update()
    {
        if (!Networking.IsOwner(gameObject)) return;

        if (_currentQueueSize < queueNodes.Length)
        {
            _timer += Time.deltaTime;
            if (_timer >= spawnInterval)
            {
                SpawnNpcToQueue();
                _timer = 0f;
            }
        }
    }

    private void SpawnNpcToQueue()
    {
        NPCStateMachine availableNpc = null;
        foreach (var npc in npcPool)
        {
            if (npc != null && !npc.IsSpawned)
            {
                availableNpc = npc;
                break;
            }
        }

        if (availableNpc == null) return;

        int tailIndex = _currentQueueSize;
        _currentQueue[tailIndex] = availableNpc;
        _currentQueueSize++;

        // 获取目标位置和朝向
        Vector3 spawnPos = queueNodes[tailIndex].position;
        Quaternion targetRot = queueNodes[tailIndex].rotation;

        // 【更新调用】：传入 targetRot
        availableNpc.SpawnAndMoveTo(spawnPos, spawnPos, targetRot, this);
        availableNpc.ForceIdleAnimationAfterRespawn();

        Debug.Log($"[QueueManager] 生成了新 NPC 加入队尾，当前排队人数: {_currentQueueSize}");
    }

    public void NotifyFrontNpcOrdered(NPCStateMachine orderedNpc)
    {
        if (_currentQueue[0] == orderedNpc)
        {
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ShiftQueueForward));
        }
    }

    public void ShiftQueueForward()
    {
        if (_currentQueueSize <= 0) return;

        _currentQueue[0] = null;
        _currentQueueSize--;

        for (int i = 0; i < queueNodes.Length - 1; i++)
        {
            _currentQueue[i] = _currentQueue[i + 1];

            if (_currentQueue[i] != null)
            {
                // 【更新调用】：将下一个节点的位置和朝向都发给 NPC
                _currentQueue[i].MoveToTarget(queueNodes[i].position, queueNodes[i].rotation);
            }
        }

        _currentQueue[queueNodes.Length - 1] = null;
    }
}