using Raylib_cs;
using YAFC.Input.Sessions;

namespace YAFC.Input
{
    public class InputManager : IInput
    {
        private IInputSession _session;

        private readonly ushort[] _cur = new ushort[InputLimits.MaxPlayers];
        private readonly ushort[] _prev = new ushort[InputLimits.MaxPlayers];
        private readonly ushort[] _released = new ushort[InputLimits.MaxPlayers];
        private readonly ushort[] _pressed = new ushort[InputLimits.MaxPlayers];

        private bool _primed;

        public InputManager()
        {
            _session = CreateLocalSession(1);
        }

        public int PlayerCount => _session.PlayerCount;
        public int LocalPlayer => _session.LocalPlayer;

        public void StartLocal(int playerCount) => Start(CreateLocalSession(playerCount));

        public void Start(IInputSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            Reset();
        }

        public void Poll() => _session.Sample();

        public bool BeginStep()
        {
            int count = _session.PlayerCount;
            Span<ushort> masks = stackalloc ushort[InputLimits.MaxPlayers];
            masks = masks[..count];

            if (!_session.TryBeginStep(masks))
                return false;

            for (int p = 0; p < count; p++)
            {
                ushort now = masks[p];

                if (!_primed)
                    _prev[p] = now;

                _pressed[p] = (ushort)(now & ~_prev[p]);
                _released[p] = (ushort)(_prev[p] & ~now);
                _prev[p] = now;
                _cur[p] = now;
            }

            _primed = true;
            return true;
        }

        public void Reset()
        {
            _session.Reset();

            Array.Clear(_cur);
            Array.Clear(_prev);
            Array.Clear(_pressed);
            Array.Clear(_released);
            _primed = false;
        }

        public bool IsDown(int player, int button) => Test(_cur, player, button);
        public bool IsPressed(int player, int button) => Test(_pressed, player, button);
        public bool IsReleased(int player, int button) => Test(_released, player, button);

        private bool Test(ushort[] masks, int player, int button)
        {
            if ((uint)player >= (uint)_session.PlayerCount || (uint)button >= (uint)InputLimits.ButtonCount)
                return false;

            return ((masks[player] >> button) & 1) != 0;
        }

        private static LocalInputSession CreateLocalSession(int playerCount) => new(InputBindings.CreateLocalPlayers(playerCount));
    }
}