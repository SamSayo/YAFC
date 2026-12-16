using Raylib_cs;

namespace YAFC.Input.Sources
{
    public sealed class KeyboardSource : IInputSource
    {
        private readonly (int Button, KeyboardKey Key)[] _map;

        public KeyboardSource(IReadOnlyDictionary<int, KeyboardKey> map)
        {
            _map = map.Select(kv => (kv.Key, kv.Value)).ToArray();
        }

        public ushort Down()
        {
            ushort mask = 0;

            foreach (var (button, key) in _map)
                if (Raylib.IsKeyDown(key))
                    mask |= ButtonMask.Of(button);

            return mask;
        }

        public ushort Pressed()
        {
            ushort mask = 0;

            foreach (var (button, key) in _map)
                if (Raylib.IsKeyPressed(key))
                    mask |= ButtonMask.Of(button);

            return mask;
        }
    }
}
