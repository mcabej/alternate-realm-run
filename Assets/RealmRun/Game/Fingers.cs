using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && REALMRUN_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RealmRun
{
    /// <summary>Hands touches, the mouse and keys to the session. Works with Unity's newer Input System and with the old Input Manager, whichever the project has on.</summary>
    public sealed class Fingers
    {
        const int Mouse = -1;
        readonly Session session;
        readonly Func<Vector2, bool> covered;
        float height;
        double now;

        /// <summary>covered: whether a button is under this spot, so the game leaves that finger alone.</summary>
        public Fingers(Session session, Func<Vector2, bool> covered)
        {
            this.session = session;
            this.covered = covered;
        }

        /// <summary>Escape, or the back button on Android, went down this frame.</summary>
        public bool Back { get; private set; }

        public void LetGo() => session.Controls.HoldLeft = session.Controls.HoldRight = false;

        // The session wants Y to go down the screen
        void Press(int id, Vector2 at)
        {
            if (!covered(at))
                session.Controls.Press(id, at.x, height - at.y, now);
        }

        void Drag(int id, Vector2 at) => session.Controls.Drag(id, at.x, height - at.y, now);

        void Key(char key, bool pressed, bool released)
        {
            if (pressed)
            {
                bool flick = session.Combo != null;
                session.Key(key);
                // a combo flick does not start steering
                if (flick)
                    return;
                if (key == 'l')
                    session.Controls.HoldLeft = true;
                if (key == 'r')
                    session.Controls.HoldRight = true;
            }
            if (released)
            {
                if (key == 'l')
                    session.Controls.HoldLeft = false;
                if (key == 'r')
                    session.Controls.HoldRight = false;
            }
        }

#if ENABLE_INPUT_SYSTEM && REALMRUN_INPUT_SYSTEM
        public void Read(float screenHeight)
        {
            height = screenHeight;
            now = Time.realtimeSinceStartupAsDouble * 1000;
            var screen = Touchscreen.current;
            if (screen != null)
                foreach (var t in screen.touches)
                {
                    int id = t.touchId.ReadValue();
                    var at = t.position.ReadValue();
                    if (t.press.wasPressedThisFrame)
                        Press(id, at);
                    else if (t.press.isPressed || t.press.wasReleasedThisFrame)
                        Drag(id, at);
                    if (t.press.wasReleasedThisFrame)
                        session.Controls.Release(id);
                }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                var at = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame)
                    Press(Mouse, at);
                else if (mouse.leftButton.isPressed)
                    Drag(Mouse, at);
                if (mouse.leftButton.wasReleasedThisFrame)
                    session.Controls.Release(Mouse);
            }
            var k = Keyboard.current;
            if (k == null)
                return;
            Back = k.escapeKey.wasPressedThisFrame;
            Key(
                'l',
                k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame,
                k.leftArrowKey.wasReleasedThisFrame || k.aKey.wasReleasedThisFrame
            );
            Key(
                'r',
                k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame,
                k.rightArrowKey.wasReleasedThisFrame || k.dKey.wasReleasedThisFrame
            );
            Key('u', k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame, false);
            Key('d', k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame, false);
            Key('x', k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame, false);
        }
#else
        public void Read(float screenHeight)
        {
            height = screenHeight;
            now = Time.realtimeSinceStartupAsDouble * 1000;
            Input.simulateMouseWithTouches = false;
            Back = Input.GetKeyDown(KeyCode.Escape);
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                bool over = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (t.phase == TouchPhase.Began)
                    Press(t.fingerId, t.position);
                else
                    Drag(t.fingerId, t.position);
                if (over)
                    session.Controls.Release(t.fingerId);
            }
            if (Input.GetMouseButtonDown(0))
                Press(Mouse, Input.mousePosition);
            else if (Input.GetMouseButton(0))
                Drag(Mouse, Input.mousePosition);
            if (Input.GetMouseButtonUp(0))
                session.Controls.Release(Mouse);
            Read('l', KeyCode.LeftArrow, KeyCode.A);
            Read('r', KeyCode.RightArrow, KeyCode.D);
            Read('u', KeyCode.UpArrow, KeyCode.W);
            Read('d', KeyCode.DownArrow, KeyCode.S);
            Read('x', KeyCode.Space, KeyCode.Return);
        }

        void Read(char key, KeyCode a, KeyCode b) =>
            Key(key, Input.GetKeyDown(a) || Input.GetKeyDown(b), Input.GetKeyUp(a) || Input.GetKeyUp(b));
#endif
    }
}
