using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;
using UnityEngine.Video;

namespace EmptyChair.EditorTools
{
    /// <summary>结局场景构建：EndingA（摄影棚，老人 + 摄影机）/ EndingB（封面舞台，椅子）。</summary>
    public static class EndingBuilder
    {
        const float GROUND_Y = 2.70f;
        const string EndingA = "Assets/Scenes/EndingA.unity";
        const string EndingB = "Assets/Scenes/EndingB.unity";

        [MenuItem("Theater/16. Build Ending A (Studio)", false, 16)]
        public static void BuildA() { BuildEndingA(); }

        [MenuItem("Theater/17. Build Ending B (Chair)", false, 17)]
        public static void BuildB() { BuildEndingB(); }

        // ---------------- 通用 ----------------
        static Camera NewCamera(float y, Color bg)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.transform.position = new Vector3(0f, y, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        static void AddGround(string name, float x0, float x1)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, GROUND_Y - 0.5f, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(x1 - x0, 1f);
        }

        static void AddBgm(string clipPath)
        {
            var go = new GameObject("Bgm");
            var b = go.AddComponent<BgmPlayer>();
            b.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            b.volume = 0.9f;
        }

        static void SaveAdd(string path)
        {
            var scene = EditorSceneManager.GetActiveScene();
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, path);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path))
            {
                list.Add(new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        static GameObject AddSprite(string name, Transform parent, Vector3 pos, string spritePath, float targetHeight, int order)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp == null) { Debug.LogWarning("[Ending] 缺贴图：" + spritePath); return null; }
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y + targetHeight * 0.5f, pos.z);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            float h = sp.bounds.size.y;
            float k = targetHeight / Mathf.Max(0.01f, h);
            go.transform.localScale = new Vector3(k, k, 1f);
            return go;
        }

        // ---------------- EndingA：摄影棚 ----------------
        public static void BuildEndingA()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            NewCamera(5.4f, new Color(0.03f, 0.03f, 0.035f));
            AddGround("Ground", -20f, 40f);
            AddBgm("Assets/Audio/bgm_end.wav");

            // 背景（美术出图后放这里）
            string bgPath = "Assets/Art/Ending/ending_studio.png";
            var bgSp = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
            if (bgSp != null)
            {
                var bg = new GameObject("BG_Studio");
                var sr = bg.AddComponent<SpriteRenderer>();
                sr.sprite = bgSp;
                sr.sortingOrder = 0;
                float w = bgSp.bounds.size.x;
                float k = 33.6f / Mathf.Max(0.01f, w);
                bg.transform.localScale = new Vector3(k, k, 1f);
                // 让背景的地面线落在 GROUND_Y 上（floorFrac 0.20 估）
                float h = bgSp.bounds.size.y * k;
                float bottom = GROUND_Y - h * 0.24f;
                bg.transform.position = new Vector3(0f, bottom + h * 0.5f, 0f);
            }
            else
            {
                Debug.LogWarning("[Ending] ending_studio.png 未出图，先用纯色背景");
            }

            // 玩家
            var player = Act1LevelBuilder.BuildPlayer(new Vector3(-6f, GROUND_Y, 0f));

            // 老人 NPC
            var npc = AddSprite("NPC_Keeper", null, new Vector3(-1.5f, GROUND_Y, 0f),
                                "Assets/Art/Characters/NPC/npc_keeper.png", 2.0f, 6);
            if (npc != null)
            {
                var nd = npc.AddComponent<NpcDialogue>();
                nd.title = "剧场看守";
                nd.triggerRadius = 2.6f;
                nd.pages = new[] {
                    "霍洛韦小姐，我九岁就来这里做工了，头几年，那件红制服的袖口总得往里折上两道。",
                    "空袭那晚，领班恰好吩咐我去酒窖取两瓶香槟，我就这样侥幸活了下来。",
                    "后来我留在这里做了看守人，直到头发全部变白，如今算起来，我也已经死去许多年了。",
                    "我曾把剧院的每一扇门都敞开，后来才明白，我们的灵魂困在同一个轮回里，谁也无法离开。",
                    "每次按下那架摄影机的开关，让这个夜晚重新开始，我都盼着楼梯上能再响起那阵走调的合唱。",
                    "塞西莉亚，这一次，你要按下去吗？"
                };
                nd.pagesAfter = nd.pages;
            }

            // 摄影机
            string camPropPath = "Assets/Art/Ending/prop_camera.png";
            var camGo = AddSprite("Camera_Prop", null, new Vector3(4.5f, GROUND_Y, 0f), camPropPath, 1.6f, 5);
            if (camGo == null)
            {
                // 没有贴图就先用木箱占位
                camGo = AddSprite("Camera_Prop", null, new Vector3(4.5f, GROUND_Y, 0f),
                                  "Assets/Art/Props/prop_crate.png", 1.2f, 5);
            }
            if (camGo != null)
            {
                var ci = camGo.AddComponent<EndingCameraInteract>();
                ci.player = player.transform;
                ci.endingBScene = "EndingB";
                ci.menuScene = "MainMenu";
                ci.npc = npc.GetComponent<NpcDialogue>();
            }

            SaveAdd(EndingA);
            Debug.Log("[Ending] EndingA 已生成：" + EndingA);
        }

        // ---------------- EndingB：封面舞台 ----------------
        public static void BuildEndingB()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            NewCamera(5.4f, Color.black);
            AddGround("Ground", -20f, 20f);
            AddBgm("Assets/Audio/bgm_menu.wav");

            // 结局 B 专用背景（空舞台 + 小红幕 + 一把小木椅）；没有就用封面图兜底
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Ending/ending_b_stage.png");
                bool usingNew = sp != null;
                if (!usingNew)
                    sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Act1/Backdrop/bg_act1_mirrorstage.png");
                if (sp != null)
                {
                    var bg = new GameObject("BG_Stage");
                    var sr = bg.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.sortingOrder = 0;
                    float k;
                    float cy;
                    if (usingNew)
                    {
                        // 新图：幕布/地板分界线在图像距顶 1118/1440（距底 0.2236）
                        // 让这条线落在 GROUND_Y：背景高取 12 世界单位（宽 21.33，左右裁掉一点）
                        const float bgH = 12.0f;
                        const float fracFromBottom = (1440f - 1118f) / 1440f;
                        k = bgH / Mathf.Max(0.01f, sp.bounds.size.y);
                        float bottom = GROUND_Y - bgH * fracFromBottom;
                        cy = bottom + bgH * 0.5f;
                    }
                    else
                    {
                        k = 19.2f / Mathf.Max(0.01f, sp.bounds.size.x);
                        cy = 5.4f;
                    }
                    bg.transform.localScale = new Vector3(k, k, 1f);
                    bg.transform.position = new Vector3(0f, cy, 0f);
                }
            }

            // 玩家
            var player = Act1LevelBuilder.BuildPlayer(new Vector3(-6f, GROUND_Y, 0f));

            // 椅子（在封面图正中，交互点放这里）
            var chair = new GameObject("Chair_Spot");
            chair.transform.position = new Vector3(0f, GROUND_Y + 0.3f, 0f);
            var ci = chair.AddComponent<EndingChairInteract>();
            ci.player = player.transform;
            ci.menuScene = "MainMenu";

            SaveAdd(EndingB);
            Debug.Log("[Ending] EndingB 已生成：" + EndingB);
        }
    }
}
