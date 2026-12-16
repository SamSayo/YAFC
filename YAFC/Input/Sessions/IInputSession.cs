namespace YAFC.Input.Sessions
{
    public interface IInputSession
    {
        int PlayerCount { get; }

        int LocalPlayer { get; }

        void Sample();

        bool TryBeginStep(Span<ushort> masks);

        void Reset();
    }
}
