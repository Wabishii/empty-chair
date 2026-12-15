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

    void Start()
    {
        Time.timeScale = 1f;
        if (fadeImage != null) { var c = fadeImage.color; c.a = 0f; fadeImage.color = c; }
        WireButtons();
        RefreshContinue();
        StartCoroutine(FadeInMenu());
    }

    void Update()
    {
        if (busy) return;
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

    void RefreshContinue()
    {
        bool hasSave = GameState.ItemCount > 0;
        if (continueButton != null) continueButton.gameObject.SetActive(hasSave);
        if (continueLabel != null)
            continueLabel.text = hasSave ? $"继续（已拾取 {GameState.ItemCount} 件）" : "继续";
        if (hintText != null)
            hintText.text = hasSave
                ? "回车 开始新的演出      退出键 继续上次演出"
                : "回车 开始新的演出";
    }

    public void OnStartNew()
    {
        if (busy) return;
        GameState.ClearAll();
        StartCoroutine(EnterLevel());
    }

    public void OnContinue()
    {
        if (busy) return;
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
