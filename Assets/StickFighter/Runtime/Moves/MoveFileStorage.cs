using System;
using System.IO;
using System.Security;
using System.Text;

namespace StickFighter
{
    internal static class MoveFileStorage
    {
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        internal static bool ReadText(string path, out string json, out string error)
        {
            json = null;
            error = null;
            try
            {
                if (!File.Exists(path))
                {
                    error = "The file is missing.";
                    return false;
                }
                var size = new FileInfo(path).Length;
                if (size <= 0 || size > MoveValidator.MaxJsonBytes)
                {
                    error = "The file is empty or exceeds 128 KiB.";
                    return false;
                }
                json = File.ReadAllText(path, Utf8);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The file could not be read: " + exception.Message;
                return false;
            }
        }

        internal static bool WriteAtomic(string directory, string path, string json, out string error)
        {
            error = null;
            var temporary = path + ".tmp";
            try
            {
                var bytes = Utf8.GetBytes(json);
                if (bytes.Length > MoveValidator.MaxJsonBytes)
                {
                    error = "The save exceeds 128 KiB.";
                    return false;
                }
                Directory.CreateDirectory(directory);
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                // Fail safely on filesystems without atomic replacement; never delete a valid save as a fallback.
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The save failed; the previous file was preserved. " + exception.Message;
                return false;
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (Exception exception) when (IsStorageError(exception)) { }
            }
        }

        internal static bool IsStorageError(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException ||
                exception is NotSupportedException || exception is SecurityException;
        }
    }
}
