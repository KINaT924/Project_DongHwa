using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Common
{
    // 각 씬에서 액션 인스턴스 하나만 소유한다.
    public sealed class GameplayInput : System.IDisposable
    {
        readonly InputActionAsset asset;
        readonly InputActionMap map;
        readonly InputAction move, pointer, stick;
        bool usingStick, insideCenter;

        public GameplayInput()
        {
            asset = Object.Instantiate(Resources.Load<InputActionAsset>("DongHwa"));
            map = asset.FindActionMap("Gameplay", true);
            move = this["Move"];
            pointer = this["Pointer"];
            stick = this["Aim"];
            pointer.performed += UseMouse;
            this["Attack"].performed += UseMouse;
            this["Guard"].performed += UseMouse;
            map.Enable();
        }

        public InputAction this[string name] => map.FindAction(name, true);

        // No rotation relative to aim. Keep analog speed and normalize diagonals.
        public Vector2 Movement => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);

        void UseMouse(InputAction.CallbackContext context)
        {
            if (context.control.device is Mouse) usingStick = false;
        }

        public Vector2 Facing(Camera cam, Vector3 center, Vector2 last)
        {
            var analog = stick.ReadValue<Vector2>();
            if (analog.sqrMagnitude > .04f)
            {
                usingStick = true;
                insideCenter = false;
                return analog.normalized;
            }
            // Releasing the stick must not swing the character back to a parked mouse.
            if (usingStick || !cam || pointer.activeControl == null) return last;
            var cursor = pointer.ReadValue<Vector2>();
            var delta = cursor - (Vector2)cam.WorldToScreenPoint(center);
            // The screen-space dead zone scales with the actor on letterboxed displays.
            float radius=Mathf.Max(4,cam.pixelHeight*.014f);
            if (insideCenter) radius *= 1.55f;
            insideCenter = delta.sqrMagnitude <= radius*radius;
            return insideCenter ? last : delta.normalized;
        }

        public void Dispose()
        {
            map.Disable();
            Object.Destroy(asset);
        }
    }
}
