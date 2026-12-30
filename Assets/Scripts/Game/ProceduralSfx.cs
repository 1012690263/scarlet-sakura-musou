using System.Collections.Generic;
using UnityEngine;

namespace Yukine.Game
{
    /// <summary>
    /// Procedural Japanese-sword action SFX + Dynamic Dual-Track Japanese Pentatonic BGM
    /// (haunting Hirajoshi Koto/Shakuhachi exploration track crossfading smoothly into intense Taiko/Shamisen combat!).
    /// </summary>
    public class ProceduralSfx : MonoBehaviour
    {
        public bool Enabled = true;
        public float BgmVolume = 0.72f;
        public float SfxVolume = 0.85f;

        private AudioSource _src;
        private AudioSource _bgmExplore;
        private AudioSource _bgmCombat;
        private AudioSource _bgmVolcano;
        private AudioSource _bgmSnow;
        private AudioSource _bgmFinalBoss;
        private string _activeTheme = "town";
        private float _combatIntensity;
        private float _targetCombatIntensity;

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private const int SampleRate = 22050;

        public void Initialize()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;

            _clips["slash"]         = BuildClip("slash", 0.14f, (t, d) => Noise(t, 0.35f) * Env(t, d) + Tri(Sweep(740, 195, t, d)) * 0.25f * Env(t, d));
            _clips["thunder_slash"] = BuildClip("thunder_slash", 0.16f, (t, d) => Sin(Sweep(1680, 620, t, d)) * 0.34f * Env(t, d) + Noise(t, 0.38f) * Env(t, d * 0.7f));
            _clips["blood_slash"]   = BuildClip("blood_slash", 0.18f, (t, d) => Saw(Sweep(340, 74, t, d)) * 0.42f * Env(t, d) + Noise(t, 0.30f) * Env(t, d));
            _clips["bounce"]        = BuildClip("bounce", 0.28f, (t, d) => Sin(Sweep(320, 1360, t, d)) * 0.34f * Env(t, d) + Noise(t, 0.18f) * Env(t, d * 0.8f));
            _clips["jump"]          = BuildClip("jump", 0.14f, (t, d) => Sin(Sweep(360, 780, t, d)) * 0.26f * Env(t, d));
            _clips["hit"]           = BuildClip("hit", 0.16f, (t, d) => Saw(Sweep(220, 56, t, d)) * 0.45f * Env(t, d) + Noise(t, 0.32f) * Env(t, d * 0.6f));
            _clips["block"]         = BuildClip("block", 0.10f, (t, d) => Sqr(Sweep(320, 180, t, d)) * 0.28f * Env(t, d));
            _clips["parry"]         = BuildClip("parry", 0.44f, (t, d) => Sin(Sweep(1680, 1280, t, d)) * 0.48f * Env(t, d) + Tri(Sweep(2560, 2040, t, d)) * 0.32f * Env(t, d * 0.8f) + Sqr(Sweep(840, 580, t, d)) * 0.14f * Env(t, d * 0.3f));
            _clips["posture_break"] = BuildClip("posture_break", 0.48f, (t, d) => Saw(Sweep(180, 48, t, d)) * 0.45f * Env(t, d) + Sin(Sweep(1320, 2640, t, d)) * 0.32f * Env(t, d * 0.8f) + Noise(t, 0.28f) * Env(t, d * 0.5f));
            _clips["kanji"]         = BuildClip("kanji", 0.36f, (t, d) => Saw(Sweep(145, 92, t, d)) * 0.42f * Env(t, d) + Tri(Sweep(520, 460, t, d)) * 0.30f * Env(t, d * 0.85f));
            _clips["glint"]         = BuildClip("glint", 0.24f, (t, d) => Sin(Sweep(1980, 3200, t, d)) * 0.28f * Env(t, d) + Tri(Sweep(2960, 4100, t, d)) * 0.18f * Env(t, d * 0.8f));
            _clips["bell"]          = BuildClip("bell", 0.95f, (t, d) => (Sin(440f * t) * 0.40f + Sin(884f * t) * 0.24f + Sin(1328f * t) * 0.14f) * Mathf.Exp(-t * 3.1f));
            _clips["crumble"]       = BuildClip("crumble", 0.42f, (t, d) => Noise(t, 0.55f) * Env(t, d) + Saw(Sweep(130, 34, t, d)) * 0.38f * Env(t, d));
            _clips["heal"]          = BuildClip("heal", 0.38f, (t, d) => (t < 0.14f ? Sin(Sweep(587, 880, t, 0.14f)) * 0.30f * Env(t, 0.16f) : 0f) + (t >= 0.10f ? Tri(Sweep(880, 1318, t - 0.10f, 0.28f)) * 0.26f * Env(t - 0.10f, 0.28f) : 0f));
            _clips["soul"]          = BuildClip("soul", 0.12f, (t, d) => Sin(Sweep(1180, 1760, t, d)) * 0.22f * Env(t, d));
            _clips["chest"]         = BuildClip("chest", 0.44f, (t, d) => (t < 0.15f ? Tri(Sweep(523, 659, t, 0.15f)) * 0.30f * Env(t, 0.15f) : Tri(Sweep(659, 1046, t - 0.15f, 0.29f)) * 0.34f * Env(t - 0.15f, 0.29f)));
            _clips["wind"]          = BuildClip("wind", 0.28f, (t, d) => Noise(t, 0.25f) * Env(t, d) + Sin(Sweep(380, 1080, t, d)) * 0.24f * Env(t, d));
            _clips["ultimate"]      = BuildClip("ultimate", 0.52f, (t, d) => Saw(Sweep(140, 36, t, d)) * 0.46f * Env(t, d) + Sin(Sweep(1380, 420, t, d)) * 0.34f * Env(t, d * 0.85f) + Noise(t, 0.32f) * Env(t, d * 0.7f));
            _clips["thunder"]       = BuildClip("thunder", 0.30f, (t, d) => Noise(t, 0.45f) * Env(t, d) + Saw(Sweep(280, 48, t, d)) * 0.35f * Env(t, d));
            _clips["dash"]          = BuildClip("dash", 0.15f, (t, d) => Noise(t, 0.25f) * Env(t, d) + Sin(Sweep(440, 790, t, d)) * 0.18f * Env(t, d));
            _clips["footstep"]      = BuildClip("footstep", 0.05f, (t, d) => Sin(Sweep(135, 65, t, d)) * 0.16f * Env(t, d));
            _clips["land"]          = BuildClip("land", 0.09f, (t, d) => Sin(Sweep(112, 42, t, d)) * 0.28f * Env(t, d) + Noise(t, 0.14f) * Env(t, d * 0.7f));
            _clips["hurt"]          = BuildClip("hurt", 0.20f, (t, d) => Saw(Sweep(310, 92, t, d)) * 0.40f * Env(t, d));
            _clips["telegraph"]     = BuildClip("telegraph", 0.18f, (t, d) => Sin(Sweep(980, 1520, t, d)) * 0.24f * Env(t, d) + Tri(Sweep(1960, 2600, t, d)) * 0.14f * Env(t, d * 0.7f));
            _clips["cutin"]         = BuildClip("cutin", 0.42f, (t, d) => Noise(t, 0.35f) * Env(t, d * 0.4f) + Sin(Sweep(1240, 2480, t, d)) * 0.34f * Env(t, d) + Saw(Sweep(180, 62, t, d)) * 0.32f * Env(t, d * 0.7f));
            _clips["pet_cast"]      = BuildClip("pet_cast", 0.22f, (t, d) => Sin(Sweep(988, 1568, t, d)) * 0.26f * Env(t, d) + Tri(Sweep(1976, 2637, t, d)) * 0.16f * Env(t, d * 0.8f));
            _clips["victory"]       = BuildClip("victory", 0.72f, (t, d) =>
            {
                if (t < 0.16f) return Tri(523f * t) * 0.30f * Env(t, 0.16f);
                if (t < 0.32f) return Tri(659f * (t - 0.16f)) * 0.30f * Env(t - 0.16f, 0.16f);
                return Tri(Sweep(784, 1046, t - 0.32f, 0.40f)) * 0.34f * Env(t - 0.32f, 0.40f);
            });

            BuildDynamicJapaneseBgm();
        }

        private void BuildDynamicJapaneseBgm()
        {
            // Japanese Hirajoshi Pentatonic Scale (D - Eb - G - A - Bb - D5 - Eb5 - G5)
            float[] exploreNotes = { 293.66f, 311.13f, 392.00f, 440.00f, 311.13f, 293.66f, 233.08f, 293.66f, 440.00f, 466.16f, 587.33f, 440.00f, 392.00f, 311.13f, 293.66f, 220.00f };
            float[] combatNotes  = { 146.83f, 146.83f, 155.56f, 196.00f, 220.00f, 196.00f, 155.56f, 146.83f, 293.66f, 293.66f, 311.13f, 392.00f, 440.00f, 466.16f, 440.00f, 311.13f };

            // 8-second looping Exploration Track (Koto plucks + soft Shakuhachi drone)
            var expClip = BuildLoopTrack("BGM_Explore", 8.0f, (t) =>
            {
                float stepLen = 0.5f;
                int idx = Mathf.FloorToInt(t / stepLen) % exploreNotes.Length;
                float lt = t - idx * stepLen;
                float f = exploreNotes[idx];
                // Plucked Koto harmonic string
                float koto = (Sin(f * lt) * 0.55f + Sin(f * 2f * lt) * 0.25f + Tri(f * 3f * lt) * 0.10f) * Mathf.Exp(-lt * 5.2f);
                // Soft low moonlit pad drone (D2 + A2)
                float pad = (Sin(73.42f * t) * 0.22f + Sin(110.0f * t) * 0.12f) * (0.75f + 0.25f * Sin(0.25f * t));
                return (koto * 0.24f + pad * 0.20f);
            });

            // 8-second looping Combat Track (Rich Driving Japanese Shamisen Heroic Melody + Taiko War Drums!)
            float[] combatLead = { 587.33f, 0f, 622.25f, 587.33f, 466.16f, 440.00f, 392.00f, 440.00f,
                                   587.33f, 622.25f, 783.99f, 622.25f, 587.33f, 440.00f, 466.16f, 587.33f,
                                   440.00f, 0f, 466.16f, 440.00f, 392.00f, 311.13f, 293.66f, 311.13f,
                                   392.00f, 440.00f, 587.33f, 466.16f, 440.00f, 392.00f, 311.13f, 293.66f };
            var cbtClip = BuildLoopTrack("BGM_Combat", 8.0f, (t) =>
            {
                float beat = 0.25f;
                int step = Mathf.FloorToInt(t / beat);
                float lt = t - step * beat;
                float bassF = combatNotes[step % combatNotes.Length];
                float leadF = combatLead[step % combatLead.Length];
                float shamisenBass = (Saw(bassF * lt) * 0.30f + Tri(bassF * 2f * lt) * 0.36f) * Mathf.Exp(-lt * 9.5f);
                float kotoLead = leadF > 1f ? (Tri(leadF * lt) * 0.42f + Sin(leadF * 2f * lt) * 0.22f) * Mathf.Exp(-lt * 6.2f) : 0f;
                bool hitTaiko = (step % 4 == 0) || (step % 4 == 2) || (step % 8 == 3) || (step % 16 == 15);
                float taiko = hitTaiko ? (Sin(Sweep(118f, 42f, lt, 0.18f)) * 0.56f + Noise(t, 0.18f)) * Mathf.Exp(-lt * 13.5f) : 0f;
                float sub = Sin(73.42f * t) * 0.16f;
                return (shamisenBass * 0.22f + kotoLead * 0.24f + taiko * 0.32f + sub * 0.14f);
            });

            _bgmExplore = gameObject.AddComponent<AudioSource>();
            _bgmExplore.clip = expClip; _bgmExplore.loop = true; _bgmExplore.volume = 0.22f; _bgmExplore.Play();

            _bgmCombat = gameObject.AddComponent<AudioSource>();
            _bgmCombat.clip = cbtClip; _bgmCombat.loop = true; _bgmCombat.volume = 0f; _bgmCombat.Play();

            // Region Theme 3: Scorching Volcano Heavy War Taiko & Low Shamisen Drone
            float[] volcBass = { 110.0f, 110.0f, 116.54f, 146.83f, 164.81f, 146.83f, 116.54f, 110.0f };
            var volcClip = BuildLoopTrack("BGM_Volcano", 6.0f, (t) =>
            {
                float beat = 0.25f;
                int step = Mathf.FloorToInt(t / beat);
                float lt = t - step * beat;
                float bf = volcBass[step % volcBass.Length];
                float lowSaw = (Saw(bf * lt) * 0.36f + Tri(bf * 2f * lt) * 0.28f) * Mathf.Exp(-lt * 7.5f);
                bool heavyDrum = (step % 2 == 0) || (step % 8 == 7);
                float drum = heavyDrum ? (Sin(Sweep(98f, 34f, lt, 0.20f)) * 0.64f + Noise(t, 0.22f)) * Mathf.Exp(-lt * 11.5f) : 0f;
                return (lowSaw * 0.26f + drum * 0.34f + Sin(55f * t) * 0.18f);
            });
            _bgmVolcano = gameObject.AddComponent<AudioSource>();
            _bgmVolcano.clip = volcClip; _bgmVolcano.loop = true; _bgmVolcano.volume = 0f; _bgmVolcano.Play();

            // Region Theme 4: Frozen Snow Shrine / Thunder Temple Ethereal Chimes & Crisp Tempo
            float[] snowLead = { 523.25f, 659.25f, 783.99f, 987.77f, 783.99f, 659.25f, 587.33f, 523.25f, 659.25f, 783.99f, 1046.5f, 987.77f, 783.99f, 659.25f, 587.33f, 493.88f };
            var snowClip = BuildLoopTrack("BGM_Snow", 8.0f, (t) =>
            {
                float stepLen = 0.25f;
                int step = Mathf.FloorToInt(t / stepLen);
                float lt = t - step * stepLen;
                float f = snowLead[step % snowLead.Length];
                float chime = (Sin(f * lt) * 0.44f + Sin(f * 2.01f * lt) * 0.22f) * Mathf.Exp(-lt * 5.8f);
                float pulse = (step % 4 == 0) ? Sin(Sweep(140f, 52f, lt, 0.16f)) * 0.42f * Mathf.Exp(-lt * 12f) : 0f;
                float pad = Sin(130.81f * t) * 0.16f + Sin(196.00f * t) * 0.10f;
                return (chime * 0.28f + pulse * 0.24f + pad * 0.18f);
            });
            _bgmSnow = gameObject.AddComponent<AudioSource>();
            _bgmSnow.clip = snowClip; _bgmSnow.loop = true; _bgmSnow.volume = 0f; _bgmSnow.Play();

            // Region Theme 5: Blood-Moon Demon Emperor & Boss Rush Blazing Epic Finale!
            float[] bossLead = { 659.25f, 698.46f, 880.00f, 783.99f, 698.46f, 659.25f, 587.33f, 659.25f, 880.00f, 932.33f, 1174.66f, 932.33f, 880.00f, 698.46f, 659.25f, 587.33f };
            var bossClip = BuildLoopTrack("BGM_FinalBoss", 6.0f, (t) =>
            {
                float beat = 0.1875f;
                int step = Mathf.FloorToInt(t / beat);
                float lt = t - step * beat;
                float lf = bossLead[step % bossLead.Length];
                float lead = (Saw(lf * lt) * 0.28f + Tri(lf * lt) * 0.36f) * Mathf.Exp(-lt * 7.8f);
                float bass = Saw((step % 8 < 4 ? 146.83f : 130.81f) * lt) * 0.26f * Mathf.Exp(-lt * 9.0f);
                bool drumHit = (step % 2 == 0) || (step % 8 == 5);
                float drum = drumHit ? (Sin(Sweep(135f, 44f, lt, 0.14f)) * 0.58f + Noise(t, 0.20f)) * Mathf.Exp(-lt * 15f) : 0f;
                return (lead * 0.26f + bass * 0.22f + drum * 0.34f);
            });
            _bgmFinalBoss = gameObject.AddComponent<AudioSource>();
            _bgmFinalBoss.clip = bossClip; _bgmFinalBoss.loop = true; _bgmFinalBoss.volume = 0f; _bgmFinalBoss.Play();
        }

        public void SetCombatMusicIntensity(float target, string theme = null)
        {
            _targetCombatIntensity = Mathf.Clamp01(target);
            if (!string.IsNullOrEmpty(theme)) _activeTheme = theme;
            else if (target <= 0.05f) _activeTheme = "town";
        }

        private void Update()
        {
            if (_bgmExplore == null || _bgmCombat == null) return;
            float dt = Time.unscaledDeltaTime * 1.6f;
            _combatIntensity = Mathf.MoveTowards(_combatIntensity, _targetCombatIntensity, dt);
            float master = (Enabled ? 1f : 0f) * Mathf.Clamp01(BgmVolume);

            float tTown = (1f - _combatIntensity * 0.90f) * 0.28f * master;
            float tShrine = 0f, tVolc = 0f, tSnow = 0f, tBoss = 0f;
            if (_combatIntensity > 0.01f)
            {
                float cVol = _combatIntensity * 0.32f * master;
                if (_activeTheme == "volcano" || _activeTheme == "well") tVolc = cVol;
                else if (_activeTheme == "snow" || _activeTheme == "thunder") tSnow = cVol;
                else if (_activeTheme == "higanbana" || _activeTheme == "summit" || _activeTheme == "bossrush") tBoss = cVol;
                else tShrine = cVol;
            }
            _bgmExplore.volume   = Mathf.MoveTowards(_bgmExplore.volume, tTown, dt);
            _bgmCombat.volume    = Mathf.MoveTowards(_bgmCombat.volume, tShrine, dt);
            if (_bgmVolcano != null)   _bgmVolcano.volume   = Mathf.MoveTowards(_bgmVolcano.volume, tVolc, dt);
            if (_bgmSnow != null)      _bgmSnow.volume      = Mathf.MoveTowards(_bgmSnow.volume, tSnow, dt);
            if (_bgmFinalBoss != null) _bgmFinalBoss.volume = Mathf.MoveTowards(_bgmFinalBoss.volume, tBoss, dt);
        }

        public void Play(string id, float vol = 0.72f)
        {
            if (!Enabled || _src == null || SfxVolume <= 0.005f) return;
            if (_clips.TryGetValue(id, out var clip)) _src.PlayOneShot(clip, vol * Mathf.Clamp01(SfxVolume));
        }

        private delegate float SampleFn(float t, float dur);
        private delegate float LoopSampleFn(float t);

        private static AudioClip BuildClip(string name, float dur, SampleFn fn)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * dur));
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Clamp(fn(t, dur), -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildLoopTrack(string name, float dur, LoopSampleFn fn)
        {
            int count = Mathf.Max(1024, Mathf.RoundToInt(SampleRate * dur));
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Smooth 15ms loop crossfade envelope at ends to prevent clicks
                float edge = Mathf.Min(1f, Mathf.Min(t / 0.015f, (dur - t) / 0.015f));
                data[i] = Mathf.Clamp(fn(t) * edge, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sweep(float f0, float f1, float t, float dur)
        {
            float p = Mathf.Clamp01(t / Mathf.Max(0.001f, dur));
            return (f0 * t + 0.5f * (f1 - f0) * p * t);
        }

        private static float Sin(float cycles) => Mathf.Sin(cycles * Mathf.PI * 2f);
        private static float Tri(float cycles) => Mathf.Abs(((cycles % 1f) + 1f) % 1f * 4f - 2f) - 1f;
        private static float Saw(float cycles) => (((cycles % 1f) + 1f) % 1f) * 2f - 1f;
        private static float Sqr(float cycles) => ((((cycles % 1f) + 1f) % 1f) < 0.5f) ? 1f : -1f;
        private static float Env(float t, float d) => t < 0f || t > d ? 0f : Mathf.Pow(1f - t / d, 1.85f);

        private static float Noise(float t, float amp)
        {
            float s = Mathf.Sin(t * 48721.37f) * 43758.5453f;
            return ((s - Mathf.Floor(s)) * 2f - 1f) * amp;
        }
    }
}
