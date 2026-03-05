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

        public static void Info(string message)
        {
            if (!EnvHelper.IsVerboseEnabledLoaded()) return;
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
            if (_once.Contains(key)) return;
            _once.Add(key);
            Error(message);
        }

        public static void ErrorThrottled(string key, float minSeconds, string message)
        {
            var now = Time.realtimeSinceStartup;
            if (_last.TryGetValue(key, out var last) && (now - last) < minSeconds) return;
            _last[key] = now;
            Error(message);
        }

        public static void WarnThrottled(string key, float minSeconds, string message)
        {
            var now = Time.realtimeSinceStartup;
            if (_last.TryGetValue(key, out var last) && (now - last) < minSeconds) return;
            _last[key] = now;
            Warn(message);
        }
    }
}