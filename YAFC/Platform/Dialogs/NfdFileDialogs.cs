#nullable enable
using System.Runtime.CompilerServices;
using NativeFileDialogSharp;

namespace YAFC.Platform.Dialogs
{
    internal sealed class NfdFileDialogs : IFileDialogs
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public string? OpenFile(FileFilter[]? filters, string? initialDir)
            => Unwrap(Dialog.FileOpen(ToNfd(filters), Normalize(initialDir)));

        [MethodImpl(MethodImplOptions.NoInlining)]
        public string? SaveFile(FileFilter[]? filters, string? initialDir)
            => Unwrap(Dialog.FileSave(ToNfd(filters), Normalize(initialDir)));

        [MethodImpl(MethodImplOptions.NoInlining)]
        public string? PickFolder(string? initialDir)
            => Unwrap(Dialog.FolderPicker(Normalize(initialDir)));

        private static string? Normalize(string? dir)
            => string.IsNullOrEmpty(dir) ? null : Path.GetFullPath(dir);

        private static string? ToNfd(FileFilter[]? filters)
        {
            if (filters is { Length: > 0 })
                return string.Join(";", filters.Select(f => string.Join(",", f.Extensions)));

            return null;
        }

        private static string? Unwrap(DialogResult result)
        {
            if (result.IsError)
                throw new InvalidOperationException(result.ErrorMessage);

            return result.IsOk ? result.Path : null;
        }
    }
}
