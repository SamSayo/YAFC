namespace YAFC.Input.Sessions
{
    public sealed class ReplaySession : IInputSession
    {
        private readonly ushort[][] _frames;
        private int _step;

        public ReplaySession(ushort[][] frames, int localPlayer = 0)
        {
            _frames = frames;
            PlayerCount = frames.Length > 0 ? Math.Clamp(frames[0].Length, 1, InputLimits.MaxPlayers) : 1;
            LocalPlayer = Math.Clamp(localPlayer, 0, PlayerCount - 1);
        }

        public int PlayerCount { get; }
        public int LocalPlayer { get; }

        public bool Finished => _step >= _frames.Length;

        public void Sample()
        {
            Console.WriteLine("СРАТЬ СЭМПЛАМИ ВЕЧНО!");
        }

        public bool TryBeginStep(Span<ushort> masks)
        {
            masks.Clear();

            if (_step < _frames.Length)
            {
                ushort[] frame = _frames[_step];

                for (int p = 0; p < PlayerCount && p < frame.Length; p++)
                    masks[p] = frame[p];
            }

            _step++;
            return true;
        }

        public void Reset() => _step = 0;
    }
}
