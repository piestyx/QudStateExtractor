using UnityEngine;

namespace QudStateExtractor.Core
{
    public static class Log
    {
        private const string Prefix = "[Narrator]";

        // Verbose-only logs are enabled by ENABLE_VERBOSE_LOGS=true in .env.
        public static void Info(string message)
        {
            if (!EnvHelper.IsVerboseEnabledLoaded())
            {
                return;
            }

            Debug.Log($"{Prefix} {message}");
        }

        public static void Warn(string message)
        {
            Debug.LogWarning($"{Prefix} {message}");
        }

        public static void Error(string message)
        {
            Debug.LogError($"{Prefix} {message}");
        }
    }
}
