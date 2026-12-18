using UnityEditor;

namespace EmptyChair.EditorTools
{
    /// <summary>对除 Act1 外的场景也跑一遍 PlaySmokeTest（抓运行时报错）。</summary>
    public static class SmokeOthers
    {
        public static void RunAct2() => PlaySmokeTest.RunScene("Assets/Scenes/Act2_Level.unity");
        public static void RunBoss() => PlaySmokeTest.RunScene("Assets/Scenes/BossArena.unity");
        public static void RunBossFinal() => PlaySmokeTest.RunScene("Assets/Scenes/BossArena_Final.unity");
        public static void RunEndingA() => PlaySmokeTest.RunScene("Assets/Scenes/EndingA.unity");
        public static void RunEndingB() => PlaySmokeTest.RunScene("Assets/Scenes/EndingB.unity");
        public static void RunMenu() => PlaySmokeTest.RunScene("Assets/Scenes/MainMenu.unity");
    }
}
