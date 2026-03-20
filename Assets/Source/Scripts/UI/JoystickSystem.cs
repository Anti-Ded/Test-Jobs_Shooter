using TestJobsTDS.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TestJobsTDS.UI
{
    public class JoystickSystem : GameSystem,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float HandleLimit = 0.5f;

        Vector2 _center;
        float _radius;
        bool _active;

        public override void OnStart()
        {
         screen.background.gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            _active = true;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                screen.background.parent as RectTransform,
                e.position, e.pressEventCamera, out Vector2 local);

            screen.background.localPosition = local;
            screen.background.gameObject.SetActive(true);

            _center = e.position;
            _radius = screen.background.sizeDelta.x * 0.5f;

            UpdateHandle(e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_active) return;
            UpdateHandle(e.position);
        }

        public void OnPointerUp(PointerEventData e)
        {
            _active = false;
            game.joystick = Vector3.zero;
            screen.handle.localPosition = Vector2.zero;
            screen.background.gameObject.SetActive(false);
        }

        void UpdateHandle(Vector2 touchPos)
        {
            Vector2 delta = touchPos - _center;
            float dist = delta.magnitude;
            float limit = _radius * HandleLimit;
            Vector2 clamped = dist > limit
                ? delta / dist * limit
                : delta;

            screen.handle.localPosition = clamped;

            Vector2 dir = delta.magnitude > 0.01f ? delta.normalized : Vector2.zero;
            game.joystick = new Vector3(dir.x, 0f, dir.y);
        }
    }
}