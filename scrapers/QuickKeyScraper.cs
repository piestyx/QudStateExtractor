// Mods/QudStateExtractor/scrapers/QuickKeyScraper.cs

/// <summary> 
/// Different methods required per UI screen for extracting the quick key list
/// and utilising it as an `id` in the export
/// </summary>

using System;
using System.Collections.Generic;
using UnityEngine;
using QudStateExtractor.Core;
using static QudStateExtractor.Core.ReflectionHelpers;

namespace QudStateExtractor.Scrapers
{
    public static class QuickKeyScraper
    {
        // Qud uses the NUL character when a row has no shortcut.
        internal static string QuickKey(object value)
        {
            string key = value?.ToString();
            return string.IsNullOrEmpty(key) || key[0] == '\0' ? "" : key;
        }

        internal static List<Dictionary<string, object>> ExtractAbilityKeys(object screen)
        {
            // BeforeShow assigns all filtered rows before the window becomes current.
            var items = FP(screen, "filteredItems") as System.Collections.IEnumerable;
            if (items == null) return null;
            var keys = new List<Dictionary<string, object>>();
            foreach (var item in items)
            {
                var ability = FP(item, "ability");
                if (ability == null) continue; // Category
                keys.Add(new Dictionary<string, object>
                {
                    ["name"] = ReadString(ability, "DisplayName") ?? "",
                    ["command"] = ReadString(ability, "Command") ?? "",
                    ["quickKey"] = QuickKey(FP(item, "quickKey"))
                });
            }
            return keys;
        }

        public static List<Dictionary<string, object>> ExtractFromCurrentWindow()
        {
            var outList = new List<Dictionary<string, object>>();
            try
            {
                var win = Qud.UI.UIManager.instance?.currentWindow as UnityEngine.Component;
                var go = win?.gameObject;
                if (go == null) return outList;

                var comps = go.GetComponentsInChildren<UnityEngine.Component>(true);
                foreach (var c in comps)
                {
                    if (c == null) continue;
                    var tn = c.GetType().Name;
                    if (!tn.EndsWith("Line", StringComparison.Ordinal)) continue;

                    var ctx = FP(c, "context");
                    var data = FP(ctx, "data");
                    if (data == null) continue;

                    string name =
                        ReadString(data, "name")
                        ?? ReadString(data, "label")
                        ?? ReadString(FP(data, "ability"), "DisplayName")
                        ?? ReadString(FP(data, "item"), "DisplayName")
                        ?? ReadString(FP(data, "power"), "Name")
                        ?? ReadString(FP(data, "skill"), "Name")
                        ?? "";

                    var quick = QuickKey(FP(data, "quickKey"));
                    var hk = ReadString(data, "hotkeyDescription") ?? "";

                    if (!string.IsNullOrEmpty(name))
                    {
                        var entry = new Dictionary<string, object> {
                            ["name"] = StringHelpers.StripQudMarkup(name),
                            ["quickKey"] = quick,
                            ["hotkey"] = hk ?? ""
                        };

                        var rowIndexObj = FP(c, "scrollIndex");
                        if (rowIndexObj is int ri) entry["rowIndex"] = ri;

                        var goObj = FP(data, "go");
                        if (goObj != null)
                        {
                            var goId = ReadString(goObj, "IDIfAssigned")
                                    ?? ReadString(goObj, "id")
                                    ?? ReadString(goObj, "ID");
                            if (!string.IsNullOrEmpty(goId)) entry["goid"] = goId;
                            var bp = ReadString(goObj, "Blueprint");
                            if (!string.IsNullOrEmpty(bp)) entry["bp"] = bp;
                        }
                        
                        var slotStr = ReadString(data, "slot");
                        if (!string.IsNullOrEmpty(slotStr)) entry["slot"] = slotStr;

                        var ability = FP(data, "ability");
                        if (ability != null)
                        {
                            var guid = ReadString(ability, "ID") ?? ReadString(ability, "Guid") ?? "";
                            if (!string.IsNullOrEmpty(guid)) entry["abilityId"] = guid;
                            var cmd = ReadString(ability, "Command") ?? "";
                            if (!string.IsNullOrEmpty(cmd)) entry["command"] = cmd;
                        }

                        var power = FP(data, "power");
                        if (power != null)
                        {
                            var cls = ReadString(power, "Class") ?? "";
                            if (!string.IsNullOrEmpty(cls)) entry["powerClass"] = cls;
                        }
                        
                        var skill = FP(data, "skill");
                        if (skill != null)
                        {
                            var cls = ReadString(skill, "Class") ?? "";
                            if (!string.IsNullOrEmpty(cls)) entry["skillClass"] = cls;
                        }

                        outList.Add(entry);
                    }
                }
            }
            catch { }

            return outList;
        }

        private static object EquippedItem(object item)
        {
            var bodyPart = FP(item, "bodyPart");
            return ReadBool(item, "showCybernetics") == true
                ? FP(bodyPart, "Cybernetics")
                : FP(bodyPart, "Equipped") ?? FP(bodyPart, "DefaultBehavior");
        }

        private static string SpreadKey(object data, int row)
        {
            var spread = FP(data, "spread");
            var codeAt = spread?.GetType().GetMethod("codeAt", new[] { typeof(int) });
            if (codeAt != null && Convert.ToInt32(codeAt.Invoke(spread, new object[] { row })) == 0)
                return "";
            return QuickKey(CallString(spread, "charAt", row));
        }

        // Inventory lines hold the object directly. Equipment lines carry its body part.
        internal static Dictionary<string, object> ExtractEquipmentLineKey(object line)
        {
            var data = FP(FP(line, "context"), "data");
            var go = FP(data, "go") ?? EquippedItem(data);
            var goid = ReadString(go, "IDIfAssigned") ?? ReadString(go, "id");
            if (string.IsNullOrEmpty(goid)) return null;

            if (!(FP(line, "scrollIndex") is int row)) return null;
            var key = SpreadKey(data, row);
            if (key.Length == 0) return null;
            return new Dictionary<string, object> { ["goid"] = goid, ["quickKey"] = key };
        }

        public static List<Dictionary<string, object>> ExtractFromFrameworkScroller(object scroller)
        {
            var outList = new List<Dictionary<string, object>>();
            if (scroller == null) return outList;

            var choices = FP(scroller, "choices") as System.Collections.IEnumerable;
            if (choices == null) return outList;

            int i = 0;
            foreach (var item in choices)
            {
                if (item == null) { i++; continue; }

                if (item.GetType().FullName == "Qud.UI.InventoryLineData")
                {
                    bool isCategory = ReadBool(item, "category") ?? false;
                    if (isCategory) { i++; continue; }

                    string name = StringHelpers.StripQudMarkup(ReadString(item, "displayName") ?? "");
                    var go = FP(item, "go");
                    string goid = ReadString(go, "IDIfAssigned");
                    string bp = ReadString(go, "Blueprint");
                    outList.Add(new Dictionary<string, object> {
                        ["name"] = name ?? "",
                        ["quickKey"] = SpreadKey(item, i),
                        ["hotkey"] = "",
                        ["goid"] = goid ?? "",
                        ["bp"] = bp ?? "",
                        ["rowIndex"] = i
                    });
                }
                else if (item.GetType().FullName == "Qud.UI.EquipmentLineData")
                {
                    var bodyPart = FP(item, "bodyPart");
                    string slot = ReadString(bodyPart, "Name");
                    var equipped = EquippedItem(item);
                    string goid = ReadString(equipped, "IDIfAssigned");
                    string name = StringHelpers.StripQudMarkup(ReadString(equipped, "DisplayName") ?? slot);
                    outList.Add(new Dictionary<string, object> {
                        ["name"] = name ?? "",
                        ["quickKey"] = SpreadKey(item, i),
                        ["hotkey"] = "",
                        ["slot"] = slot ?? "",
                        ["goid"] = goid ?? "",
                        ["rowIndex"] = i
                    });
                }

                i++;
            }
            return outList;
        }

        public static List<Dictionary<string, object>> ExtractFromPickGameObjectScreen(object screen)
        {
            var outList = new List<Dictionary<string, object>>();
            if (screen == null) return outList;

            var listItems = FP(screen, "listItems") as System.Collections.IList;
            if (listItems == null) return outList;

            for (int i = 0; i < listItems.Count; i++)
            {
                var item = listItems[i];
                if (item == null) continue;

                // Skip categories
                var typeVal = FP(item, "type");
                if (typeVal != null && typeVal.ToString().Contains("Category")) continue;

                var go = FP(item, "go");
                if (go == null) continue;

                string name = StringHelpers.StripQudMarkup(ReadString(go, "DisplayName") ?? "");
                string quick = ReadString(item, "hotkeyDescription") ?? "";
                string goid = ReadString(go, "ID") ?? "";
                string bp = ReadString(go, "Blueprint") ?? "";

                // CHANGED: Include items even if name is empty, as long as we have GOID or blueprint
                if (!string.IsNullOrEmpty(goid) || !string.IsNullOrEmpty(bp))
                {
                    outList.Add(new Dictionary<string, object> {
                        ["name"] = name,  // May be empty
                        ["quickKey"] = quick,
                        ["hotkey"] = "",
                        ["goid"] = goid,
                        ["bp"] = bp
                    });
                }
            }
            
            return outList;
        }
    }
}
