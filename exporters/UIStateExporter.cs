// Mods/QudStateExtractor/exporters/UIStateExporter.cs

/// <summary>
/// Exports the present-tense UI presence from the engine into a single
/// authoritative JSON file: current_view.json.
///
/// This exporter is intentionally mechanical and does not attempt to
/// classify UI into gameplay categories; it merely surfaces engine
/// truth for consumption by downstream snapshot code.
/// </summary>

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using XRL.Core;
using Qud.UI;
using QudStateExtractor.Core;
using static QudStateExtractor.Core.ReflectionHelpers;

namespace QudStateExtractor.Exporters
{
    public static class UIStateExporter
    {
        public static void ExportCurrentView()
        {
            try
            {
                // Game and UI singletons
                object gm = null;
                try { gm = GameManager.Instance; } catch { gm = null; }

                var ui = UIManager.instance;
                var win = ui != null ? ui.currentWindow : null;

                // Game view identifiers (via reflection to avoid compile-time
                // dependency on internal fields/properties).
                string currentGameView = ReadString(gm, "CurrentGameView")
                    ?? gm?.GetType().GetProperty("CurrentGameView", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(gm, null)?.ToString();

                string activeGameView = ReadString(gm, "_ActiveGameView")
                    ?? ReadString(gm, "ActiveGameView");

                bool isModernPopup = false;
                if (!string.IsNullOrEmpty(currentGameView))
                {
                    isModernPopup = currentGameView.StartsWith("Popup:")
                        || currentGameView.StartsWith("ModernPopup", StringComparison.OrdinalIgnoreCase);
                }

                // Window identity and flags
                string currentWindowName = CallString(win, "get_name");
                string currentWindowType = win?.GetType()?.FullName;

                bool? currentWindowVisible = ReadBool(win, "Visible");

                bool? currentWindowTakesInput = null;
                if (win != null)
                {
                    try
                    {
                        var mi = win.GetType().GetMethod(
                            "isCurrentWindow",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                        );
                        if (mi != null)
                        {
                            var r = mi.Invoke(win, null);
                            if (r is bool b)
                                currentWindowTakesInput = b;
                        }
                    }
                    catch { }
                }

                int? windowStackDepth = null;
                if (ui != null)
                {
                    try
                    {
                        var stackObj = FP(ui, "windowStack");
                        if (stackObj is ICollection coll)
                            windowStackDepth = coll.Count;
                    }
                    catch { }
                }

                // Passthrough vs modal signal
                bool? passthroughOnTop = null;
                if (ui != null)
                {
                    try
                    {
                        passthroughOnTop = ui.PassthroughOnTop();
                    }
                    catch { }
                }

                // StatusScreens subview enrichment
                Dictionary<string, object> statusScreens = null;
                try
                {
                    var status = StatusScreensScreen.instance;
                    bool inStatus =
                        status != null &&
                        (
                            string.Equals(currentGameView, "StatusScreensScreen", StringComparison.Ordinal) ||
                            string.Equals(win?.GetType()?.FullName, "Qud.UI.StatusScreensScreen", StringComparison.Ordinal)
                        );

                    if (inStatus && status.Screens != null && status.Screens.Count > 0)
                    {
                        int idx = status.CurrentScreen;
                        if (idx < 0)
                            idx = 0;
                        if (idx >= status.Screens.Count)
                            idx = idx % status.Screens.Count;

                        var t = status.Screens[idx];
                        IStatusScreen ss = null;
                        try
                        {
                            ss = t != null ? t.GetComponent<IStatusScreen>() : null;
                        }
                        catch { }

                        statusScreens = new Dictionary<string, object>
                        {
                            ["current_screen_index"] = status.CurrentScreen,
                            ["active_tab"] = ss != null ? ss.GetTabString() : null,
                            ["nav_category"] = ss != null ? ss.GetNavigationCategory() : null,
                            ["active_screen_type"] = ss != null ? ss.GetType().FullName : null,
                        };
                    }
                }
                catch { }

                var subview = new Dictionary<string, object>
                {
                    ["status_screens"] = (object)statusScreens,
                };

                var data = new Dictionary<string, object>
                {
                    ["current_game_view"] = currentGameView,
                    ["active_game_view"] = activeGameView,
                    ["is_modern_popup"] = isModernPopup,

                    ["current_window_name"] = currentWindowName,
                    ["current_window_type"] = currentWindowType,
                    ["current_window_visible"] = currentWindowVisible,
                    ["current_window_takes_input"] = currentWindowTakesInput,

                    ["window_stack_depth"] = windowStackDepth,

                    ["passthrough_on_top"] = passthroughOnTop,
                    ["subview"] = subview,
                };

                var record = new Dictionary<string, object>
                {
                    ["timestamp"] = DateTime.UtcNow.ToString("o"),
                    ["data"] = data,
                };

                ExportWriter.WriteJson("CURRENT_VIEW_FILE_PATH", record, "Current View");
            }
            catch (Exception ex)
            {
                Log.Error($"ExportCurrentView failed: {ex.Message}");
            }
        }
    }
}
