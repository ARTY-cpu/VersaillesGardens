using UnityEngine;

namespace Versailles
{
    /// <summary>A fountain made of several jets, with a looping 3D water sound.</summary>
    public class Fountain : MonoBehaviour
    {
        public string displayName = "Fountain";
        public FountainJet[] jets;
        public float soundVolume = 0.8f;

        AudioSource source;
        float level;
        public bool IsRunning { get; private set; }

        void Awake()
        {
            if (jets == null || jets.Length == 0) jets = GetComponentsInChildren<FountainJet>(true);
            source = gameObject.AddComponent<AudioSource>();
            source.clip = ProceduralAudio.Water;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = 70f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            source.playOnAwake = false;
        }

        void Start() => GrandesEauxManager.Register(this);

        public void SetRunning(bool on)
        {
            IsRunning = on;
            foreach (var j in jets) if (j) j.SetOn(on);
            if (on && !source.isPlaying) { source.timeSamples = Random.Range(0, source.clip.samples); source.Play(); }
            GrandesEauxManager.NotifyChanged(this);
        }

        void Update()
        {
            level = Mathf.MoveTowards(level, IsRunning ? 1f : 0f, Time.deltaTime / 2f);
            source.volume = level * soundVolume;
            if (level <= 0f && source.isPlaying) source.Stop();
        }
    }
}
