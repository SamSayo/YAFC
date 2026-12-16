namespace YAFC.Input
{
    public interface IInput
    {
        int PlayerCount { get; }

        int LocalPlayer { get; }
        
        bool IsDown(int player, int button);
        
        bool IsPressed(int player, int button);
        
        bool IsReleased(int player, int button);
    }
}
