// Mods/QudStateExtractor/scrapers/StringHelpers.cs

/// <summary> 
/// Methods that can be utilised to strip formatting from text during
/// export instead of leaving raw Qud markup in place and stripping with Python later
/// </summary>

using System;
using System.Text;

namespace QudStateExtractor.Scrapers
{
    public static class StringHelpers
    {
        public static string StripQudMarkup(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length);
            int depth = 0;
            for (int i = 0; i < s.Length; i++)
            {
                // Keep the visible part of {{colour|text}}, including nested labels.
                if (i + 1 < s.Length && s[i] == '{' && s[i + 1] == '{')
                {
                    int start = i + 2;
                    int end = start;
                    while (end < s.Length && s[end] != '|' && s[end] != '}' && s[end] != '{') end++;
                    i = end < s.Length && s[end] == '|' ? end : start - 1;
                    depth++;
                }
                else if (depth > 0 && i + 1 < s.Length && s[i] == '}' && s[i + 1] == '}')
                {
                    depth--;
                    i++;
                }
                else if (!char.IsControl(s[i])) sb.Append(s[i]);
            }
            return sb.ToString().Trim();
        }

        public static string StripQudMarkupKeepText(string s) => StripQudMarkup(s);
    }
}
