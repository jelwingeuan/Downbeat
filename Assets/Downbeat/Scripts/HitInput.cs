using System;
using UnityEngine.InputSystem;

namespace Downbeat
{
    /// <summary>Hit (B, upper button, or J) and Accent (A, lower button, or K) on the right controller.</summary>
    public sealed class HitInput : IDisposable
    {
        /// <summary>(accent, eventTime). eventTime is on the Time.realtimeSinceStartup timeline.</summary>
        public event Action<bool, double> Pressed;

        readonly InputAction hit = new InputAction("Hit", InputActionType.Button);
        readonly InputAction accent = new InputAction("Accent", InputActionType.Button);

        public HitInput()
        {
            hit.AddBinding("<XRController>{RightHand}/secondaryButton");
            hit.AddBinding("<Keyboard>/j");
            accent.AddBinding("<XRController>{RightHand}/primaryButton");
            accent.AddBinding("<Keyboard>/k");

            // ctx.time is already on the realtimeSinceStartup timeline (Input System 1.20.2, Documentation~/input-events.md "time" row; CallbackContext.time docs), so no conversion.
            hit.performed += ctx => Pressed?.Invoke(false, ctx.time);
            accent.performed += ctx => Pressed?.Invoke(true, ctx.time);
        }

        public bool AccentHeld => accent.IsPressed();
        public bool BothHeld => hit.IsPressed() && accent.IsPressed();

        public void Enable()
        {
            hit.Enable();
            accent.Enable();
        }

        public void Disable()
        {
            hit.Disable();
            accent.Disable();
        }

        public void Dispose()
        {
            hit.Dispose();
            accent.Dispose();
        }
    }
}
