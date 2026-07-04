using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Optional metronome at target BPM to help players learn compression rhythm.
    /// Attach to GameManager or AudioSource object.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class CPRMetronome : MonoBehaviour
    {
        [SerializeField] private float targetBPM = 110f;
        [SerializeField] private AudioClip tickClip;
        [SerializeField] private bool playOnStart = true;

        private AudioSource audioSource;
        private float beatInterval;
        private float nextBeatTime;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            beatInterval = 60f / targetBPM;
            // Procedural clips are not serialised into the scene, so always (re)build at runtime.
            BuildTickClip();
        }

        private void Start()
        {
            nextBeatTime = Time.time + beatInterval;
        }

        private void Update()
        {
            if (!playOnStart || tickClip == null || audioSource == null)
                return;

            if (Time.time >= nextBeatTime)
            {
                audioSource.PlayOneShot(tickClip, 0.5f);
                nextBeatTime += beatInterval;
            }
        }

        private void BuildTickClip()
        {
            tickClip = AudioClip.Create("CPR_Tick", 2205, 1, 22050, false);
            var data = new float[tickClip.samples];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / 22050f;
                float env = Mathf.Exp(-t * 40f);
                data[i] = Mathf.Sin(t * 880f * Mathf.PI * 2f) * env * 0.35f;
            }
            tickClip.SetData(data, 0);
        }

        // Called by the scene builder at edit time; safe no-op-ish (clip is rebuilt at runtime in Awake).
        public void GenerateProceduralTick()
        {
            playOnStart = true;
            beatInterval = 60f / targetBPM;
            nextBeatTime = Time.time + beatInterval;
        }

        public void SetEnabled(bool enabled)
        {
            playOnStart = enabled;
            if (enabled)
                nextBeatTime = Time.time + beatInterval;
        }

        public void SetBPM(float bpm)
        {
            targetBPM = Mathf.Clamp(bpm, 60f, 180f);
            beatInterval = 60f / targetBPM;
        }
    }
}
