using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum Sfx { Click, Hover, Select, Order, Sail, Step, TurnEnd, TurnStart, Coin, Spend, Fanfare, Error, Chop, Paper, Drum, Discovery }

/// <summary>Persistent presentation layer: synthesized sound effects, scene fade-in, button and dialog
/// feedback, and the per-scene polish components. It never changes game rules.</summary>
[DefaultExecutionOrder(150)]
public class GameFeel : MonoBehaviour
{
    public static GameFeel Instance { get; private set; }

    private const string MuteKey = "colonization.sfxMuted";
    private const int Rate = 44100;
    private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
    private AudioSource source;
    private Image fader;
    private float fadeElapsed = 10f;
    private float nextScan;

    public bool Muted { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (Instance != null) return;
        var go = new GameObject("Game feel");
        DontDestroyOnLoad(go);
        go.AddComponent<GameFeel>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        BuildClips();
        BuildFader();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        fadeElapsed = 0f;
        nextScan = 0;
        if (scene.name == "Map01") new GameObject("Expedition HUD").AddComponent<MapHud>();
        else if (scene.name == "MainMenu" || scene.name == "SelectNation") new GameObject("Menu polish").AddComponent<MenuPolish>();
    }

    private void Update()
    {
        // Scene fade-in. The overlay never blocks input. Each frame advances it by at most 1/30 s so
        // the long first frame after a scene load cannot swallow the whole fade.
        fadeElapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        float t = fadeElapsed / 0.55f;
        if (fader != null)
        {
            float a = t >= 1f ? 0f : 1f - PolishUI.EaseOutCubic(t);
            fader.color = new Color(0.02f, 0.03f, 0.04f, a);
            fader.enabled = a > 0.001f;
        }

        // Attach hover/press feedback to buttons and nation cards, including those created at runtime.
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.75f;
            foreach (Selectable selectable in FindObjectsByType<Selectable>(FindObjectsInactive.Include))
            {
                if (!(selectable is Button) && !(selectable is Toggle)) continue;
                if (selectable.GetComponent<ButtonFeel>() == null) selectable.gameObject.AddComponent<ButtonFeel>();
            }
            foreach (Dialog dialog in FindObjectsByType<Dialog>(FindObjectsInactive.Include))
                if (dialog.GetComponent<PanelPop>() == null) dialog.gameObject.AddComponent<PanelPop>();
            foreach (string name in new[] { "NewLandPanel", "LandFirstTimePanel", "KingsCommandPanel", "PrepareToLeavePanel", "LeftThePortPanel" })
                foreach (RectTransform panel in FindObjectsByType<RectTransform>(FindObjectsInactive.Include).Where(r => r.name == name))
                    if (panel.GetComponent<PanelPop>() == null) panel.gameObject.AddComponent<PanelPop>();
        }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
        PlayerPrefs.Save();
        if (!Muted) Play(Sfx.Click);
    }

    public static void PlaySfx(Sfx sfx, float volume = 1f, float pitch = 1f)
    {
        if (Instance != null) Instance.Play(sfx, volume, pitch);
    }

    public void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
    {
        if (Muted || source == null || !clips.TryGetValue(sfx, out AudioClip clip)) return;
        // Avoid machine-gun repeats when many events land in the same frame.
        float minGap = sfx == Sfx.Hover ? 0.06f : 0.035f;
        if (lastPlayed.TryGetValue(sfx, out float last) && Time.unscaledTime - last < minGap) return;
        lastPlayed[sfx] = Time.unscaledTime;
        source.pitch = pitch * Random.Range(0.97f, 1.03f);
        source.PlayOneShot(clip, volume * 0.55f);
    }

    private void BuildFader()
    {
        Canvas canvas = PolishUI.OverlayCanvas(transform, "Scene fade canvas", 900);
        Destroy(canvas.GetComponent<GraphicRaycaster>());
        fader = PolishUI.Image(canvas.transform, "Scene fade", null, new Color(0.02f, 0.03f, 0.04f, 1f));
        PolishUI.Stretch(fader.rectTransform);
        fadeElapsed = 0f;
    }

    // ---------- Sound synthesis (no audio assets needed) ----------

    private delegate float Wave(float t, float duration);

    private void BuildClips()
    {
        clips[Sfx.Click] = Make("click", 0.07f, (t, d) => Tone(t, 1250f - 3000f * t) * Env(t, d, 0.002f, 40f) * 0.55f);
        clips[Sfx.Hover] = Make("hover", 0.035f, (t, d) => Tone(t, 2100f) * Env(t, d, 0.002f, 90f) * 0.12f);
        clips[Sfx.Select] = Make("select", 0.16f, (t, d) =>
            (Tone(t, t < 0.06f ? 587f : 880f) + 0.35f * Tone(t, t < 0.06f ? 1174f : 1760f)) * Env(t, d, 0.004f, 18f) * 0.35f);
        clips[Sfx.Order] = Make("order", 0.12f, (t, d) => Tone(t, 330f + 400f * t) * Env(t, d, 0.003f, 28f) * 0.32f);
        clips[Sfx.Sail] = Make("sail", 0.75f, (t, d) => Noise() * Bell(t / d) * 0.20f * (0.6f + 0.4f * Mathf.Sin(t * 9f)));
        clips[Sfx.Step] = Make("step", 0.16f, (t, d) => (Tone(t, 95f - 120f * t) * 0.8f + Noise() * 0.25f) * Env(t, d, 0.002f, 30f) * 0.55f);
        clips[Sfx.TurnEnd] = Make("turn-end", 1.1f, (t, d) =>
            (Tone(t, 392f) + 0.5f * Tone(t, 784f) + 0.25f * Tone(t, 1176f)) * Env(t, d, 0.004f, 4.5f) * 0.28f);
        clips[Sfx.TurnStart] = Make("turn-start", 0.7f, (t, d) =>
        {
            float f = t < 0.12f ? 523.25f : t < 0.24f ? 659.25f : 783.99f;
            float local = t < 0.12f ? t : t < 0.24f ? t - 0.12f : t - 0.24f;
            return (Tone(t, f) + 0.3f * Tone(t, f * 2f)) * Env(local, 0.45f, 0.004f, 7f) * 0.3f;
        });
        clips[Sfx.Coin] = Make("coin", 0.32f, (t, d) =>
            (Tone(t, t < 0.07f ? 1318f : 1975f) + 0.4f * Tone(t, t < 0.07f ? 2636f : 3950f)) * Env(t < 0.07f ? t : t - 0.07f, d, 0.002f, 14f) * 0.25f);
        clips[Sfx.Spend] = Make("spend", 0.18f, (t, d) => Tone(t, 900f - 900f * t) * Env(t, d, 0.002f, 22f) * 0.22f);
        clips[Sfx.Fanfare] = Make("fanfare", 1.25f, (t, d) =>
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            int i = Mathf.Min(3, (int)(t / 0.13f));
            float local = t - i * 0.13f;
            float decay = i == 3 ? 3.2f : 9f;
            return (Square(t, notes[i]) * 0.35f + Tone(t, notes[i]) * 0.65f) * Env(local, d, 0.006f, decay) * 0.26f;
        });
        clips[Sfx.Error] = Make("error", 0.22f, (t, d) => Square(t, 150f) * Env(t, d, 0.003f, 14f) * 0.18f);
        clips[Sfx.Chop] = Make("chop", 0.34f, (t, d) =>
        {
            float local = t < 0.16f ? t : t - 0.16f;
            return (Noise() * 0.7f + Tone(t, 180f) * 0.3f) * Env(local, 0.16f, 0.001f, 45f) * 0.5f;
        });
        clips[Sfx.Paper] = Make("paper", 0.24f, (t, d) => Noise() * Bell(t / d) * 0.14f * (0.5f + 0.5f * Mathf.Sin(t * 140f)));
        clips[Sfx.Drum] = Make("drum", 0.55f, (t, d) => (Tone(t, 85f - 50f * t) + Noise() * 0.15f) * Env(t, d, 0.002f, 8f) * 0.65f);
        clips[Sfx.Discovery] = Make("discovery", 1.4f, (t, d) =>
        {
            float f = t < 0.18f ? 587.33f : 880f;
            return (Tone(t, f) + 0.5f * Tone(t, f * 1.5f) + 0.2f * Tone(t, f * 2f)) * Env(t < 0.18f ? t : t - 0.18f, d, 0.01f, 3f) * 0.25f;
        });
    }

    private static AudioClip Make(string name, float duration, Wave wave)
    {
        int samples = Mathf.CeilToInt(duration * Rate);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)Rate;
            data[i] = Mathf.Clamp(wave(t, duration), -1f, 1f);
        }
        // Short fade at the tail to avoid clicks.
        int tail = Mathf.Min(samples, Rate / 200);
        for (int i = 0; i < tail; i++) data[samples - 1 - i] *= i / (float)tail;
        var clip = AudioClip.Create("Sfx " + name, samples, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float Tone(float t, float frequency) => Mathf.Sin(2f * Mathf.PI * frequency * t);
    private static float Square(float t, float frequency) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * frequency * t));
    private static float Noise() => Random.value * 2f - 1f;
    private static float Bell(float x) => Mathf.Sin(Mathf.Clamp01(x) * Mathf.PI);
    private static float Env(float t, float duration, float attack, float decay)
    {
        if (t < 0) return 0;
        float a = t < attack ? t / attack : 1f;
        return a * Mathf.Exp(-decay * t);
    }
}
