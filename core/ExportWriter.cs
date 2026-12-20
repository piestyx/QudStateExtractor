using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MiniJSON;

namespace QudStateExtractor.Core
{
    public static class ExportWriter
    {
        private static readonly object SnapshotLock = new object();
        private static readonly object MessageLock = new object();
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly Dictionary<string, int> WriteCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private const int VerboseSummaryInterval = 250;

        // A rename on Linux could otherwise replace a read-only file or a symbolic link.
        private static bool CheckExistingFile(string path)
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(path); }
            catch (FileNotFoundException) { return false; }
            if ((attributes & (FileAttributes.ReadOnly | FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                throw new UnauthorizedAccessException();
            return true;
        }

        private static void Publish(string path, string line)
        {
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            bool replace = CheckExistingFile(path);
            string temp = Path.Combine(directory, Path.GetRandomFileName());
            bool created = false;
            try
            {
                // Qud's Mono lacks File.GetUnixFileMode. Copying first preserves the
                // existing file's permissions before we put any new data on disk.
                if (replace)
                {
                    File.Copy(path, temp);
                    created = true;
                }
                var mode = replace ? FileMode.Truncate : FileMode.CreateNew;
                using (var file = new FileStream(temp, mode, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    using (var writer = new StreamWriter(file, Utf8, 512))
                        writer.WriteLine(line);
                }
                if (replace) File.Replace(temp, path, null);
                else File.Move(temp, path);
                created = false;
            }
            finally
            {
                if (created) File.Delete(temp);
            }
        }

        public static void WriteJson(string envKey, object record, string label = null)
        {
            string path = EnvHelper.GetEnvPath(envKey);
            if (string.IsNullOrEmpty(path)) return;
            string key = label ?? envKey;
            try
            {
                string json = Json.Serialize(record);
                lock (SnapshotLock)
                {
                    Publish(path, json);
                    WriteCounts.TryGetValue(key, out var count);
                    WriteCounts[key] = ++count;
                    if (count == 1 || count % VerboseSummaryInterval == 0)
                        Log.Info($"{key} snapshots written: {count}");
                }
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("write:" + envKey, $"Could not write {key} ({ex.GetType().Name}). Check {envKey} and directory permissions.");
            }
        }

        public static Dictionary<string, object> LoadOrNew(string envKey)
        {
            string path = EnvHelper.GetEnvPath(envKey);
            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    var root = Json.Deserialize(File.ReadAllText(path)) as Dictionary<string, object>;
                    if (root != null) return root;
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
                catch (FormatException) { }
                catch (OverflowException) { }
            }
            return new Dictionary<string, object>();
        }

        public static void MergeAndWrite(string envKey, Action<Dictionary<string, object>> mutator, string label = null)
        {
            // A line key and the bottom bar can arrive independently for the same screen.
            lock (SnapshotLock)
            {
                Dictionary<string, object> root;
                try
                {
                    root = LoadOrNew(envKey);
                }
                catch (Exception ex)
                {
                    // A transient read error must not replace an existing menu with an empty one.
                    Log.ErrorOnce("read:" + envKey, $"Could not read {envKey} ({ex.GetType().Name}). Skipping merge.");
                    return;
                }
                root["timestamp"] = DateTime.UtcNow.ToString("o");
                mutator(root);
                WriteJson(envKey, root, label);
            }
        }

        public static void WriteMessage(string message)
        {
            string path = EnvHelper.GetEnvPath("MESSAGE_LOG_FILE_PATH");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                lock (MessageLock)
                {
                    if (message == "You died.")
                        Publish(path, $"[{DateTime.Now:HH:mm:ss}] [System] Log reset on player death.");
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        CheckExistingFile(path);
                        File.AppendAllText(path, $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("message-log", $"Could not write MESSAGE_LOG_FILE_PATH ({ex.GetType().Name}).");
            }
        }
    }
}
