using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>主菜单：开始 / 继续 / 离开。</summary>
public class MainMenu : MonoBehaviour
{
    public string levelScene = "Act1_Level";

    [Header("界面")]
    public CanvasGroup root;         // 整块 UI，用于淡出
    public Button newButton;
    public Button continueButton;
    public Button quitButton;
    public Text continueLabel;
    public Image fadeImage;          // 全屏黑幕，转场用
    public CanvasGroup hint;         // 底部提示
    public Text hintText;

    bool busy;
    GameObject helpPanel;

    void Start()
    {
        Time.timeScale = 1f;
        if (fadeImage != null) { var c = fadeImage.color; c.a = 0f; fadeImage.color = c; }
        WireButtons();
        BuildDifficultyButton();
        BuildSettingsButton();
        RefreshContinue();
        StartCoroutine(FadeInMenu());
    }

    void Update()
    {
        if (SettingsPanel.IsOpen) return;      // 设置面板打开时不响应菜单快捷键
        if (Input.GetKeyDown(KeyCode.H))
        {
            if (helpPanel == null) helpPanel = ControlsHint.BuildHelpPanel();
            else { Destroy(helpPanel); helpPanel = null; }
        }
        if (busy || helpPanel != null) return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            OnStartNew();
        if (Input.GetKeyDown(KeyCode.Escape) && continueButton != null && continueButton.gameObject.activeSelf)
            OnContinue();
    }

    void WireButtons()
    {
        if (newButton != null)
        {
            newButton.onClick.RemoveAllListeners();
            newButton.onClick.AddListener(OnStartNew);
        }
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinue);
        }
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuit);
        }
        Debug.Log($"[Menu] 按钮已绑定: new={newButton != null} cont={continueButton != null} quit={quitButton != null}");
    }

    Button diffButton;
    Text diffLabel;

    void BuildDifficultyButton()
    {
        if (newButton == null) return;
        var parent = newButton.transform.parent;

        var go = new GameObject("BtnDifficulty");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.115f);
        rt.anchorMax = new Vector2(0.5f, 0.115f);
        rt.sizeDelta = new Vector2(620f, 60f);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.11f, 0.10f, 0.88f);
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(ToggleDifficulty);

        var lgo = new GameObject("Label");
        lgo.transform.SetParent(go.transform, false);
        var lrt = lgo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var t = lgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 26; t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.93f, 0.89f, 0.80f);
        t.raycastTarget = false;

        diffButton = btn;
        diffLabel = t;
        RefreshDifficulty();
    }

    void BuildSettingsButton()
    {
        if (diffButton == null) return;
        var parent = diffButton.transform.parent;

        var go = new GameObject("BtnSettings");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.115f);
        rt.anchorMax = new Vector2(0.5f, 0.115f);
        rt.sizeDelta = new Vector2(280f, 60f);
        rt.anchoredPosition = new Vector2(460f, 0f);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.11f, 0.10f, 0.88f);
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(SettingsPanel.Open);

        var lgo = new GameObject("Label");
        lgo.transform.SetParent(go.transform, false);
        var lrt = lgo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var t = lgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 26; t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.93f, 0.89f, 0.80f);
        t.text = "设 置";
        t.raycastTarget = false;
    }

    void ToggleDifficulty()
    {
        Difficulty.Set(!Difficulty.Hard);
        RefreshDifficulty();
    }

    void RefreshDifficulty()
    {
        if (diffLabel == null) return;
        diffLabel.text = Difficulty.Hard
            ? "难度：困难（死亡后从头开始）"
            : "难度：简单（死亡后在房间复活）";
    }

    void RefreshContinue()
    {
        bool hasSave = GameState.HasProgress
                    || GameState.ItemCount > 0
                    || Upgrades.Total() > 0
                    || PlayerPrefs.GetInt("ec_boss_cleared", 0) == 1;
        if (continueButton != null) continueButton.gameObject.SetActive(hasSave);
        if (continueLabel != null)
        {
            string where = "";
            string pgScene; int pgRoom;
            if (GameState.GetProgress(out pgScene, out pgRoom))
            {
                if (pgScene == "Act1_Level" || pgScene == "Act2_Level")
                {
                    string act = pgScene == "Act1_Level" ? "第一幕" : "第二幕";
                    where = pgRoom >= 0 ? act + " · 第 " + (pgRoom + 1) + " 间" : act;
                }
                else if (pgScene == "BossArena") where = "提线纸偶";
                else if (pgScene == "BossArena_Final") where = "首席";
                else if (pgScene == "EndingA") where = "终幕";
                else if (pgScene == "EndingB") where = "终幕";
            }
            continueLabel.text = hasSave ? (where != "" ? "继续（" + where + "）" : "继续演出") : "继续";
        }
        if (hintText != null)
            hintText.text = hasSave
                ? "回车 开始新的演出      退出键 继续上次演出      H 操作说明"
                : "回车 开始新的演出      H 操作说明";
    }

    public void OnStartNew()
    {
        if (busy) return;
        GameState.ClearAll();
        GameState.SkipIntro = false;
        GameState.SkipChapter = false;
        GameState.PendingRoom = -1;
        levelScene = "Act1_Level";
        StartCoroutine(EnterLevel());
    }

    public void OnContinue()
    {
        if (busy) return;
        // 读取存档：回到上次所在的场景与房间
        GameState.SkipIntro = true;
        GameState.SkipChapter = true;
        string scene; int room;
        if (GameState.GetProgress(out scene, out room))
        {
            levelScene = scene;
            GameState.PendingRoom = room;
        }
        else
        {
            levelScene = "Act1_Level";
            GameState.PendingRoom = -1;
        }
        StartCoroutine(EnterLevel());
    }

    public void OnQuit()
    {
        if (busy) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator EnterLevel()
    {
        busy = true;
        if (hint != null) hint.alpha = 0f;

        // 黑幕淡入
        if (fadeImage != null)
        {
            float t = 0f, dur = 0.5f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                var c = fadeImage.color;
                c.a = Mathf.Clamp01(t / dur);
                fadeImage.color = c;
                yield return null;
            }
        }
        yield return new WaitForSecondsRealtime(0.15f);
        SceneManager.LoadScene(levelScene);
    }

    IEnumerator FadeInMenu()
    {
        if (root == null) yield break;
        root.alpha = 0f;
        float t = 0f, dur = 1.1f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            root.alpha = Mathf.Clamp01(t / dur);
            yield return null;
        }
        root.alpha = 1f;
        if (hint != null) hint.alpha = 1f;
    }
}
