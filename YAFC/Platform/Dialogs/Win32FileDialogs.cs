#nullable enable
using System.Runtime.InteropServices;

namespace YAFC.Platform.Dialogs
{
    internal sealed class Win32FileDialogs : IFileDialogs
    {
        private const int MaxChars = 2048;

        private const int OFN_OVERWRITEPROMT = 0x00000002;
        private const int OFN_NOCHANGEDIR = 0x00000008;
        private const int OFN_PATHMUSTEXIST = 0x00000800;
        private const int OFN_FILEMUSTEXIST = 0x00001000;
        private const int OFN_EXPLORER = 0x00080000;

        private const uint BIF_RETURNONLYFSDIRS = 0x0001;
        private const uint BIF_NEWDIALOGSTYLE = 0x0040;

        private readonly IntPtr _owner;

        public Win32FileDialogs(IntPtr owner)
        {
            _owner = owner;
        }

        public string? OpenFile(FileFilter[]? filters, string? initialDir)
            => Show(false, filters, initialDir);

        public string? SaveFile(FileFilter[]? filters, string? initialDir)
            => Show(true, filters, initialDir);

        private string? Show(bool save, FileFilter[]? filters, string? initialDir)
        {
            string oldDir = Environment.CurrentDirectory;
            IntPtr buffer = Marshal.AllocHGlobal(MaxChars * sizeof(char));
            try
            {
                Marshal.WriteInt16(buffer, 0);

                var ofn = new OPENFILENAME
                {
                    lStructSize = Marshal.SizeOf<OPENFILENAME>(),
                    hwndOwner = _owner,
                    lpstrFilter = ToWin32(filters),
                    lpstrFile = buffer,
                    nMaxFile = MaxChars,
                    lpstrInitialDir = string.IsNullOrEmpty(initialDir) ? null : Path.GetFullPath(initialDir),
                    lpstrDefExt = save ? filters?.FirstOrDefault()?.Extensions.FirstOrDefault(e => e != "*") : null,
                    Flags = OFN_EXPLORER | OFN_NOCHANGEDIR | OFN_PATHMUSTEXIST | (save ? OFN_OVERWRITEPROMT : OFN_FILEMUSTEXIST)
                };

                bool ok = save ? GetSaveFileNameW(ref ofn) : GetOpenFileNameW(ref ofn);
                if (ok)
                    return Marshal.PtrToStringUni(buffer);

                uint error = CommDlgExtendedError();
                if (error != 0)
                    throw new InvalidOperationException($"dialog error: 0x{error:X4}");
                return null;
            }
            finally
            {
                Environment.CurrentDirectory = oldDir;
                Marshal.FreeHGlobal(buffer);
            }
        }

        public string? PickFolder(string? initialDir)
        {
            IntPtr name = Marshal.AllocHGlobal(260 * sizeof(char));
            IntPtr path = Marshal.AllocHGlobal(260 * sizeof(char));
            IntPtr pidl = IntPtr.Zero;
            try
            {
                var info = new BROWSEINFO
                {
                    hwndOwner = _owner,
                    pszDisplayName = name,
                    lpszTitle = "Choose folder",
                    ulFlags = BIF_RETURNONLYFSDIRS | BIF_NEWDIALOGSTYLE
                };

                pidl = SHBrowseForFolderW(ref info);
                if (pidl == IntPtr.Zero)
                    return null;

                if (!SHGetPathFromIDListW(pidl, path))
                    throw new InvalidOperationException("can't get path to folder");
                return Marshal.PtrToStringUni(path);
            }
            finally
            {
                if (pidl != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(pidl);
                Marshal.FreeHGlobal(name);
                Marshal.FreeHGlobal(path);
            }
        }

        private static string ToWin32(FileFilter[]? filters)
        {
            if (filters is not { Length: > 0 })
                return "All files \0*.*\0";

            return string.Concat(filters.Select(f => $"{f.Name}\0{string.Join(";", f.Extensions.Select(e => "*." + e))}\0"));
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OPENFILENAME
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string? lpstrFilter;
            public string? lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public IntPtr lpstrFile;
            public int nMaxFile;
            public string? lpstrFileTitle;
            public int nMaxFileTitle;
            public string? lpstrInitialDir;
            public string? lpstrTitle;
            public int Flags;
            public short nFileOffset;
            public short nFileExtensions;
            public string? lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public string? lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int FlagsEx;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BROWSEINFO
        {
            public IntPtr hwndOwner;
            public IntPtr pidlRoot;
            public IntPtr pszDisplayName;
            public string? lpszTitle;
            public uint ulFlags;
            public IntPtr lpfn;
            public IntPtr lParam;
            public int iImage;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetOpenFileNameW(ref OPENFILENAME ofn);

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetSaveFileNameW(ref OPENFILENAME ofn);

        [DllImport("comdlg32.dll")]
        private static extern uint CommDlgExtendedError();

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHBrowseForFolderW(ref BROWSEINFO info);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SHGetPathFromIDListW(IntPtr pidl, IntPtr path);
    }
}
