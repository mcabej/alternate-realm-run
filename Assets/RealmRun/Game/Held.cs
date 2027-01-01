using UnityEngine;
using UnityEngine.EventSystems;

namespace RealmRun
{
    /// <summary>When a press on it began.</summary>
    sealed class Held : MonoBehaviour, IPointerDownHandler
    {
        public float At;

        public void OnPointerDown(PointerEventData e) => At = Time.unscaledTime;
    }
}
