// Mods/QudStateExtractor/core/ExportWriters.cs

/// <summary> 
/// Contains methods and shared classes for all file I/O operations
/// </summary>

using System;
using System.IO;
using System.Collections.Generic;
using MiniJSON;

namespace QudStateExtractor.Core
{
    public static class ExportWriter
    {
        private static readonly Dictionary<string, int> WriteCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private const int VerboseSummaryInterval = 250;

        public static void WriteJson(string envKey, object record, string label = null)
        {
            var path = EnvHelper.GetEnvPath(envKey);
            try
            {
                var json = Json.Serialize(record);
                using (var writer = new StreamWriter(path, append: false))
                {
                    writer.WriteLine(json);
                }

                var key = label ?? envKey;
                if (!WriteCounts.TryGetValue(key, out var count))
                {
                    count = 0;
                }

                count++;
                WriteCounts[key] = count;

                if (count == 1)
                {
                    Log.Info($"{key} export path set to {path}");
                }
                else if (count % VerboseSummaryInterval == 0)
                {
                    Log.Info($"{key} snapshots written: {count}");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Failed writing {label ?? envKey} to {path}: {ex.Message}");
            }
        }

        public static Dictionary<string, object> LoadOrNew(string envKey)
        {
            var path = EnvHelper.GetEnvPath(envKey);
            try
            {
                if (File.Exists(path))
                {
                    var text = File.ReadAllText(path);
                    return Json.Deserialize(text) as Dictionary<string, object>;
                }
            }
            catch { }
            return new Dictionary<string, object>();
        }

        public static void MergeAndWrite(string envKey, Action<Dictionary<string, object>> mutator, string label = null)
        {
            var root = LoadOrNew(envKey);
            root["timestamp"] = DateTime.UtcNow.ToString("o");
            mutator(root);
            WriteJson(envKey, root, label);
        }
    }
}
