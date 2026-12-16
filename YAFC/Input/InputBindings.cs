using Raylib_cs;
using YAFC.Input.Sources;

namespace YAFC.Input
{
    public class InputBindings
    {
        public static IReadOnlyDictionary<int, KeyboardKey> KeyboardP1 { get; } = new Dictionary<int, KeyboardKey>
        {
            { 0, KeyboardKey.Left },
            { 1, KeyboardKey.Right },
            { 2, KeyboardKey.Up },
            { 3, KeyboardKey.Down },
            { 4, KeyboardKey.Z },
            { 5, KeyboardKey.X },
            { 6, KeyboardKey.Enter },
            { 7, KeyboardKey.RightShift }
        };

        public static IReadOnlyDictionary<int, KeyboardKey> KeyboardP2 { get; } = new Dictionary<int, KeyboardKey>
        {
            { 0, KeyboardKey.J },
            { 1, KeyboardKey.L },
            { 2, KeyboardKey.I },
            { 3, KeyboardKey.K },
            { 4, KeyboardKey.A },
            { 5, KeyboardKey.S },
            { 6, KeyboardKey.W },
            { 7, KeyboardKey.Q }
        };

        public static IInputSource[] CreateLocalPlayers(int playerCount)
        {
            if (playerCount < 1 || playerCount > InputLimits.MaxPlayers)
                throw new ArgumentOutOfRangeException(nameof(playerCount), $"player must be 1..{InputLimits.MaxPlayers}");

            var result = new IInputSource[playerCount];

            for (int i = 0; i < playerCount; i++)
            {
                var parts = new List<IInputSource>();

                if (i == 0)
                    parts.Add(new KeyboardSource(KeyboardP1));
                else if (i == 1)
                    parts.Add(new KeyboardSource(KeyboardP2));

                parts.Add(new GamepadSource(i));
                result[i] = new CompositeSource(parts.ToArray());
            }

            return result;
        }
    }
}
