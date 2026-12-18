using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>暂停菜单：Esc 开关，可继续 / 重新开始 / 返回主菜单。</summary>
public class PauseMenu : MonoBehaviour
{
    public CanvasGroup panel;
    public Button resumeButton;
    public Button restartButton;
    public Button menuButton;
    public string mainMenuScene = "MainMenu";
    public string levelScene = "Act1_Level";

    bool paused;

    void Start()
    {
        TimeScaleHub.ResetAll();
        SetVisible(false);
        if (panel != null) VolumePanel.Build(panel.transform);
        BuildSettingsButton();
        if (resumeButton != null) { resumeButton.onClick.RemoveAllListeners(); resumeButton.onClick.AddListener(Resume); }
        if (restartButton != null) { restartButton.onClick.RemoveAllListeners(); restartButton.onClick.AddListener(Restart); }
        if (menuButton != null) { menuButton.onClick.RemoveAllListeners(); menuButton.onClick.AddListener(ToMainMenu); }
    }

    void Update()
    {
        if (SettingsPanel.IsOpen) return;      // 设置面板打开时 Esc 归设置面板（先关设置，再按才继续）
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!paused && (RewardUI.IsOpen || ChoiceUI.IsOpen || ChapterTitle.IsPlaying)) return;   // 选择界面/章节卡时不响应暂停
            Toggle();
        }
    }

    /// <summary>暂停菜单右上角的「设置」按钮（运行时建，不用改场景）</summary>
    void BuildSettingsButton()
    {
        if (panel == null) return;
        var go = new GameObject("BtnSettings");
        go.transform.SetParent(panel.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.84f, 0.90f);
        rt.sizeDelta = new Vector2(220f, 56f);
        rt.anchoredPosition = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.13f, 0.12f, 0.12f, 0.95f);
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(SettingsPanel.Open);

        var lgo = new GameObject("Label");
        lgo.transform.SetParent(go.transform, false);
        var lrt = lgo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var t = lgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 28; t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.93f, 0.89f, 0.80f);
        t.text = "设 置";
        t.raycastTarget = false;
    }

    public void Toggle()
    {
        if (paused) Resume(); else Pause();
    }

    public void Pause()
    {
        if (paused) return;
        paused = true;
        TimeScaleHub.PushModal();
        SetVisible(true);
        Cursor.visible = true;
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        TimeScaleHub.PopModal();
        SetVisible(false);
    }

    public void Restart()
    {
        WaveDirector.ResetSceneProgress(levelScene);
        TimeScaleHub.ResetAll();
        SceneManager.LoadScene(levelScene);
    }

    public void ToMainMenu()
    {
        TimeScaleHub.ResetAll();
        SceneManager.LoadScene(mainMenuScene);
    }

    void SetVisible(bool on)
    {
        if (panel == null) return;
        panel.alpha = on ? 1f : 0f;
        panel.interactable = on;
        panel.blocksRaycasts = on;
    }

    void OnDestroy()
    {
        TimeScaleHub.ResetAll();
    }
}
