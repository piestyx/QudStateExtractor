// Mods/QudStateExtractor/core/EnvHelper.cs

/// <summary>
/// File to read .env file and provide environment variable access
/// </summary>

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace QudStateExtractor.Core
{
    public static class EnvHelper
    {
        private static Dictionary<string, string> _envVars;
        private static bool _initialized = false;

        private static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _envVars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string dllDir = Path.GetDirectoryName(dllPath);  // Gets ModAssemblies/
                string gameDir = Path.GetDirectoryName(dllDir);  // Gets CavesOfQud/
                string modsDir = Path.Combine(gameDir, "Mods");
                string modRoot = Path.Combine(modsDir, "QudStateExtractor");
                string envPath = Path.Combine(modRoot, ".env");

                Log.Info($"DLL at: {dllPath}");
                Log.Info($"Mod root: {modRoot}");
                Log.Info($"Looking for .env at: {envPath}");

                if (!File.Exists(envPath))
                {
                    Log.Warn($".env file not found at: {envPath}");
                    return;
                }

                var lines = File.ReadAllLines(envPath);

                // First pass: load all raw values
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                    {
                        continue;
                    }

                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2)
                    {
                        continue;
                    }

                    var key = parts[0].Trim();
                    var value = parts[1].Trim();
                    _envVars[key] = value;
                }

                // Second pass: expand variables
                foreach (var key in new List<string>(_envVars.Keys))
                {
                    _envVars[key] = ExpandVariables(_envVars[key]);
                }

                Log.Info($"Successfully loaded .env from: {envPath}");
                Log.Info($"BASE_FILE_PATH resolved to: {GetEnvVar("BASE_FILE_PATH")}");
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to load .env: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private static string ExpandVariables(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            var regex = new Regex(@"\$\{([^}]+)\}");
            var result = value;

            var matches = regex.Matches(value);
            foreach (Match match in matches)
            {
                var varName = match.Groups[1].Value;
                if (_envVars.TryGetValue(varName, out var varValue))
                {
                    varValue = ExpandVariables(varValue);
                    result = result.Replace(match.Value, varValue);
                }
                else
                {
                    Log.Warn($"Environment variable not found: {varName}");
                }
            }

            return result;
        }

        // Non-initializing verbose check so Log.Info can safely be called during env bootstrap.
        internal static bool IsVerboseEnabledLoaded()
        {
            return _envVars != null
                && _envVars.TryGetValue("ENABLE_VERBOSE_LOGS", out var verbose)
                && verbose.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetEnvVar(string key, string defaultValue = "")
        {
            Initialize();
            return _envVars.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public static string GetEnvPath(string key)
        {
            Initialize();
            var path = GetEnvVar(key);

            if (string.IsNullOrEmpty(path))
            {
                Log.Error($"Environment variable '{key}' not found or empty in .env file. Available keys: {string.Join(", ", _envVars.Keys)}");
                return "";
            }

            Log.InfoOnce("env-path:" + key, $"GetEnvPath({key}) = {path}");

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                try
                {
                    Directory.CreateDirectory(dir);
                    Log.Info($"Created directory: {dir}");
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to create directory {dir}: {ex.Message}");
                }
            }

            return path;
        }

        public static void DebugPrintAllVars()
        {
            Initialize();
            Log.Info($"Loaded {_envVars.Count} environment variables:");
            foreach (var kvp in _envVars)
            {
                Log.Info($"  {kvp.Key} = {kvp.Value}");
            }
        }

        public static bool IsVerbose()
        {
            Initialize();
            return IsVerboseEnabledLoaded();
        }
    }
}
