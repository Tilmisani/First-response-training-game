using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FirstResponse
{
    public sealed class Localization
    {
        readonly Dictionary<string, string[]> rows = new();
        readonly Dictionary<string, string> shaped = new();
        public bool Arabic { get; set; }
        public IEnumerable<string> Keys => rows.Keys;
        public Localization(TextAsset table)
        {
            foreach (string row in table.text.Split('\n'))
            {
                var cells = row.TrimEnd('\r').Split('\t');
                if (cells.Length == 3)
                    rows.Add(cells[0], new[] { cells[1], cells[2] });
            }
        }

        public string Get(string key) => rows.TryGetValue(key, out var row) ? row[Arabic ? 1 : 0] : key;
        public bool Has(string key) => rows.ContainsKey(key);

        public string Visual(string line)
        {
            if (!Arabic || string.IsNullOrEmpty(line)) return line;
            if (!shaped.TryGetValue(line, out string result))
            {
                result = ArabicDisplay.Reorder(line);
                if (shaped.Count >= 2048) shaped.Clear();
                shaped.Add(line, result);
            }
            return result;
        }

        public string Wrap(string logical, Func<string, float> widthOf, float width)
        {
            if (!Arabic) return logical;
            var lines = new List<string>();
            foreach (string paragraph in logical.Split('\n'))
            {
                string line = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && widthOf(Visual(next)) > width)
                    {
                        lines.Add(Visual(line));
                        line = word;
                    }
                    else line = next;
                }
                lines.Add(Visual(line));
            }
            return string.Join("\n", lines);
        }
    }

    // Windows ICU resolves visual ordering and joining. Shape logical text before reordering
    // and keep the pinned UTF-16 buffer alive while ICU references it.
    public static class ArabicDisplay
    {
        const string Library = "icu.dll";
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int u_shapeArabic([In] char[] input, int length, [Out] char[] output, int capacity, uint options, ref int status);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern IntPtr ubidi_open();
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern void ubidi_setPara(IntPtr bidi, IntPtr text, int length, byte level, IntPtr levels, ref int status);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int ubidi_writeReordered(IntPtr bidi, [Out] char[] text, int capacity, ushort options, ref int status);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern void ubidi_close(IntPtr bidi);

        public static string Reorder(string text)
        {
            if (text.Length == 0) return text;
            var letters = new char[text.Length * 2 + 8];
            var output = new char[letters.Length];
            int status = 0;
            int length = u_shapeArabic(text.ToCharArray(), text.Length, letters, letters.Length, 8, ref status);
            if (status > 0) throw new InvalidOperationException("ICU shaping error " + status);
            var memory = GCHandle.Alloc(letters, GCHandleType.Pinned);
            var bidi = ubidi_open();
            try
            {
                ubidi_setPara(bidi, memory.AddrOfPinnedObject(), length, 1, IntPtr.Zero, ref status);
                int count = ubidi_writeReordered(bidi, output, output.Length, 2 | 8, ref status);
                if (status > 0) throw new InvalidOperationException("ICU bidi error " + status);
                return new string(output, 0, count);
            }
            finally
            {
                ubidi_close(bidi);
                memory.Free();
            }
        }
    }
}

