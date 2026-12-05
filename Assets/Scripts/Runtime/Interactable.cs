using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// Base class for anything the visitor can act on. Handles hover highlighting
    /// by swapping the renderers' materials for a glowing variant.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string displayName = "Object";
        public Renderer[] highlightRenderers;
        public Material highlightMaterial;

        Material[][] originals;
        bool highlighted;

        public abstract string ActionLabel { get; }
        public virtual bool CanInteract => true;
        public abstract void Interact();

        public void SetHighlighted(bool on)
        {
            if (on == highlighted || highlightMaterial == null || highlightRenderers == null) return;
            highlighted = on;
            if (originals == null)
            {
                originals = new Material[highlightRenderers.Length][];
                for (int i = 0; i < highlightRenderers.Length; i++)
                    originals[i] = highlightRenderers[i] ? highlightRenderers[i].sharedMaterials : null;
            }
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                var r = highlightRenderers[i];
                if (!r) continue;
                if (on)
                {
                    var mats = new Material[originals[i].Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = highlightMaterial;
                    r.sharedMaterials = mats;
                }
                else r.sharedMaterials = originals[i];
            }
        }
    }
}
