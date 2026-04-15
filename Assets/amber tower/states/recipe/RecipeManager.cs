using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

// =========================================================================
// 1. 扁平化的菜品 ID 枚举（全局唯一凭证）
// =========================================================================
public enum RecipeItemID
{
    Takoyaki,           // 1: 章鱼烧
    Tea,                // 2: 玫瑰拼配茶

    Count
}

/// <summary>
/// 餐厅菜单数据管理器 (类似游戏里的数据库)
/// 建议将此脚本挂载在场景中一个名为 "GameManager" 或 "RecipeManager" 的空物体上。
/// </summary>
public class RecipeManager : UdonSharpBehaviour
{
    // =========================================================================
    // 2. 数据存储区：使用平行数组来存储属性。
    // 这两个数组的长度和顺序，必须与上面的 RecipeItemID 严格一一对应！
    // =========================================================================

    [Header("菜品名称清单 (需与枚举顺序一致)")]
    public string[] recipeNames;

    [Header("菜品分数清单 (需与枚举顺序一致)")]
    public int[] recipeScores;

    void Start()
    {
        // 【核心修复】：抛弃 System.Enum.GetValues(typeof(...))，直接强转 Count 枚举
        int enumCount = (int)RecipeItemID.Count;

        if (recipeNames.Length != enumCount || recipeScores.Length != enumCount)
        {
            Debug.LogError($"[RecipeManager] 严重错误：菜单数组的长度不匹配！应该是 {enumCount}，但你填了 {recipeNames.Length}！请检查 Unity Inspector 面板！");
        }
    }

    // =========================================================================
    // 3. 对外提供的查询接口 (API)
    // 供 NPC状态机 或 结算机器 调用的方法
    // =========================================================================

    /// <summary>
    /// 根据菜品 ID 获取它的名称
    /// </summary>
    public string GetRecipeName(RecipeItemID itemID)
    {
        int index = (int)itemID;
        // 增加额外的防呆保护，防止传入 Count 或者超出范围的非法值
        if (index >= 0 && index < recipeNames.Length && itemID != RecipeItemID.Count)
        {
            return recipeNames[index];
        }
        return "未知菜品";
    }

    /// <summary>
    /// 根据菜品 ID 获取它对应的分数
    /// </summary>
    public int GetRecipeScore(RecipeItemID itemID)
    {
        int index = (int)itemID;
        if (index >= 0 && index < recipeScores.Length && itemID != RecipeItemID.Count)
        {
            return recipeScores[index];
        }
        return 0; // 未知菜品给 0 分
    }
}