using UnityEditor;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    public static class SaveTools
    {
        [MenuItem("Theater/98. Clear Save (清空存档)", false, 98)]
        public static void Clear()
        {
            GameState.ClearAll();
            Debug.Log("[Save] 已清空。已拾取物品：" + GameState.Dump());
        }

        [MenuItem("Theater/97. Show Save (查看存档)", false, 97)]
        public static void Show()
        {
            Debug.Log("[Save] 已拾取物品：" + GameState.Dump());
        }
    }
}
