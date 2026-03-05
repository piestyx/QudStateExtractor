using HarmonyLib;
using System.IO;
using System.Reflection;
using QudStateExtractor.Core;

namespace QudStateExtractor
{
    [HarmonyPatch]
    public static class QudStateExtractorInit
    {
        public static void OnModInit()
        {
            Log.Info("========== QudStateExtractor Initializing ==========");
            
            // Force EnvHelper initialization early
            var testPath = EnvHelper.GetEnvPath("AGENT_FILE_PATH");
            Log.Info($"Test path resolution: AGENT_FILE_PATH = {testPath}");
            
            if (EnvHelper.IsVerbose())
            {
                EnvHelper.DebugPrintAllVars();
                Log.Info("Verbose logging enabled");
            }

            // Log DLL path and expected .env path
            string dllPath = Assembly.GetExecutingAssembly().Location;
            string envPath = Path.Combine(Path.GetDirectoryName(dllPath), ".env");

            Log.Info($"DLL location: {dllPath}");
            Log.Info($".env expected at: {envPath}");

            if (File.Exists(envPath))
            {
                Log.Info("Found .env file");
                // Read and log first few non-comment lines
                var lines = File.ReadAllLines(envPath);
                int count = 0;
                foreach (var line in lines)
                {
                    if (!string.IsNullOrWhiteSpace(line) && !line.TrimStart().StartsWith("#"))
                    {
                        Log.Info($".env line: {line}");
                        if (++count >= 3) break;
                    }
                }
            }
            else
            {
                Log.Warn($"No .env file found at: {envPath}");
            }

            var harmony = new Harmony("QudStateExtractor");
            harmony.PatchAll();  // Don't assign - it returns void
            Log.Info("Harmony.PatchAll() completed");
            
            // TEST: Write a simple file to verify paths work
            try
            {
                var exportTestPath = EnvHelper.GetEnvPath("AGENT_FILE_PATH");
                File.WriteAllText(exportTestPath, $"{{\"test\":\"init at {System.DateTime.Now}\"}}\n");
                Log.Info($"Test file written to: {exportTestPath}");
            }
            catch (System.Exception ex)
            {
                Log.Error($"Test file write failed: {ex.Message}");
            }
            
            Log.Info("========== QudStateExtractor Init Complete ==========");
        }
    }
}
