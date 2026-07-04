using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// All game audio, generated procedurally at runtime (no .wav files):
    /// a soft thump per compression, a bright click when depth is correct, and
    /// success / fail stingers at the end of a session.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class CPRAudioManager : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip thump;
        private AudioClip click;
        private AudioClip success;
        private AudioClip fail;

        private CompressionController controller;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;

            thump = BuildTone("thump", new[] { 140f, 90f }, 0.16f, 28f, 0.5f);
            click = BuildTone("click", new[] { 1300f }, 0.05f, 60f, 0.35f);
            success = BuildSequence("success", new[] { 660f, 880f, 1320f }, 0.12f);
            fail = BuildSequence("fail", new[] { 320f, 220f, 160f }, 0.14f);
        }

        private void Start()
        {
            controller = CPRObjectFinder.FindFirst<CompressionController>();
            if (controller != null)
                controller.OnCompressionPerformed += HandleCompression;

            if (CPRGameManager.Instance != null)
                CPRGameManager.Instance.OnSessionCompleted += HandleSessionCompleted;
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.OnCompressionPerformed -= HandleCompression;

            if (CPRGameManager.Instance != null)
                CPRGameManager.Instance.OnSessionCompleted -= HandleSessionCompleted;
        }

        private void HandleCompression(CompressionResult result)
        {
            source.PlayOneShot(thump, 0.9f);
            if (result.DepthValid)
                source.PlayOneShot(click, 0.6f);
        }

        private void HandleSessionCompleted()
        {
            bool passed = CPRGameManager.Instance != null &&
                          CPRGameManager.Instance.CurrentState == GameState.Completed;
            source.PlayOneShot(passed ? success : fail, 0.8f);
        }

        private static AudioClip BuildTone(string name, float[] freqs, float duration, float decay, float volume)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-t * decay);
                float v = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    v += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                data[i] = (v / freqs.Length) * env * volume;
            }

            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSequence(string name, float[] notes, float noteDuration)
        {
            int sampleRate = 44100;
            int perNote = Mathf.CeilToInt(sampleRate * noteDuration);
            int samples = perNote * notes.Length;
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            var data = new float[samples];

            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-t * 10f) * (1f - Mathf.Exp(-t * 80f));
                    data[n * perNote + i] = Mathf.Sin(2f * Mathf.PI * notes[n] * t) * env * 0.4f;
                }
            }

            clip.SetData(data, 0);
            return clip;
        }
    }
}
