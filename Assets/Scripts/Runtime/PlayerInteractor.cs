using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// Looks for an interactable in the centre of the view (reticle) and triggers it
    /// with E or a left click.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera viewCamera;
        public float reach = 4f;
        public LayerMask mask = ~0;

        public Interactable Current { get; private set; }
        public bool InputEnabled { get; set; }
        public event System.Action<Interactable> Interacted;

        void Update()
        {
            Interactable found = null;
            if (InputEnabled && viewCamera)
            {
                var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
                if (Physics.Raycast(ray, out var hit, reach, mask, QueryTriggerInteraction.Ignore))
                    found = hit.collider.GetComponentInParent<Interactable>();
            }

            if (found != Current)
            {
                if (Current) Current.SetHighlighted(false);
                Current = found;
                if (Current) Current.SetHighlighted(true);
            }

            if (Current && InputEnabled && Current.CanInteract &&
                (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)))
            {
                Current.Interact();
                Interacted?.Invoke(Current);
            }
        }
    }
}
