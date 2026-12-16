using Raylib_cs;

namespace YAFC.Input.Sources
{
    public sealed class GamepadSource : IInputSource
    {
        private const float AxisThreshold = 0.5f;

        private readonly int _index;
        private readonly Func<GamepadButton, bool> _isDown;
        private readonly Func<GamepadButton, bool> _isPressed;

        public GamepadSource(int index)
        {
            _index = index;
            _isDown = b => Raylib.IsGamepadButtonDown(_index, b);
            _isPressed = b => Raylib.IsGamepadButtonPressed(_index, b);
        }

        public ushort Down()
        {
            if (!Raylib.IsGamepadAvailable(_index))
                return 0;

            ushort mask = Scan(_isDown);

            float x = Raylib.GetGamepadAxisMovement(_index, GamepadAxis.LeftX);
            float y = Raylib.GetGamepadAxisMovement(_index, GamepadAxis.LeftY);

            if (x < -AxisThreshold) mask |= ButtonMask.Of(Button.Left);
            if (x > AxisThreshold) mask |= ButtonMask.Of(Button.Right);
            if (y < -AxisThreshold) mask |= ButtonMask.Of(Button.Up);
            if (y > AxisThreshold) mask |= ButtonMask.Of(Button.Down);

            return mask;
        }

        public ushort Pressed()
        {
            if (!Raylib.IsGamepadAvailable(_index))
                return 0;

            return Scan(_isPressed);
        }

        private static ushort Scan(Func<GamepadButton, bool> test)
        {
            ushort mask = 0;

            if (test(GamepadButton.LeftFaceLeft)) mask |= ButtonMask.Of(Button.Left);   // D-Pad Left
            if (test(GamepadButton.LeftFaceRight)) mask |= ButtonMask.Of(Button.Right); // D-Pad Right
            if (test(GamepadButton.LeftFaceUp)) mask |= ButtonMask.Of(Button.Up);       // D-Pad Up
            if (test(GamepadButton.LeftFaceDown)) mask |= ButtonMask.Of(Button.Down);   // D-Pad Down
            if (test(GamepadButton.RightFaceDown)) mask |= ButtonMask.Of(Button.Z);     // A - Xbox, X - PS, B - Nintendo
            if (test(GamepadButton.RightFaceLeft)) mask |= ButtonMask.Of(Button.X);     // X - Xbox, ☐ - PS, Y - Nintendo
            if (test(GamepadButton.MiddleRight)) mask |= ButtonMask.Of(Button.Enter);   // Menu - Xbox, Options - PS, Plus - Nintendo
            if (test(GamepadButton.MiddleLeft)) mask |= ButtonMask.Of(Button.Shift);    // View - Xbox, Share - PS, Minus - Nintendo

            return mask;
        }
    }
}
