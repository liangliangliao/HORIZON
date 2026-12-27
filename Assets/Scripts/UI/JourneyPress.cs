using Horizon.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon.UI
{
    // This handles only anticipation. A normal Button click remains the sole commit.
    [RequireComponent(typeof(Button))]
    public sealed class JourneyPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public JourneyGraphic Scene;
        public JourneyBeat Beat;
        public FutureAim Aim;
        public Text Hint;
        private string original;
        private PointerEventData active;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || Scene == null ||
                !GetComponent<Button>().IsInteractable()) return;
            if (active != null || !Scene.Hold(this, Beat, Aim))
            {
                e.eligibleForClick = false;
                return;
            }
            active = e;
            if (Hint != null)
            {
                original = Hint.text;
                Hint.text = Beat == JourneyBeat.Cast ? "松手投射 · 移开取消" : "松手迈步 · 移开取消";
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e == active) End(false);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (e == active) End(true);
        }

        private void OnDisable() => End(true);
        private void OnApplicationFocus(bool focus) { if (!focus) End(true); }

        private void End(bool cancel)
        {
            if (active == null) return;
            if (cancel) active.eligibleForClick = false;
            active = null;
            if (Hint != null) Hint.text = original;
            if (Scene != null) Scene.Release(this);
        }
    }
}
