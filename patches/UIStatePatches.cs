// Mods/QudStateExtractor/patches/UIStatePatches.cs

/// <summary>
/// Hooks into the modern UI manager tick to export authoritative
/// present-tense UI presence to current_view.json each frame.
/// </summary>

using System;
using System.Reflection;
using HarmonyLib;
using Qud.UI;
using QudStateExtractor.Core;
using QudStateExtractor.Exporters;

namespace QudStateExtractor.Patches
{
    public static class UIStatePatches
    {
        [HarmonyPatch]
        public static class Patch_UIManager_Update
        {
            static MethodBase TargetMethod() => AccessTools.Method(typeof(UIManager), "Update", Type.EmptyTypes);

            [HarmonyPrepare]
            public static bool Prepare()
            {
                var target = TargetMethod();
                if (target == null)
                {
                    Log.Error("UIStatePatches could not find UIManager.Update; UI state export patch disabled.");
                    return false;
                }

                Log.Info("UIStatePatches enabled: UIManager.Update -> UIStateExporter.ExportCurrentView");
                return true;
            }

            [HarmonyPostfix]
            static void Postfix()
            {
                try
                {
                    UIStateExporter.ExportCurrentView();
                }
                catch (Exception ex)
                {
                    Log.Error($"ExportCurrentView (UIManager.Update) failed: {ex.Message}");
                }
            }
        }
    }
}
