using UnityEngine;

/// <summary>
/// 场景 BGM 循环：每个场景放一个 Bgm 物体（clip 指向该场景的音乐）。
/// 第一个进场的实例会 DontDestroyOnLoad 常驻，后续场景的实例只负责切歌然后销毁自己。
/// 音量 = 场景音量 × Volumes.Music × Volumes.Master（实时生效）。
/// </summary>
public class BgmPlayer : MonoBehaviour
{
    public static BgmPlayer Instance;

    public AudioClip clip;
    [Range(0f, 2f)] public float volume = 1f;

    AudioSource src;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureSource();
            PlayClip(clip);
        }
        else if (Instance != this)
        {
            Instance.PlayClip(clip);      // 切到新场景的音乐
            Destroy(gameObject);
        }
    }

    void EnsureSource()
    {
        if (src != null) return;
        src = gameObject.GetComponent<AudioSource>();
        if (src == null) src = gameObject.AddComponent<AudioSource>();
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = true;
    }

    public void PlayClip(AudioClip c)
    {
        EnsureSource();
        clip = c;
        if (c == null) { src.Stop(); return; }
        if (src.clip == c && src.isPlaying) return;
        src.clip = c;
        src.time = 0f;
        src.Play();
        Debug.Log("[Bgm] " + c.name);
    }

    void Update()
    {
        if (src == null) return;
        src.volume = Mathf.Clamp01(volume * Volumes.Music * Volumes.Master);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
