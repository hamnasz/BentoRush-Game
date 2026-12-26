using System;
using System.IO;
using System.Text;

namespace SakuraSlice
{
    /// <summary>Versioned JSON serialization is provided by the caller; file replacement is engine-independent.</summary>
    public static class SaveFile
    {
        public static void Write(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temporary = path + ".tmp";
            string backup = path + ".bak";
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (FileStream stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(temporary, path, backup);
            else
                File.Move(temporary, path);
        }

        public static bool TryRead<T>(string path, Func<string, T> decoder, out T value, out bool recovered)
            where T : class
        {
            recovered = false;
            if (TryDecode(path, decoder, out value)) return true;
            if (TryDecode(path + ".bak", decoder, out value))
            {
                recovered = true;
                return true;
            }
            return false;
        }

        private static bool TryDecode<T>(string path, Func<string, T> decoder, out T value) where T : class
        {
            value = null;
            try
            {
                if (!File.Exists(path)) return false;
                value = decoder(File.ReadAllText(path, Encoding.UTF8));
                return value != null;
            }
            catch (Exception error)
            {
                if (error is IOException || error is UnauthorizedAccessException ||
                    error is ArgumentException || error is InvalidOperationException ||
                    error is FormatException)
                    return false;
                throw;
            }
        }
    }
}
