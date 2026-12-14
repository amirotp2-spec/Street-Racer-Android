using UnityEngine;

namespace StreetRacer
{
    /// <summary>Procedural audio palette avoids missing external media and keeps the project self-contained.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private AudioSource engineSource;
        private AudioSource musicSource;
        private AudioSource effectsSource;
        private AudioClip engineClip;
        private AudioClip musicClip;
        private AudioClip skidClip;
        private AudioClip crashClip;
        private VehicleController activeCar;
        private float settingsRefresh;

        public void Initialize()
        {
            engineClip = MakeEngineClip();
            musicClip = MakeMusicClip();
            skidClip = MakeNoiseClip("Tire Scrub", 0.55f, 0.28f, 330f);
            crashClip = MakeNoiseClip("Impact", 0.32f, 0.55f, 95f);

            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.clip = engineClip;
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.spatialBlend = 0f;
            engineSource.volume = 0f;
            engineSource.Play();

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = musicClip;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0.12f;
            musicSource.Play();

            effectsSource = gameObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake = false;
            effectsSource.spatialBlend = 0f;
            ApplySettings();
        }

        public void SetActiveCar(VehicleController car)
        {
            activeCar = car;
        }

        public void PlayCollision(float impactSpeed)
        {
            if (effectsSource == null || impactSpeed < 2.5f) return;
            effectsSource.PlayOneShot(crashClip, Mathf.Clamp01(impactSpeed / 20f) * 0.8f);
        }

        public void PlaySkid()
        {
            if (effectsSource != null && !effectsSource.isPlaying)
                effectsSource.PlayOneShot(skidClip, 0.36f);
        }

        public void PlayUi()
        {
            if (effectsSource != null)
                effectsSource.PlayOneShot(skidClip, 0.10f);
        }

        private void Update()
        {
            if (engineSource != null)
            {
                float speed = activeCar != null ? activeCar.SpeedKph : 0f;
                float max = activeCar != null ? Mathf.Max(1f, activeCar.MaxSpeedKph) : 240f;
                float fraction = Mathf.Clamp01(speed / max);
                float carTone = activeCar != null ? 1f + activeCar.VehicleIndex * 0.022f : 1f;
                engineSource.pitch = (0.68f + fraction * 1.55f) * carTone;
                float target = activeCar != null ? (0.16f + fraction * 0.18f) * PlayerProfile.SfxVolume : 0f;
                engineSource.volume = Mathf.MoveTowards(engineSource.volume, target, Time.unscaledDeltaTime * 0.3f);
                if (activeCar != null && activeCar.IsPlayer && DriverInput.Drift && speed > 40f)
                    PlaySkid();
            }

            settingsRefresh += Time.unscaledDeltaTime;
            if (settingsRefresh > 0.5f)
            {
                settingsRefresh = 0f;
                ApplySettings();
            }
        }

        private void ApplySettings()
        {
            float master = PlayerProfile.MasterVolume;
            AudioListener.volume = master;
            if (musicSource != null) musicSource.volume = PlayerProfile.MusicVolume * 0.18f;
            if (engineSource != null && activeCar == null) engineSource.volume = 0f;
            if (effectsSource != null) effectsSource.volume = PlayerProfile.SfxVolume;
        }

        private static AudioClip MakeEngineClip()
        {
            const int rate = 22050;
            const int seconds = 2;
            int count = rate * seconds;
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float modulation = 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * 2.2f * t);
                float value = Mathf.Sin(2f * Mathf.PI * 54f * t) * 0.34f +
                              Mathf.Sin(2f * Mathf.PI * 108f * t) * 0.22f +
                              Mathf.Sin(2f * Mathf.PI * 162f * t) * 0.12f +
                              Mathf.Sin(2f * Mathf.PI * 216f * t) * 0.07f;
                data[i] = Mathf.Clamp(value * modulation, -0.75f, 0.75f);
            }
            AudioClip clip = AudioClip.Create("Procedural Engine Loop", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeMusicClip()
        {
            const int rate = 22050;
            const int seconds = 8;
            int count = rate * seconds;
            float[] data = new float[count];
            float[] notes = { 110f, 130.81f, 164.81f, 196f, 220f, 164.81f, 146.83f, 196f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                int beat = Mathf.FloorToInt(t * 2f) % notes.Length;
                float note = notes[beat];
                float phase = t * 2f * Mathf.PI;
                float pulse = Mathf.Repeat(t * 2f, 1f) < 0.34f ? 1f : 0.18f;
                float pad = Mathf.Sin(phase * note) * 0.045f + Mathf.Sin(phase * note * 0.5f) * 0.026f;
                float pluck = Mathf.Sin(phase * note * 2f) * 0.06f * Mathf.Exp(-Mathf.Repeat(t * 2f, 1f) * 4f);
                float bass = Mathf.Sin(phase * 55f) * 0.045f;
                data[i] = (pad + pluck + bass) * pulse;
            }
            AudioClip clip = AudioClip.Create("Procedural Night Drive", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeNoiseClip(string clipName, float seconds, float amplitude, float centerFrequency)
        {
            const int rate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            float[] data = new float[count];
            uint seed = 0xC001D00Du;
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed >> 8) / 8388608f) - 1f;
                low = Mathf.Lerp(low, noise, Mathf.Clamp01(centerFrequency / rate * 6f));
                float envelope = Mathf.Sin(Mathf.PI * i / count);
                data[i] = low * amplitude * envelope;
            }
            AudioClip clip = AudioClip.Create(clipName, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            DestroyClip(engineClip);
            DestroyClip(musicClip);
            DestroyClip(skidClip);
            DestroyClip(crashClip);
        }

        private static void DestroyClip(AudioClip clip)
        {
            if (clip == null) return;
            if (Application.isPlaying) Destroy(clip);
            else DestroyImmediate(clip);
        }
    }
}
