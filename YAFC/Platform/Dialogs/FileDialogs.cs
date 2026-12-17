namespace YAFC.Platform.Dialogs
{
    public static class FileDialogs
    {
        public static IFileDialogs Create(IntPtr ownerWindow = default)
        {
            if (OperatingSystem.IsWindows() && !OperatingSystem.IsWindowsVersionAtLeast(6, 2))
                return new Win32FileDialogs(ownerWindow);

            return new NfdFileDialogs();
        }
    }
}
