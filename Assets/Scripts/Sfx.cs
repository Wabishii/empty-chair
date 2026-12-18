using UnityEngine;

/// <summary>
/// 全局音效播放器。挂在一个常驻物体上，任何脚本直接 Sfx.I.Play(Sfx.Id.XXX)。
/// 所有音由代码合成，无外部素材依赖。
/// </summary>
public class Sfx : MonoBehaviour
{
    public static Sfx I;

    public enum Id { Whip, Hit, Hurt, Pickup, Jump, Land, Note, Step, EShot, EDie,
                     Clap, ESwing, EPaper, EStomp, EBolt, BossPhase, DuelSlash, DuelLunge, DuelSpin, DuelSlam, DuelBlock }

    [Header("音源")]
    public AudioClip whip;
    public AudioClip hit;
    public AudioClip hurt;
    public AudioClip pickup;
    public AudioClip jump;
    public AudioClip land;
    public AudioClip note;
    public AudioClip step;
    public AudioClip eshot;
    public AudioClip edie;
    public AudioClip clap;
    public AudioClip eswing;
    public AudioClip epaper;
    public AudioClip estomp;
    public AudioClip ebolt;
    public AudioClip bossphase;
    public AudioClip duelslash;
    public AudioClip duellunge;
    public AudioClip duelspin;
    public AudioClip duelslam;
    public AudioClip duelblock;

    AudioSource[] pool;
    int next;

    void Awake()
    {
        I = this;
        // 4 个音源轮转，避免同时播放时互相打断
        pool = new AudioSource[4];
        for (int i = 0; i < pool.Length; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            pool[i] = src;
        }
    }

    void OnDestroy() { if (I == this) I = null; }

    AudioClip Get(Id id)
    {
        switch (id)
        {
            case Id.Whip:   return whip;
            case Id.Hit:    return hit;
            case Id.Hurt:   return hurt;
            case Id.Pickup: return pickup;
            case Id.Jump:   return jump;
            case Id.Land:   return land;
            case Id.Note:   return note;
            case Id.Step:   return step;
            case Id.EShot:  return eshot;
            case Id.EDie:   return edie;
            case Id.Clap: return clap;
            case Id.ESwing: return eswing;
            case Id.EPaper: return epaper;
            case Id.EStomp: return estomp;
            case Id.EBolt: return ebolt;
            case Id.BossPhase: return bossphase;
            case Id.DuelSlash: return duelslash;
            case Id.DuelLunge: return duellunge;
            case Id.DuelSpin: return duelspin;
            case Id.DuelSlam: return duelslam;
            case Id.DuelBlock: return duelblock;
        }
        return null;
    }

    public void Play(Id id, float volume = 1f, float pitchJitter = 0.06f)
    {
        if (pool == null || pool.Length == 0) return;
        var clip = Get(id);
        if (clip == null) return;

        var src = pool[next];
        next = (next + 1) % pool.Length;

        src.clip = clip;
        src.volume = Mathf.Clamp01(volume * Volumes.Sfx * Volumes.Master);
        src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        src.Play();
    }

    // ---- 静态快捷方法（Sfx 不存在时静默） ----
    public static void PlayWhip()   { if (I != null) I.Play(Id.Whip, 0.9f); }
    public static void PlayHit()    { if (I != null) I.Play(Id.Hit, 0.9f); }
    public static void PlayHurt()   { if (I != null) I.Play(Id.Hurt, 0.9f); }
    public static void PlayPickup() { if (I != null) I.Play(Id.Pickup, 0.9f, 0.02f); }
    public static void PlayJump()   { if (I != null) I.Play(Id.Jump, 0.5f); }
    public static void PlayLand()   { if (I != null) I.Play(Id.Land, 0.6f); }
    public static void PlayNote()   { if (I != null) I.Play(Id.Note, 0.5f, 0.10f); }
    public static void PlayStep()   { if (I != null) I.Play(Id.Step, 0.35f, 0.12f); }
    public static void PlayEShot()  { if (I != null) I.Play(Id.EShot, 0.55f, 0.10f); }
    public static void PlayEDie()   { if (I != null) I.Play(Id.EDie, 0.6f, 0.08f); }
    public static void PlayClap() { if (I != null) I.Play(Id.Clap, 0.6f); }
    public static void PlayESwing() { if (I != null) I.Play(Id.ESwing, 0.55f, 0.08f); }
    public static void PlayEPaper() { if (I != null) I.Play(Id.EPaper, 0.6f, 0.10f); }
    public static void PlayEStomp() { if (I != null) I.Play(Id.EStomp, 0.8f, 0.05f); }
    public static void PlayEBolt() { if (I != null) I.Play(Id.EBolt, 0.6f, 0.08f); }
    public static void PlayBossPhase() { if (I != null) I.Play(Id.BossPhase, 0.9f, 0f); }
    public static void PlayDuelSlash() { if (I != null) I.Play(Id.DuelSlash, 0.7f, 0.08f); }
    public static void PlayDuelLunge() { if (I != null) I.Play(Id.DuelLunge, 0.6f, 0.08f); }
    public static void PlayDuelSpin() { if (I != null) I.Play(Id.DuelSpin, 0.7f, 0.06f); }
    public static void PlayDuelSlam() { if (I != null) I.Play(Id.DuelSlam, 0.85f, 0.05f); }
    public static void PlayDuelBlock() { if (I != null) I.Play(Id.DuelBlock, 0.7f, 0.05f); }
}
