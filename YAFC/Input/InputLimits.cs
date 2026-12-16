namespace YAFC.Input
{
    public static class InputLimits
    {
        public const int ButtonCount = 8;

        public const int MaxPlayers = 4;
    }

    public static class ButtonMask
    {
        public static ushort Of(Button button) => (ushort)(1 << (int)button);
        public static ushort Of(int buttonId) => (ushort)(1 << buttonId);
    }
}
