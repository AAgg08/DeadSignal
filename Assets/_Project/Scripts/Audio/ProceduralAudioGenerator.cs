using UnityEngine;

namespace DeadSignal.Audio
{
    /// <summary>
    /// Synthesizes procedural AudioClips at runtime using AudioClip.Create
    /// so Dead Signal requires zero external audio assets.
    /// </summary>
    public static class ProceduralAudioGenerator
    {
        private const int SampleRate = 44100;

        public static AudioClip CreateFootstepClip(string name = "Proc_Footstep")
        {
            const float duration = 0.14f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(104729);
            float filtered = 0f;
            const float alpha = 0.16f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 28f) * Mathf.Clamp01(t / 0.004f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtered += alpha * (white - filtered);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 48f, t / duration) * t) * 0.45f;
                data[i] = Mathf.Clamp((filtered * 1.15f + thud) * env, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateTensionDroneClip(string name = "Proc_TensionDrone")
        {
            const float duration = 6.0f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            // Integer cycle counts over 6.0s guarantee a seamless loop.
            const float freqA = 42f;
            const float freqB = 63f;
            const float modFreq = 0.5f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float lfo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * modFreq * t);
                float subA = Mathf.Sin(2f * Mathf.PI * freqA * t) * 0.45f;
                float subB = Mathf.Sin(2f * Mathf.PI * freqB * t + 0.35f) * 0.22f;
                float overtone = Mathf.Sin(2f * Mathf.PI * 126f * t) * 0.05f * lfo;
                data[i] = Mathf.Clamp((subA + subB) * lfo + overtone, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateHeartbeatClip(string name = "Proc_Heartbeat")
        {
            const float duration = 0.9f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float lub = PulseThump(t, 0.02f, 58f, 38f, 16f, 0.85f);
                float dub = PulseThump(t, 0.24f, 66f, 44f, 20f, 0.62f);
                data[i] = Mathf.Clamp(lub + dub, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateJumpscareStingClip(string name = "Proc_JumpscareSting")
        {
            const float duration = 0.88f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(8191);
            float phase1 = 0f;
            float phase2 = 0f;
            float phase3 = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = t / duration;

                float attack = Mathf.Clamp01(t / 0.012f);
                float tail = Mathf.Pow(Mathf.Clamp01(1f - norm), 1.65f);
                float env = attack * tail;

                float f1 = Mathf.Lerp(210f, 145f, norm);
                float f2 = Mathf.Lerp(311f, 198f, norm); // dissonant cluster
                float f3 = Mathf.Lerp(622f, 94f, Mathf.Pow(norm, 0.7f));

                phase1 += f1 / SampleRate;
                phase2 += f2 / SampleRate;
                phase3 += f3 / SampleRate;

                float saw1 = 2f * (phase1 - Mathf.Floor(phase1 + 0.5f));
                float saw2 = 2f * (phase2 - Mathf.Floor(phase2 + 0.5f));
                float sineDrop = Mathf.Sin(2f * Mathf.PI * phase3);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

                float raw = (saw1 * 0.30f + saw2 * 0.28f + sineDrop * 0.35f + noise * 0.42f) * env;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(raw * 1.85), -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateRadioStaticClip(string name = "Proc_RadioStatic")
        {
            const float duration = 2.0f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(31337);
            float lp = 0f;
            float prev = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Simple band-limited texture with subtle amplitude crackles.
                lp += 0.28f * (white - lp);
                float hp = lp - prev * 0.85f;
                prev = lp;

                float crackle = rng.NextDouble() > 0.996 ? (float)(rng.NextDouble() * 1.8 - 0.9) : 0f;
                float flutter = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 3.0f * t);
                data[i] = Mathf.Clamp((hp * 0.48f * flutter) + crackle * 0.65f, -1f, 1f);
            }

            // Short crossfade at seam for clean looping.
            int fadeSamples = Mathf.Min(1024, length / 16);
            for (int i = 0; i < fadeSamples; i++)
            {
                float w = (float)i / fadeSamples;
                data[length - fadeSamples + i] = Mathf.Lerp(data[length - fadeSamples + i], data[i], w);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateDoorClankClip(string name = "Proc_DoorClank")
        {
            const float duration = 0.45f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(2221);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float impactEnv = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t / 0.003f);
                float body =
                    Mathf.Sin(2f * Mathf.PI * 128f * t) * 0.45f +
                    Mathf.Sin(2f * Mathf.PI * 293f * t) * 0.25f +
                    Mathf.Sin(2f * Mathf.PI * 467f * t) * 0.16f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 32f) * 0.55f;
                data[i] = Mathf.Clamp((body + noise) * impactEnv, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateLockerLatchClip(string name = "Proc_LockerLatch")
        {
            const float duration = 0.26f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(9091);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float click1 = Mathf.Exp(-Mathf.Abs(t - 0.015f) * 140f) * Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.55f;
                float click2 = t >= 0.09f ? Mathf.Exp(-(t - 0.09f) * 28f) * (Mathf.Sin(2f * Mathf.PI * 410f * t) * 0.4f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f) : 0f;
                data[i] = Mathf.Clamp(click1 + click2, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateVentGratePopClip(string name = "Proc_VentGratePop")
        {
            const float duration = 0.55f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(5519);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float pop = Mathf.Exp(-t * 16f) * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(540f, 180f, t / duration) * t) * 0.55f;
                float rattle = t > 0.06f ? Mathf.Exp(-(t - 0.06f) * 9f) * Mathf.Sin(2f * Mathf.PI * 24f * t) * (float)(rng.NextDouble() * 2.0 - 1.0) * 0.4f : 0f;
                float ring = Mathf.Exp(-t * 7f) * Mathf.Sin(2f * Mathf.PI * 980f * t) * 0.14f;
                data[i] = Mathf.Clamp(pop + rattle + ring, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreatePowerCellChimeClip(string name = "Proc_PowerCellChime")
        {
            const float duration = 0.72f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float tone1 = Mathf.Exp(-t * 6.5f) * Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.42f;
                float tone2 = t >= 0.11f ? Mathf.Exp(-(t - 0.11f) * 5.2f) * Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.36f : 0f;
                float hum = Mathf.Exp(-t * 3.8f) * Mathf.Sin(2f * Mathf.PI * 261.63f * t) * 0.18f;
                data[i] = Mathf.Clamp((tone1 + tone2 + hum) * Mathf.Clamp01(t / 0.006f), -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateFlashlightClickClip(string name = "Proc_FlashlightClick")
        {
            const float duration = 0.055f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(773);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 110f);
                float tone = Mathf.Sin(2f * Mathf.PI * 1950f * t) * 0.45f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.55f;
                data[i] = Mathf.Clamp((tone + noise) * env, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateStalkerFootstepClip(string name = "Proc_StalkerFootstep")
        {
            const float duration = 0.24f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(49157);
            float lp = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t / 0.005f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 32f, t / duration) * t) * 0.72f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.09f * (white - lp);
                float clang = Mathf.Sin(2f * Mathf.PI * 214f * t) * Mathf.Exp(-t * 24f) * 0.22f;
                data[i] = Mathf.Clamp((sub + lp * 0.9f + clang) * env, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateStalkerAlertClip(string name = "Proc_StalkerAlert")
        {
            const float duration = 0.42f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];

            System.Random rng = new System.Random(6199);
            float p1 = 0f;
            float p2 = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = t / duration;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Pow(1f - norm, 1.5f);
                float f1 = Mathf.Lerp(175f, 260f, norm);
                float f2 = Mathf.Lerp(263f, 370f, norm);
                p1 += f1 / SampleRate;
                p2 += f2 / SampleRate;
                float saw1 = 2f * (p1 - Mathf.Floor(p1 + 0.5f));
                float saw2 = 2f * (p2 - Mathf.Floor(p2 + 0.5f));
                float rasp = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                float raw = (saw1 * 0.35f + saw2 * 0.25f + rasp) * env;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(raw * 1.45), -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateMetalBangClip(string name = "Proc_MetalBang")
        {
            const float duration = 0.75f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            System.Random rng = new System.Random(18233);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 6.5f) * Mathf.Clamp01(t / 0.002f);
                float ring =
                    Mathf.Sin(2f * Mathf.PI * 168f * t) * 0.42f +
                    Mathf.Sin(2f * Mathf.PI * 377f * t) * 0.30f +
                    Mathf.Sin(2f * Mathf.PI * 641f * t) * 0.22f +
                    Mathf.Sin(2f * Mathf.PI * 1120f * t) * 0.12f;
                float burst = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 28f) * 0.65f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh((ring * env + burst) * 1.4), -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateVentRattleClip(string name = "Proc_VentRattle")
        {
            const float duration = 0.90f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            System.Random rng = new System.Random(44201);
            float bp = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t * 2.6f);
                float rattleMod = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 9.5f * t)), 1.6f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                bp += 0.35f * (white - bp);
                float tone = Mathf.Sin(2f * Mathf.PI * 290f * t) * 0.24f;
                data[i] = Mathf.Clamp((bp * 0.95f + tone) * rattleMod * env, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateLockerBangClip(string name = "Proc_LockerBang")
        {
            const float duration = 0.55f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            System.Random rng = new System.Random(55901);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float hit1 = PulseMetal(t, 0.00f, 112f, 240f, 11f, 0.8f, rng);
                float hit2 = PulseMetal(t, 0.16f, 118f, 255f, 13f, 0.48f, rng);
                data[i] = Mathf.Clamp(hit1 + hit2, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        public static AudioClip CreateDistantFootstepClip(string name = "Proc_DistantFootstep")
        {
            const float duration = 0.65f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            System.Random rng = new System.Random(71993);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float s1 = PulseThump(t, 0.01f, 92f, 44f, 18f, 0.72f);
                float s2 = PulseThump(t, 0.36f, 88f, 42f, 18f, 0.52f);
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.08f * Mathf.Exp(-t * 8f);
                data[i] = Mathf.Clamp(s1 + s2 + grit, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        private static float PulseMetal(float t, float startTime, float f1, float f2, float decay, float amp, System.Random rng)
        {
            if (t < startTime)
            {
                return 0f;
            }
            float lt = t - startTime;
            float env = Mathf.Clamp01(lt / 0.003f) * Mathf.Exp(-lt * decay);
            float tone = Mathf.Sin(2f * Mathf.PI * f1 * lt) * 0.6f + Mathf.Sin(2f * Mathf.PI * f2 * lt) * 0.32f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-lt * 34f) * 0.45f;
            return (tone + noise) * env * amp;
        }

        private static float PulseThump(float t, float startTime, float startFreq, float endFreq, float decay, float amplitude)
        {
            if (t < startTime)
            {
                return 0f;
            }

            float localT = t - startTime;
            float env = Mathf.Clamp01(localT / 0.008f) * Mathf.Exp(-localT * decay);
            float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Clamp01(localT * 6f));
            return Mathf.Sin(2f * Mathf.PI * freq * localT) * env * amplitude;
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
