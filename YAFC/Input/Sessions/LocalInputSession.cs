using YAFC.Input.Sources;

namespace YAFC.Input.Sessions
{
    public sealed class LocalInputSession : IInputSession
    {
        private readonly IInputSource[] _sources;
        private readonly ushort[] _down;
        private readonly ushort[] _taps;

        public LocalInputSession(IInputSource[] sources)
        {
            if (sources.Length < 1 || sources.Length > InputLimits.MaxPlayers)
                throw new ArgumentException($"players must be 1..{InputLimits.MaxPlayers}", nameof(sources));

            _sources = sources;
            _down = new ushort[sources.Length];
            _taps = new ushort[sources.Length];
        }

        public int PlayerCount => _sources.Length;

        public int LocalPlayer => 0;

        public void Sample()
        {
            for (int p = 0; p < _sources.Length; p++)
            {
                _down[p] = _sources[p].Down();
                _taps [p] |= _sources[p].Pressed();
            }
        }

        public bool TryBeginStep(Span<ushort> masks)
        {
            for (int p = 0; p < _sources.Length; p++)
            {
                masks[p] = (ushort)(_down[p] | _taps[p]);
                _taps[p] = 0;
            }

            return true;
        }

        public void Reset()
        {
            Array.Clear(_taps);

            Array.Clear(_down);
        }
    }
}
