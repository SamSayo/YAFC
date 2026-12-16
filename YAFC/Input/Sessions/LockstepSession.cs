using YAFC.Input.Net;
using YAFC.Input.Sources;

namespace YAFC.Input.Sessions
{
    public sealed class LockstepSession : IInputSession
    {
        private readonly IInputSource _local;
        private readonly IInputTransport _transport;
        private readonly int _delay;
        private readonly Dictionary<long, ushort>[] _buffer;

        private ushort _down;
        private ushort _taps;
        private long _step;
        private long _localQueuedStep;

        public LockstepSession(IInputSource local, int playerCount, int localPlayer, IInputTransport transport, int delay = 3)
        {
            if (playerCount < 2 || playerCount > InputLimits.MaxPlayers)
                throw new ArgumentOutOfRangeException(nameof(playerCount));
            if ((uint)localPlayer >= (uint)playerCount)
                throw new ArgumentOutOfRangeException(nameof(localPlayer));
            if (delay < 1)
                throw new ArgumentOutOfRangeException(nameof(delay));

            _local = local;
            PlayerCount = playerCount;
            LocalPlayer = localPlayer;

            _buffer = new Dictionary<long, ushort>[playerCount];
            for (int p = 0; p < playerCount; p++)
                _buffer[p] = new Dictionary<long, ushort>();

            Reset();
        }

        public int PlayerCount { get; }
        public int LocalPlayer { get; }

        public long Step => _step;

        public void Sample()
        {
            _down = _local.Down();
            _taps |= _local.Pressed();
        }

        public bool TryBeginStep(Span<ushort> masks)
        {
            while (_transport.TryReceive(out long step, out int player, out ushort mask))
            {
                if (player != LocalPlayer && (uint)player < (uint)PlayerCount && step >= _step)
                    _buffer[player][step] = mask;
            }

            long target = _step + _delay;
            if (_localQueuedStep < target)
            {
                ushort mask = (ushort)(_down | _taps);
                _taps = 0;

                _buffer[LocalPlayer][target] = mask;
                _transport.Send(target, mask);
                _localQueuedStep = target;
            }

            for (int p = 0; p < PlayerCount; p++)
            {
                if (!_buffer[p].ContainsKey(_step))
                    return false;
            }

            for (int p = 0; p < PlayerCount; p++)
            {
                masks[p] = _buffer[p][_step];
                _buffer[p].Remove(_step);
            }

            _step++;
            return true;
        }

        public void Reset()
        {
            _down = 0;
            _taps = 0;
            _step = 0;
            _localQueuedStep = _delay - 1;

            for (int p = 0; p < PlayerCount; p++)
            {
                _buffer[p].Clear();

                for (int s = 0; s < _delay; s++)
                    _buffer[p][s] = 0;
            }
        }
    }
}
