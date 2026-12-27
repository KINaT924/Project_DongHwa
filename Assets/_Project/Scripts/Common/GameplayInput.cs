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
        bool usingStick, walkFacing, insideCenter;

        bool parked;
        Vector2 parkedAt;

        public GameplayInput(bool fromGamepad = false, bool camp = false)
        {
            // A Value action reports the cursor's initial position on Enable. A stationary
            // cursor on the card table must not take aim away from the pad in the cottage.
            if (fromGamepad)
            {
                walkFacing = true;
                parked = true;
                parkedAt = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            }
            asset = Object.Instantiate(Resources.Load<InputActionAsset>("DongHwa"));
            map = asset.FindActionMap("Gameplay", true);
            if (camp)
            {
                var roll=map.AddAction("CampRoll",InputActionType.Button);
                roll.AddBinding("<Keyboard>/space");
                roll.AddBinding("<Gamepad>/buttonSouth");
                roll.performed += UseMouse;
                // Free-roam confirmation must never share the roll button.
                var visit=map.AddAction("Visit",InputActionType.Button);
                visit.AddBinding("<Keyboard>/f");
                visit.AddBinding("<Keyboard>/enter");
                visit.AddBinding("<Gamepad>/rightShoulder");
            }
            move = this["Move"];
            pointer = this["Pointer"];
            stick = this["Aim"];
            pointer.performed += UseMouse;
            this["Attack"].performed += UseMouse;
            this["Guard"].performed += UseMouse;
            this["Skill"].performed += UseMouse;
            this["Slot1"].performed += UseMouse;
            map.Enable();
        }

        public InputAction this[string name] => map.FindAction(name, true);

        // Unity also reads Alt+Enter to switch window modes. Keep a quick tap
        // (including release in the same input update) out of confirmation menus.
        static bool AltHeld(Keyboard keys) => keys.altKey.isPressed || keys.altKey.wasReleasedThisFrame;
        public static bool EnterPressed(bool includeNumpad=false) =>
            Keyboard.current is Keyboard keys &&
            (keys.enterKey.wasPressedThisFrame || includeNumpad && keys.numpadEnterKey.wasPressedThisFrame) &&
            !AltHeld(keys);

        static bool Confirmed(InputAction action)
        {
            if(!action.WasPressedThisFrame()) return false;
            if(action.activeControl?.device is Gamepad) return true;
            var keys=Keyboard.current;
            return keys==null || !keys.enterKey.wasPressedThisFrame || !AltHeld(keys);
        }
        public bool InteractPressed => Confirmed(this["Interact"]);
        public bool VisitPressed => Confirmed(this["Visit"]);

        // No rotation relative to aim. Keep analog speed and normalize diagonals.
        public Vector2 Movement => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);

        public bool GamepadAiming => stick.ReadValue<Vector2>().sqrMagnitude > .04f;
        public bool GamepadMoving => move.activeControl?.device is Gamepad;
        public bool PointerMoved => !parked && pointer.WasPerformedThisFrame();

        void UseMouse(InputAction.CallbackContext context)
        {
            if (context.control.device is not Mouse) return;
            if (parked && context.action == pointer &&
                (context.ReadValue<Vector2>() - parkedAt).sqrMagnitude < 4) return;
            parked = usingStick = walkFacing = false;
        }

        public Vector2 Facing(Camera cam, Vector3 center, Vector2 last)
        {
            var analog = stick.ReadValue<Vector2>();
            if (analog.sqrMagnitude > .04f)
            {
                usingStick = true;
                walkFacing = false;
                insideCenter = false;
                return analog.normalized;
            }
            // Before the first deliberate right-stick aim, let a player who
            // just switched to a pad face the direction they walk. Once aimed,
            // keep the independent facing for strafing and backsteps.
            if (!usingStick && GamepadMoving && !PointerMoved && Movement.sqrMagnitude>.04f)
            {
                walkFacing = true;
                insideCenter = false;
                return Movement.normalized;
            }
            if (walkFacing) return last;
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
