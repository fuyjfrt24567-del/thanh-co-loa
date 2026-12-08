using System;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Tổng hợp âm thanh bằng code (không cần file âm thanh): hiệu ứng bắn, nổ, tiếng trống,
    /// và một vòng nhạc nền ngũ cung mang âm hưởng dân gian.
    /// </summary>
    public static class SoundSynth
    {
        const int Rate = 44100;

        static AudioClip Make(string name, float seconds, Func<float, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = sample((float)i / Rate);
            ApplyFades(data, 0.005f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void ApplyFades(float[] d, float fadeSec)
        {
            int f = Mathf.Min(d.Length / 2, (int)(fadeSec * Rate));
            for (int i = 0; i < f; i++)
            {
                float k = (float)i / f;
                d[i] *= k;
                d[d.Length - 1 - i] *= k;
            }
        }

        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);

        static uint seed = 12345;
        static float Noise()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed / (float)uint.MaxValue) * 2f - 1f;
        }

        // Pha dao động tích luỹ để quét tần số mượt mà
        static AudioClip Sweep(string name, float sec, float f0, float f1, float decay, float noiseMix = 0f, bool square = false)
        {
            double phase = 0;
            return Make(name, sec, t =>
            {
                float f = Mathf.Lerp(f0, f1, t / sec);
                phase += 2 * Math.PI * f / Rate;
                float s = (float)Math.Sin(phase);
                if (square) s = Mathf.Sign(s) * 0.6f;
                s = Mathf.Lerp(s, Noise(), noiseMix);
                return s * Env(t, 0.004f, decay) * 0.8f;
            });
        }

        public static AudioClip Arrow() => Make("sfx_arrow", 0.16f, t =>
        {
            float lp = Noise();
            return lp * Env(t, 0.002f, 0.035f) * 0.45f + Mathf.Sin(2 * Mathf.PI * 1800 * t) * Env(t, 0.001f, 0.02f) * 0.2f;
        });

        public static AudioClip Bolt() => Sweep("sfx_bolt", 0.3f, 220, 90, 0.08f, 0.35f);

        public static AudioClip Catapult()
        {
            float lp = 0;
            return Make("sfx_catapult", 0.35f, t => { lp += (Noise() - lp) * 0.08f; return lp * Env(t, 0.01f, 0.1f) * 2.2f; });
        }

        public static AudioClip Impact()
        {
            float lp = 0;
            return Make("sfx_impact", 0.6f, t =>
            {
                lp += (Noise() - lp) * 0.05f;
                return (lp * 2.5f + Mathf.Sin(2 * Mathf.PI * 55 * t) * 0.6f) * Env(t, 0.003f, 0.16f);
            });
        }

        /// <summary>Tiếng trống đồng: âm trầm + vang kim loại.</summary>
        public static AudioClip Drum() => Make("sfx_drum", 0.9f, t =>
        {
            float body = Mathf.Sin(2 * Mathf.PI * (70 + 40 * Mathf.Exp(-t * 20)) * t) * Env(t, 0.002f, 0.22f);
            float ring = (Mathf.Sin(2 * Mathf.PI * 523 * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 787 * t) * 0.2f + Mathf.Sin(2 * Mathf.PI * 1210 * t) * 0.1f) * Env(t, 0.002f, 0.35f);
            return (body * 0.9f + ring * 0.35f) * 0.8f;
        });

        public static AudioClip Hit() => Make("sfx_hit", 0.08f, t => Noise() * Env(t, 0.001f, 0.02f) * 0.5f);

        public static AudioClip EnemyDie() => Sweep("sfx_die", 0.25f, 420, 140, 0.07f, 0.2f, true);

        public static AudioClip Coin()
        {
            double phase = 0;
            return Make("sfx_coin", 0.22f, t =>
            {
                float f = t < 0.07f ? 988 : 1319;
                phase += 2 * Math.PI * f / Rate;
                return (float)Math.Sin(phase) * Env(t, 0.002f, 0.08f) * 0.45f;
            });
        }

        public static AudioClip Build()
        {
            float lp = 0;
            return Make("sfx_build", 0.4f, t =>
            {
                lp += (Noise() - lp) * 0.15f;
                float knock = Mathf.Sin(2 * Mathf.PI * 180 * t) * Env(t, 0.002f, 0.05f);
                float knock2 = t > 0.12f ? Mathf.Sin(2 * Mathf.PI * 240 * (t - 0.12f)) * Env(t - 0.12f, 0.002f, 0.05f) : 0;
                return (knock + knock2) * 0.6f + lp * Env(t, 0.01f, 0.1f) * 0.6f;
            });
        }

        public static AudioClip Sell() => Sweep("sfx_sell", 0.25f, 700, 350, 0.1f);

        public static AudioClip CastleHit()
        {
            float lp = 0;
            return Make("sfx_castle", 0.7f, t =>
            {
                lp += (Noise() - lp) * 0.04f;
                return (lp * 3f + Mathf.Sin(2 * Mathf.PI * 45 * t)) * Env(t, 0.005f, 0.2f) * 0.7f;
            });
        }

        public static AudioClip Click() => Make("sfx_click", 0.03f, t => Noise() * Env(t, 0.001f, 0.008f) * 0.5f + Mathf.Sin(2 * Mathf.PI * 2200 * t) * Env(t, 0.001f, 0.01f) * 0.2f);

        public static AudioClip Error() => Make("sfx_error", 0.22f, t => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 140 * t)) * 0.25f * Env(t, 0.003f, 0.1f));

        /// <summary>Tiếng tù và báo đợt quân mới (hợp âm răng cưa).</summary>
        public static AudioClip Horn() => Make("sfx_horn", 1.4f, t =>
        {
            float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1.4f - t) / 0.4f);
            float s = 0;
            foreach (var f in new[] { 196f, 294f, 392f })
                s += (2f * Mathf.Repeat(f * t + Mathf.Sin(t * 30) * 0.002f, 1f) - 1f) * 0.18f;
            return s * env;
        });

        /// <summary>Nhạc hiệu thắng / thua.</summary>
        public static AudioClip Sting(bool win)
        {
            float[] notes = win ? new[] { 523f, 659f, 784f, 1047f } : new[] { 392f, 349f, 311f, 262f };
            float step = win ? 0.13f : 0.22f;
            return Make(win ? "sfx_win" : "sfx_lose", step * notes.Length + 0.8f, t =>
            {
                float s = 0;
                for (int i = 0; i < notes.Length; i++)
                {
                    float lt = t - i * step;
                    if (lt < 0) continue;
                    float k = i == notes.Length - 1 ? 0.5f : 0.18f;
                    s += (Mathf.Sin(2 * Mathf.PI * notes[i] * lt) + 0.3f * Mathf.Sin(4 * Mathf.PI * notes[i] * lt)) * Env(lt, 0.005f, k);
                }
                return s * 0.35f;
            });
        }

        /// <summary>
        /// Vòng nhạc nền 16 giây: nền âm trầm (drone) + giai điệu đàn gảy theo thang ngũ cung
        /// (Cung - Thương - Giốc - Chuỷ - Vũ) + nhịp trống nhẹ.
        /// </summary>
        public static AudioClip Music()
        {
            const float bpm = 84f, beat = 60f / bpm;
            const int bars = 8;
            float length = bars * 4 * beat;
            float[] scale = { 220f, 247.5f, 275f, 330f, 371.25f, 440f, 495f, 550f, 660f };
            int[] melody = { 5, -1, 4, 3, 2, -1, 3, -1, 0, -1, 2, 3, 4, -1, -1, -1,
                             5, 6, 5, 4, 3, -1, 2, -1, 3, -1, 2, 0, 1, -1, -1, -1,
                             7, -1, 6, 5, 4, -1, 5, -1, 3, -1, 4, 3, 2, -1, 3, -1,
                             2, 3, 2, 1, 0, -1, 1, 2, 0, -1, -1, -1, -1, -1, -1, -1 };
            float[] roots = { 110f, 110f, 82.5f, 98f, 110f, 110f, 82.5f, 110f };
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                int bar = Mathf.Min(bars - 1, (int)(t / (4 * beat)));
                float root = roots[bar];
                // drone
                float s = (Mathf.Sin(2 * Mathf.PI * root * t) * 0.16f + Mathf.Sin(2 * Mathf.PI * root * 1.5f * t) * 0.07f)
                          * (0.85f + 0.15f * Mathf.Sin(t * 0.8f));
                // giai điệu nốt móc đơn (2 nốt mỗi phách)
                float eighth = beat / 2f;
                int gi = (int)(t / eighth);
                // tìm nốt gần nhất đang còn ngân (nốt nghỉ = -1)
                for (int back = 0; back < 4; back++)
                {
                    int k = gi - back;
                    if (k < 0) break;
                    int note = melody[k % melody.Length];
                    if (note < 0) continue;
                    float lt = t - k * eighth;
                    float f = scale[note];
                    float pluck = Mathf.Sin(2 * Mathf.PI * f * lt) + 0.35f * Mathf.Sin(4 * Mathf.PI * f * lt) + 0.12f * Mathf.Sin(6 * Mathf.PI * f * lt);
                    s += pluck * Env(lt, 0.004f, 0.35f) * 0.17f;
                    break;
                }
                // trống nhẹ ở phách 1 và 3
                float bt = t % (2 * beat);
                s += Mathf.Sin(2 * Mathf.PI * (60 + 50 * Mathf.Exp(-bt * 25)) * bt) * Env(bt, 0.002f, 0.12f) * 0.22f;
                lp += (Noise() - lp) * 0.02f;
                s += lp * 0.03f;
                data[i] = s;
            }
            ApplyFades(data, 0.01f);
            var clip = AudioClip.Create("music_loop", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Âm nền môi trường: gió nhẹ.</summary>
        public static AudioClip Ambience()
        {
            float lp = 0, lp2 = 0;
            return Make("amb_wind", 8f, t =>
            {
                lp += (Noise() - lp) * 0.01f;
                lp2 += (lp - lp2) * 0.05f;
                return lp2 * 4f * (0.7f + 0.3f * Mathf.Sin(t * Mathf.PI * 2 / 8f));
            });
        }
    }
}
