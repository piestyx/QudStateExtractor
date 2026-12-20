using HarmonyLib;
using QudStateExtractor.Core;

namespace QudStateExtractor
{
    [HarmonyPatch]
    public static class QudStateExtractorInit
    {
        public static void OnModInit()
        {
            // Some loaders call this explicitly. Never probe an output with test data.
            if (EnvHelper.IsVerbose()) Log.Info("QudStateExtractor verbose logging enabled");
            var harmony = new Harmony("QudStateExtractor");
            harmony.PatchAll();
        }
    }
}
