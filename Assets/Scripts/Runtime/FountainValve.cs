using System.Collections;
using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// The fountaineer's valve ("regard"). Verb: ACTIVATE.
    /// Turning the hand-wheel opens (or closes) the water supply of one fountain.
    /// Feedback: the wheel spins with a ratchet sound, the jets rise, the water sound starts,
    /// the floating marker disappears, the minimap icon turns blue and the UI confirms it.
    /// </summary>
    public class FountainValve : Interactable
    {
        public Fountain fountain;
        public Transform wheel;
        public GameObject floatingMarker;
        public Renderer minimapIcon;
        public Color iconOff = new Color(1f, 0.55f, 0.1f);
        public Color iconOn = new Color(0.3f, 0.8f, 1f);

        bool busy;
        AudioSource sfx;
        MaterialPropertyBlock mpb;

        public bool IsOpen => fountain && fountain.IsRunning;
        public override bool CanInteract => !busy && fountain != null;
        public override string ActionLabel => IsOpen ? "Close the valve" : "Open the valve";

        void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0.6f;
            sfx.volume = 0.7f;
            mpb = new MaterialPropertyBlock();
        }

        void Start() => RefreshVisuals();

        public override void Interact()
        {
            if (!CanInteract) return;
            StartCoroutine(Turn(!IsOpen));
        }

        IEnumerator Turn(bool open)
        {
            busy = true;
            sfx.PlayOneShot(ProceduralAudio.Ratchet);
            float t = 0, dur = 1.2f, total = open ? 720f : -720f;
            Quaternion start = wheel ? wheel.localRotation : Quaternion.identity;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, t / dur);
                if (wheel) wheel.localRotation = start * Quaternion.Euler(0, total * k, 0);
                yield return null;
            }
            fountain.SetRunning(open);
            RefreshVisuals();
            busy = false;
        }

        void RefreshVisuals()
        {
            bool open = IsOpen;
            if (floatingMarker) floatingMarker.SetActive(!open);
            if (minimapIcon)
            {
                minimapIcon.GetPropertyBlock(mpb);
                mpb.SetColor("_Color", open ? iconOn : iconOff);
                minimapIcon.SetPropertyBlock(mpb);
            }
        }
    }
}
