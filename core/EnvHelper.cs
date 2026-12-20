using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace QudStateExtractor.Core
{
    public static class EnvHelper
    {
        // Qud applies Harmony patches itself. The first exporter may run without OnModInit.
        private static readonly Lazy<Dictionary<string, string>> Settings =
            new Lazy<Dictionary<string, string>>(Load);
        private static readonly Regex Reference = new Regex(@"\$\{([^{}]*)\}");
        private static readonly ConcurrentDictionary<string, string> Paths =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Func<string, string> ValidatePath = ReadPath;
        private static string _source;

        private static string FindConfig(out string source)
        {
            var assembly = Assembly.GetExecutingAssembly();
            // Also works when Qud compiles the mod in memory and Location is empty.
            source = "the mod folder registered by Qud";
            string root = XRL.ModManager.GetMod(assembly)?.Path;
            if (!string.IsNullOrEmpty(root))
                return Path.IsPathRooted(root) ? Path.Combine(root, ".env") : null;

            if (string.IsNullOrEmpty(assembly.Location)) return null;
            var directory = new DirectoryInfo(Path.GetDirectoryName(assembly.Location));
            source = "the assembly folder";
            if (directory.Name != "ModAssemblies")
                return Path.Combine(directory.FullName, ".env");

            var parent = directory.Parent;
            if (parent == null) return null;
            // A local build sits under the mod. Qud's compiler uses a shared folder.
            source = "the mod folder above ModAssemblies";
            if (parent.Name == "QudStateExtractor" || File.Exists(Path.Combine(parent.FullName, "mod.json")))
                return Path.Combine(parent.FullName, ".env");
            source = "Mods/QudStateExtractor";
            return Path.Combine(parent.FullName, "Mods", "QudStateExtractor", ".env");
        }

        private static Dictionary<string, string> Load()
        {
            var raw = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var resolved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var file = FindConfig(out _source);
                if (!File.Exists(file))
                {
                    Log.Warn($"Missing .env in {_source}. Copy .env.template to .env in the mod folder.");
                    return resolved;
                }

                foreach (string line in File.ReadAllLines(file))
                {
                    int separator = line.IndexOf('=');
                    if (separator < 1 || line.TrimStart().StartsWith("#")) continue;
                    string key = line.Substring(0, separator).Trim();
                    if (key.Length > 0) raw[key] = line.Substring(separator + 1).Trim();
                }

                // Only import HOME. Existing values in the mod's .env take precedence.
                if (!raw.ContainsKey("HOME")) raw["HOME"] = Environment.GetEnvironmentVariable("HOME");
                foreach (string key in raw.Keys) Resolve(key, raw, resolved, 0);
            }
            catch (Exception ex)
            {
                Log.Error($"Cannot load QudStateExtractor .env ({ex.GetType().Name}).");
            }
            return resolved;
        }

        private static string Resolve(string key, Dictionary<string, string> raw,
            Dictionary<string, string> resolved, int depth)
        {
            if (resolved.TryGetValue(key, out var value)) return value;
            if (depth > 64 || !raw.TryGetValue(key, out value) || string.IsNullOrWhiteSpace(value))
                return null;

            // A second visit before expansion finishes is a cycle. Invalidate only
            // the affected settings so that independent overrides still work.
            resolved[key] = null;
            bool valid = true;
            var expanded = Reference.Replace(value, match =>
            {
                string variable = match.Groups[1].Value;
                string part = Resolve(variable, raw, resolved, depth + 1);
                if (part == null)
                {
                    valid = false;
                    return "";
                }

                // Older templates concatenate ${BASE_FILE_PATH} and the filename.
                int next = match.Index + match.Length;
                if (next < value.Length && variable.Equals("BASE_FILE_PATH", StringComparison.OrdinalIgnoreCase))
                    return part.TrimEnd('/') + (value[next] == '/' ? "" : "/");
                return part;
            });
            if (!valid || expanded.Contains("${") || expanded.Length > 4095) return null;
            return resolved[key] = expanded;
        }

        internal static bool IsVerboseEnabledLoaded()
        {
            return Settings.IsValueCreated && IsVerbose();
        }

        public static bool IsVerbose()
        {
            return string.Equals(GetEnvVar("ENABLE_VERBOSE_LOGS"), "true", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetEnvVar(string key, string defaultValue = "")
        {
            return Settings.Value.TryGetValue(key, out var value) && value != null ? value : defaultValue;
        }

        public static string GetEnvPath(string key)
        {
            return Paths.GetOrAdd(key, ValidatePath);
        }

        private static string ReadPath(string key)
        {
            string path = GetEnvVar(key);
            Log.InfoOnce("env-source", $"Using .env from {_source}.");
            // Check Linux path and component limits before the writer creates parents.
            if (path.IndexOf('\0') < 0 && Path.IsPathRooted(path)
                && Encoding.UTF8.GetByteCount(path) < 4096
                && !Array.Exists(path.Split('/'), part => Encoding.UTF8.GetByteCount(part) > 255))
            {
                var name = Path.GetFileName(path);
                if (!string.IsNullOrWhiteSpace(name) && name != "." && name != ".." && !Directory.Exists(path))
                    return path;
            }

            Log.ErrorOnce("env:" + key, $"Check {key} in QudStateExtractor .env. Expected an absolute file path with all variables resolved.");
            return "";
        }
    }
}
