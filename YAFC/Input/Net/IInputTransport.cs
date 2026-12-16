namespace YAFC.Input.Net
{
    public interface IInputTransport
    {
        // Send local player mask
        void Send(long step, ushort mask);

        // Receive mask from remote player. false = nothing here
        bool TryReceive(out long step, out int player, out ushort mask);
    }
}
