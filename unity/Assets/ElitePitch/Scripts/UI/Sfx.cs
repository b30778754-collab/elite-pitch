// Elite Pitch — звуки, синтезированные кодом (без аудиофайлов), и вибрация
using UnityEngine;

namespace ElitePitch.UI
{
    public class Sfx : MonoBehaviour
    {
        AudioSource src;
        AudioClip click, whistle, longWhistle, goal, crowd, cheer;
        const int SR = 44100;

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
        }

        static float Whistle(float t, float len)
        {
            if (t < 0 || t > len) return 0;
            float trill = .55f + .45f * Mathf.Sin(2 * Mathf.PI * 34 * t);
            float env = Mathf.Clamp01(t / .02f) * Mathf.Clamp01((len - t) / .05f);
            float f = 2950 + 40 * Mathf.Sin(2 * Mathf.PI * 34 * t);
            return (Mathf.Sin(2 * Mathf.PI * f * t) * .7f + Mathf.Sin(2 * Mathf.PI * f * 2 * t) * .12f) * trill * env * .32f;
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

        public static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (VibroOn) Handheld.Vibrate();
#endif
        }
    }
}
