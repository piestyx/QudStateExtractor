// Mods/QudStateExtractor/scrapers/BottomBarScraper.cs

/// <summary> 
/// Scrapes the bottom bar menu options from various UI windows
/// and returns them as a list of dictionaries with "text" and "hotkey" keys
/// </summary>

using System;
using System.Collections.Generic;
using System.Reflection;
using QudStateExtractor.Core;
using static QudStateExtractor.Core.ReflectionHelpers;

namespace QudStateExtractor.Scrapers
{
    public static class BottomBarScraper
    {
        public static List<Dictionary<string, object>> ScrapeFromWindow(UnityEngine.Component window)
        {
            var bottom = new List<Dictionary<string, object>>();
            if (window == null) return bottom;

            var winType = window.GetType().FullName;

            if (winType == "Qud.UI.AbilityManagerScreen")
                bottom.AddRange(ScrapeAbilityManagerBottom(window));
            else if (winType == "Qud.UI.CharacterStatusScreen")
                bottom.AddRange(ScrapeCharacterStatusBottom(window));
            else if (winType == "Qud.UI.StatusScreensScreen")
                bottom.AddRange(ScrapeStatusScreensHubBottom(window));
            else if (winType == "Qud.UI.PickGameObjectScreen")  // ADD THIS
                bottom.AddRange(ScrapePickGameObjectBottom(window));
            else if (winType == "Qud.UI.TradeScreen")  // ADD THIS TOO
                bottom.AddRange(ScrapeTradeScreenBottom(window));
            else
            {
                var parent = FP(window, "statusScreensScreen");
                if (parent != null && parent.GetType().FullName == "Qud.UI.StatusScreensScreen")
                    bottom.AddRange(ScrapeStatusScreensHubBottom(parent));
            }

            bottom.AddRange(ScrapeGenericBottom(window));
            
            var deduped = LocalMenuItemHelpers.DedupMenuItems(bottom);
            
            if (winType == "Qud.UI.AbilityManagerScreen")
                return ReduceToTextHotkeyOnly(deduped);

            return deduped;
        }

        private static List<Dictionary<string, object>> ScrapeGenericBottom(UnityEngine.Component window)
        {
            var bottom = new List<Dictionary<string, object>>();
            
            var fallbackScroller = FP(window, "menuOptionScroller") ?? FP(window, "hotkeyBar");
            bottom.AddRange(HarvestMenuOptionsFromScroller(fallbackScroller));

            var candidates = new[] {
                "vertNav", "horizNav", "controller", "bitsController",
                "categoryBar", "filterBar", "leftNav", "rightNav", "nav", "footerBar"
            };

            foreach (var name in candidates)
            {
                var field = FP(window, name);
                if (field == null) continue;

                if (field.GetType().Name.Contains("NavigationContext"))
                    HarvestBottomFromNavContext(field, bottom);

                var scrollContext = FP(field, "scrollContext");
                if (scrollContext != null)
                    HarvestBottomFromNavContext(scrollContext, bottom);

                var mods = FP(field, "menuOptionDescriptions");
                LocalMenuItemHelpers.HarvestMenuItems(mods, bottom);
            }

            return bottom;
        }

        private static List<Dictionary<string, object>> ScrapeAbilityManagerBottom(UnityEngine.Component window)
        {
            var bottom = new List<Dictionary<string, object>>();
            
            var hotkeyBar = FP(window, "hotkeyBar");
            bottom.AddRange(HarvestMenuOptionsFromScroller(hotkeyBar));
            
            if (bottom.Count == 0)
            {
                var defaults = FP(window, "defaultMenuOptions") as System.Collections.IEnumerable;
                bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(defaults));
            }
            
            return bottom;
        }

        private static List<Dictionary<string, object>> ScrapeCharacterStatusBottom(UnityEngine.Component window)
        {
            var bottom = new List<Dictionary<string, object>>();
            
            // CharacterStatusScreen has its bottom in horizNav context
            var horizNav = FP(window, "horizNav");
            if (horizNav != null)
            {
                var menuOpts = FP(horizNav, "menuOptionDescriptions") as System.Collections.IEnumerable;
                bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(menuOpts));
            }
            return bottom;
        }

        private static List<Dictionary<string, object>> ScrapePickGameObjectBottom(UnityEngine.Component window)
        {
            var bottom = new List<Dictionary<string, object>>();
            
            // Get the hotkeyBar which contains menu options
            var hotkeyBar = FP(window, "hotkeyBar");
            bottom.AddRange(HarvestMenuOptionsFromScroller(hotkeyBar));
            
            // The hotkeyBar should already have the menu options from yieldMenuOptions()
            // which is called in UpdateMenuBars(), but let's also try to get them directly
            
            // Try to call yieldMenuOptions() to get the current menu options
            try
            {
                var yieldMethod = window.GetType().GetMethod("yieldMenuOptions", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                
                if (yieldMethod != null)
                {
                    var result = yieldMethod.Invoke(window, null);
                    if (result is System.Collections.IEnumerable enumerable)
                    {
                        bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(enumerable));
                    }
                }
            }
            catch { }
            
            // Also check navigationContext
            var navContext = FP(window, "navigationContext");
            if (navContext != null)
            {
                var menuOpts = FP(navContext, "menuOptionDescriptions") as System.Collections.IEnumerable;
                bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(menuOpts));
            }
            
            // Check the vertNav context as well
            var vertNav = FP(window, "vertNav");
            if (vertNav != null)
            {
                var scrollContext = FP(vertNav, "scrollContext");
                if (scrollContext != null)
                {
                    var menuOpts = FP(scrollContext, "menuOptionDescriptions") as System.Collections.IEnumerable;
                    bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(menuOpts));
                }
            }
            
            return bottom;
        }

        private static List<Dictionary<string, object>> ScrapeStatusScreensHubBottom(object statusScreens)
        {
            var bottom = new List<Dictionary<string, object>>();

            var ctx = FP(statusScreens, "screenGlobalContext");
            var ctxMenu = FP(ctx, "menuOptionDescriptions") as System.Collections.IEnumerable;
            bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(ctxMenu));

            var defaults = FP(statusScreens, "defaultMenuOptionOrder") as System.Collections.IEnumerable;
            bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(defaults));

            var cs = FP(statusScreens, "CurrentScreen");
            var current = cs is int ii ? ii : 0;
            if (current == 2)
            {
                var scroller = FP(statusScreens, "menuOptionScroller");
                bottom.AddRange(HarvestMenuOptionsFromScroller(scroller));
            }
            return LocalMenuItemHelpers.DedupMenuItems(bottom);
        }

        private static List<Dictionary<string, object>> ScrapeTradeScreenBottom(UnityEngine.Component window)
        {
            var bottom = new List<Dictionary<string, object>>();
            
            // Get the hotkeyBar which contains menu options
            var hotkeyBar = FP(window, "hotkeyBar");
            bottom.AddRange(HarvestMenuOptionsFromScroller(hotkeyBar));
            
            // Also check navigationContext
            var navContext = FP(window, "navigationContext");
            if (navContext != null)
            {
                var menuOpts = FP(navContext, "menuOptionDescriptions") as System.Collections.IEnumerable;
                bottom.AddRange(LocalMenuItemHelpers.HarvestMenuItems(menuOpts));
            }
            return bottom;
        }

        private static List<Dictionary<string, object>> HarvestMenuOptionsFromScroller(object scroller)
        {
            var list = new List<Dictionary<string, object>>();
            if (scroller == null) return list;

            var choices = FP(scroller, "choices");
            LocalMenuItemHelpers.HarvestMenuItems(choices, list);

            var clones = FP(scroller, "selectionClones");
            LocalMenuItemHelpers.HarvestMenuItems(clones, list);

            return list;
        }

        private static void HarvestBottomFromNavContext(object navContext, List<Dictionary<string, object>> into)
        {
            if (navContext == null) return;

            var mods = FP(navContext, "menuOptionDescriptions");
            LocalMenuItemHelpers.HarvestMenuItems(mods, into);

            var controller = FP(navContext, "controller");
            if (controller != null)
            {
                var items = FP(controller, "menuOptionDescriptions");
                LocalMenuItemHelpers.HarvestMenuItems(items, into);
            }
        }

        private static List<Dictionary<string, object>> ReduceToTextHotkeyOnly(IEnumerable<Dictionary<string, object>> items)
        {
            var outList = new List<Dictionary<string, object>>();
            if (items == null) return outList;

            foreach (var d in items)
            {
                if (d == null) continue;
                var text = d.TryGetValue("text", out var tv) ? tv as string : "";
                var hot = d.TryGetValue("hotkey", out var hv) ? hv as string : "";
                if (!string.IsNullOrWhiteSpace(text) || !string.IsNullOrWhiteSpace(hot))
                {
                    outList.Add(new Dictionary<string, object> {
                        ["text"] = LocalStringHelpers.StripQudMarkup(text ?? ""),
                        ["hotkey"] = hot ?? ""
                    });
                }
            }
            return outList;
        }

        public static List<Dictionary<string, object>> KeepTextAndHotkeyOnly(IEnumerable<object> items)
        {
            var outList = new List<Dictionary<string, object>>();
            if (items == null) return outList;

            foreach (var o in items)
            {
                if (o is Dictionary<string, object> d)
                {
                    var text = d.TryGetValue("text", out var tv) ? tv as string : "";
                    var hot = d.TryGetValue("hotkey", out var hv) ? hv as string : "";
                    if (!string.IsNullOrWhiteSpace(text) || !string.IsNullOrWhiteSpace(hot))
                        outList.Add(new Dictionary<string, object> { ["text"] = text ?? "", ["hotkey"] = hot ?? "" });
                }
                else if (o != null)
                {
                    var text = o.ToString();
                    if (!string.IsNullOrWhiteSpace(text))
                        outList.Add(new Dictionary<string, object> { ["text"] = text, ["hotkey"] = "" });
                }
            }
            return outList;
        }

        public static List<Dictionary<string, object>> FilterEquipmentBottom(List<Dictionary<string, object>> items)
        {
            var blacklist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "navigate", "select", "remove keybind", "restore defaults", "laptop defaults"
            };

            var outList = new List<Dictionary<string, object>>();
            foreach (var d in items ?? new List<Dictionary<string, object>>())
            {
                var text = d.TryGetValue("text", out var tv) ? tv as string : "";
                if (!string.IsNullOrWhiteSpace(text) && !blacklist.Contains(text.Trim()))
                    outList.Add(d);
            }
            return outList;
        }

        public static List<Dictionary<string, object>> FilterStatusBottom(List<Dictionary<string, object>> items)
        {
            var blacklist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "navigate", "select", "remove keybind", "restore defaults", "laptop defaults"
            };
            
            var outList = new List<Dictionary<string, object>>();
            foreach (var d in items ?? new List<Dictionary<string, object>>())
            {
                if (d == null) continue;
                var text = d.TryGetValue("text", out var tv) ? tv as string : "";
                var hot = d.TryGetValue("hotkey", out var hv) ? hv as string : "";
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (blacklist.Contains(text.Trim())) continue;
                if (!string.IsNullOrEmpty(hot) && hot.Length == 1 && hot[0] >= 0xE000 && hot[0] <= 0xF8FF)
                    hot = "";
                outList.Add(new Dictionary<string, object> { ["text"] = text ?? "", ["hotkey"] = hot ?? "" });
            }
            return outList;
        }

        private static class LocalMenuItemHelpers
        {
            private static bool _controlMgrChecked;
            private static Type _controlMgrType;

            public static string GetBindingDisplayForCommand(string commandId)
            {
                if (string.IsNullOrEmpty(commandId))
                {
                    return "";
                }

                try
                {
                    if (!_controlMgrChecked)
                    {
                        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            _controlMgrType = asm.GetType("ControlManager", false);
                            if (_controlMgrType != null)
                            {
                                break;
                            }
                        }

                        _controlMgrChecked = true;
                    }

                    if (_controlMgrType == null)
                    {
                        return "";
                    }

                    MethodInfo method = null;
                    var methods = _controlMgrType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    foreach (var candidate in methods)
                    {
                        if (candidate.Name == "getCommandInputDescription")
                        {
                            var parameters = candidate.GetParameters();
                            if (parameters.Length == 5)
                            {
                                method = candidate;
                                break;
                            }
                        }
                    }

                    if (method == null)
                    {
                        return "";
                    }

                    var parameterTypes = method.GetParameters();
                    var inputDeviceType = parameterTypes[3].ParameterType;
                    var enumValue = inputDeviceType.IsEnum ? Enum.ToObject(inputDeviceType, 3) : null;
                    var args = new object[] { commandId, false, false, enumValue, false };
                    return method.Invoke(null, args) as string ?? "";
                }
                catch
                {
                    return "";
                }
            }

            public static void HarvestMenuItems(object maybeEnumerable, List<Dictionary<string, object>> into)
            {
                if (maybeEnumerable == null)
                {
                    return;
                }

                if (maybeEnumerable is System.Collections.IDictionary dictionary)
                {
                    foreach (var value in dictionary.Values)
                    {
                        if (value != null)
                        {
                            into.Add(QudMenuItemToDict(value));
                        }
                    }
                    return;
                }

                if (maybeEnumerable is System.Collections.IEnumerable enumerable)
                {
                    foreach (var entry in enumerable)
                    {
                        if (entry == null)
                        {
                            continue;
                        }

                        object candidate = entry;
                        var valueProp = entry.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (valueProp != null && valueProp.GetIndexParameters().Length == 0)
                        {
                            try
                            {
                                candidate = valueProp.GetValue(entry, null) ?? entry;
                            }
                            catch
                            {
                            }
                        }

                        bool hasAnyText =
                            FP(candidate, "text") is string ||
                            FP(candidate, "Description") is string ||
                            FP(candidate, "Text") is string ||
                            FP(candidate, "Label") is string ||
                            FP(candidate, "label") is string ||
                            FP(candidate, "name") is string;

                        if (hasAnyText)
                        {
                            into.Add(QudMenuItemToDict(candidate));
                        }
                    }
                }
            }

            public static List<Dictionary<string, object>> HarvestMenuItems(object maybeEnumerable)
            {
                var list = new List<Dictionary<string, object>>();
                HarvestMenuItems(maybeEnumerable, list);
                return list;
            }

            public static List<Dictionary<string, object>> DedupMenuItems(List<Dictionary<string, object>> items)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var outList = new List<Dictionary<string, object>>(items.Count);
                foreach (var item in items)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    var text = (item.TryGetValue("text", out var textObj) ? textObj as string : "") ?? "";
                    var command = (item.TryGetValue("command", out var commandObj) ? commandObj as string : "") ?? "";
                    var hotkey = (item.TryGetValue("hotkey", out var hotkeyObj) ? hotkeyObj as string : "") ?? "";

                    if (string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(command) && string.IsNullOrWhiteSpace(hotkey))
                    {
                        continue;
                    }
                    if (text.Contains("KeyMenuOption"))
                    {
                        continue;
                    }

                    var key = text + "|" + command + "|" + hotkey;
                    if (seen.Add(key))
                    {
                        outList.Add(item);
                    }
                }

                return outList;
            }

            private static Dictionary<string, object> QudMenuItemToDict(object item)
            {
                if (item == null)
                {
                    return new Dictionary<string, object>();
                }

                var dict = new Dictionary<string, object>
                {
                    ["text"] = GetStringField(item, "text", "Description", "Text", "Label", "label", "name"),
                    ["command"] = GetStringField(item, "command", "Command", "InputCommand", "id"),
                    ["hotkey"] = GetStringField(item, "hotkey", "Hotkey"),
                    ["simpleText"] = GetStringField(item, "simpleText")
                };

                if (string.IsNullOrEmpty((string)dict["hotkey"]) && !string.IsNullOrEmpty((string)dict["command"]))
                {
                    dict["hotkey"] = GetBindingDisplayForCommand((string)dict["command"]) ?? "";
                }

                return dict;
            }

            private static string GetStringField(object item, params string[] names)
            {
                foreach (var name in names)
                {
                    var value = FP(item, name) as string;
                    if (value != null)
                    {
                        return value;
                    }
                }

                return "";
            }
        }

        private static class LocalStringHelpers
        {
            public static string StripQudMarkup(string value)
            {
                if (string.IsNullOrEmpty(value))
                {
                    return value;
                }

                var output = new System.Text.StringBuilder(value.Length);
                int depth = 0;
                for (int i = 0; i < value.Length; i++)
                {
                    if (i + 1 < value.Length && value[i] == '{' && value[i + 1] == '{')
                    {
                        depth++;
                        i++;
                        continue;
                    }

                    if (i + 1 < value.Length && value[i] == '}' && value[i + 1] == '}')
                    {
                        depth = Math.Max(0, depth - 1);
                        i++;
                        continue;
                    }

                    if (depth == 0 && !char.IsControl(value[i]))
                    {
                        output.Append(value[i]);
                    }
                }

                return output.ToString().Trim();
            }
        }
    }
}
