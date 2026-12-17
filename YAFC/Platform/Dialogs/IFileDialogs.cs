namespace YAFC.Platform.Dialogs
{
    /// <summary>
    /// File filter. Extensions w/out dot and wild card: "yafc", "bio"
    /// </summary>
    public sealed record FileFilter(string Name, params string[] Extensions);

    public interface IFileDialogs
    {
        string? OpenFile(FileFilter[]? filters = null, string? initialDir = null);
        string? SaveFile(FileFilter[]? filters = null, string? initialDir = null);
        string? PickFolder(string? initialDir = null);
    }
}
