using System;
using System.Globalization;
using System.IO;

namespace TrekkingOnline.Prototype
{
    // A one-way, landmark-local archive. No listing, migration, cloud path, file overwrite or deletion of a keepsake.
    internal static class LookoutPhotoArchive
    {
        internal const int MaxBytes = 4 * 1024 * 1024;
        private const string LandmarkId = "VT-VIEW";

        internal static bool TryWrite(string privateRoot, Guid captureKey, DateTime captureRequestUtc, byte[] png, out string savedPath)
        {
            savedPath = null;
            if (string.IsNullOrWhiteSpace(privateRoot) || captureKey == Guid.Empty || captureRequestUtc.Kind != DateTimeKind.Utc
                || !IsBoundedPng(png)) return false;

            string pending = null;
            bool ownsPending = false;
            try
            {
                if (!Path.IsPathRooted(privateRoot)) return false;
                string root = EnsureDirectory(Path.GetFullPath(privateRoot));
                string directory = EnsureDirectory(Path.Combine(EnsureDirectory(Path.Combine(root, "Photos")), LandmarkId));
                string timestamp = captureRequestUtc.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
                string stem = $"{LandmarkId}_{timestamp}_{captureKey:N}";
                string finished = Path.Combine(directory, stem + ".png");
                if (File.Exists(finished)) return false;
                pending = Path.Combine(directory, stem + "_" + Guid.NewGuid().ToString("N") + ".part");

                using (var output = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsPending = true;
                    output.Write(png, 0, png.Length);
                    output.Flush(flushToDisk: true);
                }
                // Same directory and no replacement: a PNG name is published only after the whole payload is closed.
                File.Move(pending, finished);
                ownsPending = false;
                savedPath = finished;
                return true;
            }
            catch (Exception error) when (IsStorageError(error))
            {
                return false;
            }
            finally
            {
                // Only remove this attempt's own exclusive, unpublished temp file. A process kill can leave a stranded
                // .part, never a partial .png. Do not scavenge files created by another process or a prior capture.
                if (ownsPending)
                {
                    try { File.Delete(pending); }
                    catch (Exception error) when (IsStorageError(error)) { }
                }
            }
        }

        private static string EnsureDirectory(string path)
        {
            var directory = new DirectoryInfo(path);
            // Do not follow an existing file-system redirect at the private store/landmark folders.
            if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Photo directory is redirected.");
            directory.Create();
            directory.Refresh();
            if (!directory.Exists || (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Photo directory is unavailable.");
            return directory.FullName;
        }

        private static bool IsStorageError(Exception error) => error is IOException || error is UnauthorizedAccessException
            || error is ArgumentException || error is NotSupportedException || error is System.Security.SecurityException;

        private static bool IsBoundedPng(byte[] png)
        {
            if (png == null || png.Length < 57 || png.Length > MaxBytes) return false;
            if (ReadUInt(png, 0) != 0x89504e47u || ReadUInt(png, 4) != 0x0d0a1a0au
                || ReadUInt(png, 8) != 13u || ReadUInt(png, 12) != 0x49484452u) return false;
            uint width = ReadUInt(png, 16), height = ReadUInt(png, 20);
            // Our RGB24 encoder produces 8 bit truecolor. Only a complete PNG from the bounded preview is eligible.
            return width >= 16 && width <= 1280 && height >= 16 && height <= 720 && png[24] == 8 && png[25] == 2
                && ReadUInt(png, png.Length - 12) == 0u && ReadUInt(png, png.Length - 8) == 0x49454e44u
                && ReadUInt(png, png.Length - 4) == 0xae426082u;
        }

        private static uint ReadUInt(byte[] bytes, int offset) =>
            (uint)bytes[offset] << 24 | (uint)bytes[offset + 1] << 16 | (uint)bytes[offset + 2] << 8 | bytes[offset + 3];
    }
}
