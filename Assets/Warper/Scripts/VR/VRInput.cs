using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace Warper.VR
{
    /// <summary>
    /// Controller input for one hand (Meta Quest Touch Plus via OpenXR), with a keyboard/mouse mapping
    /// so desktop players get the same actions:
    ///   Right trigger = LMB, right grip = F / RMB-click-hold? (F), A = Space, B = Backspace,
    ///   left X = Tab (Temporal Anchor), left Y = J (journal), sticks = WASD / Q E, teleport = hold T.
    /// </summary>
    public class HandInput
    {
        public readonly bool IsLeft;
        readonly InputAction trigger, grip, primary, secondary, stick, stickClick, menu;

        public float Trigger { get; private set; }
        public float Grip { get; private set; }
        public Vector2 Stick { get; private set; }
        public bool TriggerHeld, TriggerDown, TriggerUp;
        public bool GripHeld, GripDown, GripUp;
        public bool PrimaryDown, SecondaryDown, MenuDown, StickClickHeld;
        public bool PrimaryHeld, SecondaryHeld;

        public HandInput(bool left)
        {
            IsLeft = left;
            string h = left ? "{LeftHand}" : "{RightHand}";
            trigger = Value($"<XRController>{h}/{{Trigger}}");
            grip = Value($"<XRController>{h}/{{Grip}}");
            primary = Button($"<XRController>{h}/{{PrimaryButton}}");
            secondary = Button($"<XRController>{h}/{{SecondaryButton}}");
            stick = new InputAction(type: InputActionType.Value, expectedControlType: "Vector2");
            stick.AddBinding($"<XRController>{h}/{{Primary2DAxis}}");
            stickClick = Button($"<XRController>{h}/{{Primary2DAxisClick}}");
            menu = Button($"<XRController>{h}/{{MenuButton}}");
            foreach (var a in new[] { trigger, grip, primary, secondary, stick, stickClick, menu }) a.Enable();
        }

        static InputAction Value(string path)
        {
            var a = new InputAction(type: InputActionType.Value, expectedControlType: "Axis");
            a.AddBinding(path);
            return a;
        }

        static InputAction Button(string path)
        {
            var a = new InputAction(type: InputActionType.Button);
            a.AddBinding(path);
            return a;
        }

        public void Update(bool desktop)
        {
            bool tWas = TriggerHeld, gWas = GripHeld;
            if (desktop) ReadDesktop();
            else
            {
                Trigger = trigger.ReadValue<float>();
                Grip = grip.ReadValue<float>();
                Stick = stick.ReadValue<Vector2>();
                PrimaryDown = primary.WasPressedThisFrame();
                SecondaryDown = secondary.WasPressedThisFrame();
                PrimaryHeld = primary.IsPressed();
                SecondaryHeld = secondary.IsPressed();
                MenuDown = menu.WasPressedThisFrame();
                StickClickHeld = stickClick.IsPressed();
            }
            TriggerHeld = Trigger > (tWas ? 0.35f : 0.6f);
            GripHeld = Grip > (gWas ? 0.35f : 0.6f);
            TriggerDown = TriggerHeld && !tWas; TriggerUp = !TriggerHeld && tWas;
            GripDown = GripHeld && !gWas; GripUp = !GripHeld && gWas;
        }

        void ReadDesktop()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            Trigger = 0; Grip = 0; Stick = Vector2.zero;
            PrimaryDown = SecondaryDown = MenuDown = StickClickHeld = PrimaryHeld = SecondaryHeld = false;
            if (kb == null) return;
            if (IsLeft)
            {
                var v = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
                Stick = v.normalized;
                PrimaryDown = kb.tabKey.wasPressedThisFrame;
                SecondaryDown = kb.jKey.wasPressedThisFrame;
                MenuDown = kb.escapeKey.wasPressedThisFrame;
                StickClickHeld = kb.leftShiftKey.isPressed;
                Grip = kb.gKey.isPressed ? 1 : 0;
            }
            else
            {
                if (mouse != null) Trigger = mouse.leftButton.isPressed ? 1 : 0;
                Grip = kb.fKey.isPressed ? 1 : 0;
                PrimaryDown = kb.spaceKey.wasPressedThisFrame;
                PrimaryHeld = kb.spaceKey.isPressed;
                SecondaryDown = kb.backspaceKey.wasPressedThisFrame;
                SecondaryHeld = kb.backspaceKey.isPressed;
                var v = Vector2.zero;
                if (kb.eKey.wasPressedThisFrame) v.x += 1;
                if (kb.qKey.wasPressedThisFrame) v.x -= 1;
                if (kb.tKey.isPressed) v.y = 1;
                Stick = v;
            }
        }

        public void Haptic(float amplitude, float duration)
        {
            var dev = IsLeft ? XRController.leftHand : XRController.rightHand;
            if (dev is XRControllerWithRumble rumble) rumble.SendImpulse(amplitude, duration);
        }
    }

    public static class VRInput
    {
        public static HandInput Left, Right;
        public static bool Desktop;

        public static void Init()
        {
            Left ??= new HandInput(true);
            Right ??= new HandInput(false);
        }

        public static void Update()
        {
            Left?.Update(Desktop);
            Right?.Update(Desktop);
        }

        public static HandInput For(bool left) => left ? Left : Right;
    }
}
