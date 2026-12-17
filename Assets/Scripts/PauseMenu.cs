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
        if (resumeButton != null) { resumeButton.onClick.RemoveAllListeners(); resumeButton.onClick.AddListener(Resume); }
        if (restartButton != null) { restartButton.onClick.RemoveAllListeners(); restartButton.onClick.AddListener(Restart); }
        if (menuButton != null) { menuButton.onClick.RemoveAllListeners(); menuButton.onClick.AddListener(ToMainMenu); }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!paused && (RewardUI.IsOpen || ChoiceUI.IsOpen)) return;   // 选择界面开着时不响应暂停
            Toggle();
        }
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
        if (panel != null) VolumePanel.Build(panel.transform);
    }

    public void Restart()
    {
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
