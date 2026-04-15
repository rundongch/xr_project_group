using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using TMPro; // 必须引入 UI 命名空间

/// <summary>
/// 全局订单管理中心与厨房看板 UI 控制器
/// </summary>
public class OrderManager : UdonSharpBehaviour
{
    [Header("最大同时处理订单数 (防止数组越界)")]
    public int maxOrders = 10;

    [Header("依赖项")]
    public RecipeManager recipeManager; // 需要借助它把菜品 ID 翻译成名字

    [Header("看板 UI 文本槽位 (把做好的 10 个 Text 拖进来)")]
    public TextMeshProUGUI[] boardSlots;

    // 使用数组模拟 Map：存储当前正在等待的 NPC 引用
    private NPCStateMachine[] _activeOrders;

    void Start()
    {
        _activeOrders = new NPCStateMachine[maxOrders];
        RefreshBoardUI(); // 游戏刚开始时清空看板
    }

    /// <summary>
    /// NPC 呼叫此方法将自己加入订单池
    /// </summary>
    public void AddOrder(NPCStateMachine npc)
    {
        for (int i = 0; i < maxOrders; i++)
        {
            if (_activeOrders[i] == null)
            {
                _activeOrders[i] = npc;
                RefreshBoardUI(); // 订单增加，刷新看板
                return;
            }
        }
    }

    /// <summary>
    /// NPC 离开或菜品送达时，呼叫此方法将自己从订单池中抹除
    /// </summary>
    public void RemoveOrder(NPCStateMachine npc)
    {
        for (int i = 0; i < maxOrders; i++)
        {
            if (_activeOrders[i] == npc)
            {
                _activeOrders[i] = null;
                RefreshBoardUI(); // 订单完成，刷新看板
                return;
            }
        }
    }

    /// <summary>
    /// 核心逻辑：遍历订单数组，将数据映射到 UI 槽位上
    /// </summary>
    private void RefreshBoardUI()
    {
        for (int i = 0; i < maxOrders; i++)
        {
            // 防呆检查：如果 UI 没绑好，跳过避免报错
            if (boardSlots == null || i >= boardSlots.Length || boardSlots[i] == null) continue;

            NPCStateMachine npc = _activeOrders[i];

            if (npc != null)
            {
                // 获取 NPC 的 GameObject 名字作为点菜人名字（例如 "npc_01"）
                string customerName = npc.gameObject.name;

                // 【核心修正】：直接访问早已暴露的 public tableNode 属性
                string seat = npc.tableNode != null ? npc.tableNode.gameObject.name : "Unknown Seat";

                // 获取菜品名
                string recipe = "Unknown";
                if (recipeManager != null && npc.CurrentRecipeInt >= 0)
                {
                    recipe = recipeManager.GetRecipeName((RecipeItemID)npc.CurrentRecipeInt);
                }

                // 拼装要展示的字符串
                boardSlots[i].text = $"[{seat}] {customerName} - {recipe}";
                boardSlots[i].color = Color.white; // 有订单时显示白色
            }
            else
            {
                // 如果这个槽位是空的
                boardSlots[i].text = "--- Empty Seat ---";
                boardSlots[i].color = Color.gray; // 空闲时显示灰色
            }
        }
    }
}