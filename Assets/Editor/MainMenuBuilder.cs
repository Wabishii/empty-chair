using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

namespace EmptyChair.EditorTools
{
    /// <summary>生成主菜单场景 Assets/Scenes/MainMenu.unity</summary>
    public static class MainMenuBuilder
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Theater/14. Build Main Menu", false, 14)]
        public static void BuildAndSave()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- 相机 ----------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
            camGo.AddComponent<AudioListener>();

            // ---------- EventSystem（按钮点击必须有它）----------
            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // ---------- Canvas ----------
            var canvasGo = new GameObject("MenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var raycaster = canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            raycaster.ignoreReversedGraphics = false;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var bg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Act1/Backdrop/bg_act1_mirrorstage.png");
            var wood = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/panel_wood.png");

            // 背景图
            var bgGo = MakeRect("BG", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bgImg = bgGo.AddComponent<Image>();
            if (bg != null) { bgImg.sprite = bg; bgImg.preserveAspect = false; bgImg.color = new Color(0.92f, 0.92f, 0.92f, 1f); }
            else bgImg.color = new Color(0.10f, 0.04f, 0.05f, 1f);
            bgImg.raycastTarget = false;

            // 压暗罩（保证文字可读）
            var dimGo = MakeRect("Dim", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimImg = dimGo.AddComponent<Image>();
            dimImg.color = new Color(0.02f, 0.01f, 0.03f, 0.45f);
            dimImg.raycastTarget = false;

            // ---------- 内容层（淡入用）----------
            var rootGo = new GameObject("Root");
            rootGo.transform.SetParent(canvasGo.transform, false);
            var rootRt = rootGo.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;
            var rootCg = rootGo.AddComponent<CanvasGroup>();

            // 标题
            var titleGo = MakeRect("Title", rootGo.transform,
                new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, Vector2.zero);
            titleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1100f, 180f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = font; titleTxt.fontSize = 104; titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(0.97f, 0.92f, 0.82f, 1f);
            titleTxt.text = "EMPTY THEATER";
            titleTxt.raycastTarget = false;
            AddShadow(titleGo, new Color(0f, 0f, 0f, 0.85f), new Vector2(3f, -3f));

            // 副标题
            var subGo = MakeRect("Subtitle", rootGo.transform,
                new Vector2(0.5f, 0.635f), new Vector2(0.5f, 0.635f), Vector2.zero, Vector2.zero);
            subGo.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 60f);
            var subTxt = subGo.AddComponent<Text>();
            subTxt.font = font; subTxt.fontSize = 30;
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.color = new Color(0.85f, 0.74f, 0.58f, 0.95f);
            subTxt.text = "A C T   I   ·   T H E   C H A N G I N G   S C E N E S";
            subTxt.raycastTarget = false;
            AddShadow(subGo, new Color(0f, 0f, 0f, 0.8f), new Vector2(2f, -2f));

            // ---------- 按钮 ----------
            var newBtn = MakeButton("BtnNew", rootGo.transform, wood, font, "开始演出", 0.400f);
            var contBtn = MakeButton("BtnContinue", rootGo.transform, wood, font, "继续", 0.305f);
            var quitBtn = MakeButton("BtnQuit", rootGo.transform, wood, font, "离开", 0.210f);

            // 底部提示
            var hintGo = MakeRect("Hint", rootGo.transform,
                new Vector2(0.5f, 0.055f), new Vector2(0.5f, 0.055f), Vector2.zero, Vector2.zero);
            hintGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1200f, 44f);
            var hintTxt = hintGo.AddComponent<Text>();
            hintTxt.font = font; hintTxt.fontSize = 24;
            hintTxt.alignment = TextAnchor.MiddleCenter;
            hintTxt.color = new Color(0.80f, 0.76f, 0.70f, 0.55f);
            hintTxt.text = "回车 开始新的演出      退出键 继续上次演出";
            hintTxt.raycastTarget = false;
            var hintCg = hintGo.AddComponent<CanvasGroup>();
            hintCg.alpha = 0f;

            // ---------- 黑幕（转场）----------
            var fadeGo = MakeRect("Fade", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = new Color(0f, 0f, 0f, 0f);
            fadeImg.raycastTarget = false;

            // ---------- 控制器 ----------
            var ctrlGo = new GameObject("MenuController");
            var menu = ctrlGo.AddComponent<MainMenu>();
            menu.root = rootCg;
            menu.newButton = newBtn.GetComponent<Button>();
            menu.continueButton = contBtn.GetComponent<Button>();
            menu.quitButton = quitBtn.GetComponent<Button>();
            menu.continueLabel = contBtn.GetComponentInChildren<Text>();
            menu.fadeImage = fadeImg;
            menu.hint = hintCg;
            menu.hintText = hintTxt;
            menu.levelScene = "Act1_Level";

            // onClick 在运行时由 MainMenu.Start() 绑定
            // （编辑器里 AddListener 不会被序列化，等于没绑）

// ---------- BGM ----------
            var ___bgmGo = new GameObject("Bgm");
            var ___bgm = ___bgmGo.AddComponent<BgmPlayer>();
            ___bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_menu.wav");
                        // ---------- 保存 ----------
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();

            Debug.Log("[Menu] 主菜单已生成：" + ScenePath);
        }

        static GameObject MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax,
                                   Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            return go;
        }

        static void AddShadow(GameObject go, Color c, Vector2 dist)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = c; sh.effectDistance = dist;
        }

        static GameObject MakeButton(string name, Transform parent, Sprite wood, Font font,
                                     string label, float yAnchor)
        {
            var go = MakeRect(name, parent,
                new Vector2(0.5f, yAnchor), new Vector2(0.5f, yAnchor), Vector2.zero, Vector2.zero);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(440f, 88f);

            var img = go.AddComponent<Image>();
            if (wood != null)
            {
                img.sprite = wood; img.type = Image.Type.Sliced;
                img.color = new Color(0.42f, 0.40f, 0.38f, 0.96f);
            }
            else img.color = new Color(0.10f, 0.09f, 0.10f, 0.90f);

            var btn = go.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.18f, 1.0f, 1f);
            cb.pressedColor = new Color(0.8f, 0.78f, 0.75f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            var txtGo = MakeRect("Label", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var txt = txtGo.AddComponent<Text>();
            txt.font = font; txt.fontSize = 40; txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.99f, 0.95f, 0.86f, 1f);
            txt.text = label;
            txt.raycastTarget = false;
            var sh = txtGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
            sh.effectDistance = new Vector2(2f, -2f);

            return go;
        }

        static void AddToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            string[] want = { ScenePath, "Assets/Scenes/Act1_Level.unity" };

            // 移除旧条目，按顺序重建
            list.RemoveAll(s => s.path == ScenePath || s.path == "Assets/Scenes/Act1_Level.unity");
            var head = new List<EditorBuildSettingsScene>();
            foreach (var w in want)
                if (System.IO.File.Exists(w)) head.Add(new EditorBuildSettingsScene(w, true));
            head.AddRange(list);
            EditorBuildSettings.scenes = head.ToArray();

            var sb = new System.Text.StringBuilder("[Menu] 构建设置场景顺序：\n");
            foreach (var s in EditorBuildSettings.scenes) sb.AppendLine("  " + s.path + (s.enabled ? "" : "（关闭）"));
            Debug.Log(sb.ToString());
        }
    }
}
