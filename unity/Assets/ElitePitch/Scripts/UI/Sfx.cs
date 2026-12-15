// Elite Pitch — звуки, синтезированные кодом (без аудиофайлов), и вибрация
using UnityEngine;

namespace ElitePitch.UI
{
    public class Sfx : MonoBehaviour
    {
        AudioSource src;
        AudioClip click, whistle, longWhistle, goal, crowd, cheer, goalFor, goalAgainst, win, lose, draw, trophy, amb;
        AudioSource ambSrc;
        const int SR = 22050;

        public static bool SoundOn { get => PlayerPrefs.GetInt("ep_sound", 1) == 1; set => PlayerPrefs.SetInt("ep_sound", value ? 1 : 0); }
        public static bool VibroOn { get => PlayerPrefs.GetInt("ep_vibro", 1) == 1; set => PlayerPrefs.SetInt("ep_vibro", value ? 1 : 0); }

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false;
            click = Make("click", .045f, (t, i) => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Mathf.Exp(-t * 90) * .35f);
            whistle = Make("whistle", .42f, (t, i) => Whistle(t, .42f));
            longWhistle = Make("whistle3", 1.5f, (t, i) => t < .32f ? Whistle(t, .32f) : t < .62f ? Whistle(t - .38f, .22f) * (t > .38f ? 1 : 0) : Whistle(t - .7f, .8f) * (t > .7f ? 1 : 0));
            var rnd = new System.Random(7); float lp = 0, lp2 = 0;
            goal = Make("goal", 3.2f, (t, i) =>
            {
                float n = (float)(rnd.NextDouble() * 2 - 1); lp += (n - lp) * .08f; lp2 += (lp - lp2) * .2f;
                float env = Mathf.Clamp01(t / .25f) * Mathf.Clamp01((3.2f - t) / 1.6f);
                float swell = 1 + .25f * Mathf.Sin(2 * Mathf.PI * 3.1f * t) * Mathf.Sin(2 * Mathf.PI * .7f * t);
                return lp2 * 2.6f * env * swell;
            });
            float c1 = 0, c2 = 0;
            crowd = Make("crowd", 1.2f, (t, i) =>
            {
                float n = (float)(rnd.NextDouble() * 2 - 1); c1 += (n - c1) * .05f; c2 += (c1 - c2) * .15f;
                return c2 * 1.4f * Mathf.Clamp01(t / .2f) * Mathf.Clamp01((1.2f - t) / .6f);
            });
            cheer = Make("cheer", .7f, (t, i) =>
            {
                float f = 520 + 260 * Mathf.Floor(t / .14f); return Mathf.Sin(2 * Mathf.PI * f * t) * .22f * Mathf.Exp(-((t % .14f)) * 14);
            });

            // музыкальные фразы: (нота, начало, длительность)
            var roar = NoiseBuf(3.4f, .08f, .2f, 11);
            goalFor = Mix("goalFor", 3.4f, new[] { (72f, 0f, .16f), (76f, .15f, .16f), (79f, .3f, .16f), (84f, .45f, 1.1f), (76f, .45f, 1.1f), (79f, .45f, 1.1f) }, .2f, roar, 1.1f, true);
            var groan = NoiseBuf(2.4f, .03f, .1f, 23);
            goalAgainst = Mix("goalAgainst", 2.4f, new[] { (64f, .1f, .45f), (63f, .55f, .45f), (62f, 1.0f, 1.0f) }, .16f, groan, .9f, false);
            win = Mix("win", 2.2f, new[] { (67f, 0f, .14f), (72f, .14f, .14f), (76f, .28f, .14f), (79f, .42f, .3f), (76f, .72f, .14f), (79f, .86f, 1.2f), (84f, .86f, 1.2f), (72f, .86f, 1.2f) }, .2f, null, 0, true);
            lose = Mix("lose", 2.6f, new[] { (55f, 0f, .5f), (54f, .55f, .5f), (53f, 1.1f, .5f), (52f, 1.65f, .95f) }, .2f, null, 0, false);
            draw = Mix("draw", 1.3f, new[] { (72f, 0f, .3f), (67f, .32f, .8f), (64f, .32f, .8f) }, .16f, null, 0, true);
            var cheerBuf = NoiseBuf(4.2f, .07f, .2f, 31);
            trophy = Mix("trophy", 4.2f, new[] { (60f, 0f, .2f), (64f, .2f, .2f), (67f, .4f, .2f), (72f, .6f, .5f), (67f, 1.1f, .2f), (72f, 1.3f, .2f), (76f, 1.5f, .2f), (79f, 1.7f, 1.8f), (84f, 1.7f, 1.8f), (72f, 1.7f, 1.8f), (76f, 1.7f, 1.8f) }, .17f, cheerBuf, .7f, true);
            var ambBuf = NoiseBuf(6f, .04f, .12f, 41, false);
            amb = AudioClip.Create("amb", ambBuf.Length, 1, SR, false); amb.SetData(ambBuf, 0);
            ambSrc = gameObject.AddComponent<AudioSource>(); ambSrc.loop = true; ambSrc.playOnAwake = false; ambSrc.clip = amb; ambSrc.volume = .35f;
        }

        static float Whistle(float t, float len)
        {
            if (t < 0 || t > len) return 0;
            float trill = .55f + .45f * Mathf.Sin(2 * Mathf.PI * 34 * t);
            float env = Mathf.Clamp01(t / .02f) * Mathf.Clamp01((len - t) / .05f);
            float f = 2950 + 40 * Mathf.Sin(2 * Mathf.PI * 34 * t);
            return (Mathf.Sin(2 * Mathf.PI * f * t) * .7f + Mathf.Sin(2 * Mathf.PI * f * 2 * t) * .12f) * trill * env * .32f;
        }

        static float Midi(float n) => 440f * Mathf.Pow(2, (n - 69) / 12f);

        /// Шум трибун: отфильтрованный шум с волнами громкости; env — огибающая «нарастание → затухание»
        float[] NoiseBuf(float len, float k1, float k2, int seed, bool env = true)
        {
            int n = (int)(SR * len); var d = new float[n]; var r = new System.Random(seed); float a = 0, b = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float x = (float)(r.NextDouble() * 2 - 1);
                a += (x - a) * k1; b += (a - b) * k2;
                float e = env ? Mathf.Clamp01(t / .3f) * Mathf.Clamp01((len - t) / (len * .55f)) : 1f;
                float sw = 1 + .3f * Mathf.Sin(2 * Mathf.PI * (env ? 2.7f : .35f) * t) * Mathf.Sin(2 * Mathf.PI * .6f * t);
                d[i] = b * 3.2f * e * sw;
            }
            if (!env) { int fade = SR / 4; for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[i] = d[i] * k + d[n - fade + i] * (1 - k); } System.Array.Resize(ref d, n - fade); }
            return d;
        }

        /// Синтез «медных» нот (несколько гармоник, вибрато) поверх шума трибун
        AudioClip Mix(string name, float len, (float note, float start, float dur)[] notes, float vol, float[] noise, float noiseVol, bool bright)
        {
            int n = (int)(SR * len); var d = new float[n];
            foreach (var nt in notes)
            {
                float f = Midi(nt.note); int s0 = (int)(nt.start * SR), s1 = Mathf.Min(n, (int)((nt.start + nt.dur + .25f) * SR));
                for (int i = s0; i < s1; i++)
                {
                    float t = (i - s0) / (float)SR;
                    float env = Mathf.Clamp01(t / .025f) * (t < nt.dur ? 1f - .25f * (t / Mathf.Max(.01f, nt.dur)) : Mathf.Exp(-(t - nt.dur) * 14));
                    float vib = 1 + .004f * Mathf.Sin(2 * Mathf.PI * 5.5f * t) * Mathf.Clamp01(t / .2f);
                    float ph = 2 * Mathf.PI * f * vib * t; float v = 0;
                    int H = bright ? 7 : 4;
                    for (int h = 1; h <= H; h++) v += Mathf.Sin(ph * h) / (h * (bright ? 1f : 1.6f));
                    d[i] += v * env * vol;
                }
            }
            if (noise != null) for (int i = 0; i < Mathf.Min(n, noise.Length); i++) d[i] += noise[i] * noiseVol;
            float peak = 0; foreach (var x in d) peak = Mathf.Max(peak, Mathf.Abs(x)); if (peak > .95f) for (int i = 0; i < n; i++) d[i] *= .95f / peak;
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }

        AudioClip Make(string name, float len, System.Func<float, int, float> f)
        {
            int n = (int)(SR * len); var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)SR, i), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(data, 0); return c;
        }

        void Play(AudioClip c, float vol = 1f) { if (SoundOn && c != null) src.PlayOneShot(c, vol); }
        public void Click() => Play(click, .6f);
        public void Whistle() => Play(whistle, .8f);
        public void FinalWhistle() => Play(longWhistle, .8f);
        public void Goal() { Play(goal, 1f); Vibrate(); }
        public void Crowd() => Play(crowd, .7f);
        public void Cheer() => Play(cheer, .7f);
        public void GoalFor() { Play(goalFor, 1f); Vibrate(); }
        public void GoalAgainst() { Play(goalAgainst, .9f); }
        public void Win() => Play(win, .9f);
        public void Lose() => Play(lose, .8f);
        public void Draw() => Play(draw, .8f);
        public void Trophy() { Play(trophy, 1f); Vibrate(); }
        public void Ambience(bool on)
        {
            if (ambSrc == null) return;
            if (on && SoundOn) { if (!ambSrc.isPlaying) ambSrc.Play(); }
            else ambSrc.Stop();
        }

        public static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (VibroOn) Handheld.Vibrate();
#endif
        }
    }
}
