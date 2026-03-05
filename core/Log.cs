using System;
using System.Collections.Generic;
using UnityEngine;

namespace QudStateExtractor.Core
{
    public static class Log
    {
        private const string Prefix = "[Narrator]";
        private static readonly HashSet<string> _once = new HashSet<string>();
        private static readonly Dictionary<string, float> _last = new Dictionary<string, float>();
        private static readonly object _sync = new object();

        public static void Info(string message)
        {
            if (!EnvHelper.IsVerboseEnabledLoaded()) return;
            Debug.Log($"{Prefix} {message}");
        }

        public static void InfoOnce(string key, string message)
        {
            if (!EnvHelper.IsVerboseEnabledLoaded()) return;
            if (!TryOnce("info:" + key)) return;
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

        public static void ErrorOnce(string key, string message)
        {
            if (!TryOnce("error:" + key)) return;
            Error(message);
        }

        public static void ErrorThrottled(string key, float minSeconds, string message)
        {
            if (!TryThrottle("error:" + key, minSeconds)) return;
            Error(message);
        }

        public static void WarnThrottled(string key, float minSeconds, string message)
        {
            if (!TryThrottle("warn:" + key, minSeconds)) return;
            Warn(message);
        }

        private static bool TryOnce(string key)
        {
            lock (_sync)
            {
                if (_once.Contains(key))
                {
                    return false;
                }

                _once.Add(key);
                return true;
            }
        }

        private static bool TryThrottle(string key, float minSeconds)
        {
            if (minSeconds <= 0f)
            {
                return true;
            }

            var now = Time.realtimeSinceStartup;
            lock (_sync)
            {
                float last;
                if (_last.TryGetValue(key, out last) && (now - last) < minSeconds)
                {
                    return false;
                }

                _last[key] = now;
                return true;
            }
        }
    }
}
