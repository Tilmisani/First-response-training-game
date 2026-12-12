using System.Collections.Generic;
using UnityEngine;

namespace FirstResponse
{
    public sealed class Localization
    {
        readonly Dictionary<string, string[]> rows = new();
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

        public string Get(string key, bool? arabic = null)
            => rows.TryGetValue(key, out var row) ? row[(arabic ?? Arabic) ? 1 : 0] : key;
        public bool Has(string key) => rows.ContainsKey(key);

    }
}
