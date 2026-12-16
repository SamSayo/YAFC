namespace YAFC.Input.Sources
{
    public interface IInputSource
    {
        ushort Down();

        ushort Pressed();
    }
}
