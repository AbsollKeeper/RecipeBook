using System.Collections.Generic;
using System.Text;

namespace RecipeBook
{
    // When each material was first held (for the Materials tab's "Newest" view), saved on the character like the
    // recipe unlocks. The game keeps the set of materials you have held (Player.m_knownMaterial) but not when.
    // Every few seconds, if that set grew, each new material gets today's date. What you already held when the book
    // first looked is the baseline: undated, it sorts after the dated ones.
    internal static class MatLog
    {
        private const string SaveKey = "RecipeBook_mats", BaseKey = "RecipeBook_matbase";
        private static readonly System.Reflection.FieldInfo KnownField = HarmonyLib.AccessTools.Field(typeof(Player), "m_knownMaterial");
        private static int _lastCount = -1;
        private static Player _lastPlayer;
        private static float _next;

        internal static Dictionary<string, Unlocks.Info> Load(Player p)
        {
            Dictionary<string, Unlocks.Info> d = new Dictionary<string, Unlocks.Info>();
            string v;
            if (p == null || !p.m_customData.TryGetValue(SaveKey, out v) || string.IsNullOrEmpty(v)) return d;
            int order = 0;
            foreach (string line in v.Split('\n'))
            {
                int tab = line.LastIndexOf('\t');
                if (tab <= 0) continue;
                int day;
                if (!int.TryParse(line.Substring(tab + 1), out day)) day = -1;
                d[line.Substring(0, tab)] = new Unlocks.Info { Order = ++order, Day = day };
            }
            return d;
        }

        internal static void Watch(Player p)
        {
            if (p == null || UnityEngine.Time.time < _next) return;
            _next = UnityEngine.Time.time + 3f;
            HashSet<string> known = Known(p);
            if (known == null) return;
            if (p == _lastPlayer && known.Count == _lastCount) return;
            _lastPlayer = p;
            _lastCount = known.Count;
            Check(p);
        }

        private static HashSet<string> Known(Player p) { return KnownField != null ? KnownField.GetValue(p) as HashSet<string> : null; }

        internal static void Check(Player p)
        {
            HashSet<string> known = Known(p);
            if (p == null || known == null) return;
            string b;
            if (!p.m_customData.TryGetValue(BaseKey, out b))
            {
                p.m_customData[BaseKey] = string.Join("|", new List<string>(known).ToArray());
                return;
            }
            HashSet<string> baseSet = new HashSet<string>(b.Split('|'));
            Dictionary<string, Unlocks.Info> d = Load(p);
            string v;
            p.m_customData.TryGetValue(SaveKey, out v);
            StringBuilder sb = new StringBuilder(v ?? "");
            int day = EnvMan.instance != null ? EnvMan.instance.GetDay() : -1;
            bool added = false;
            foreach (string n in known)
            {
                if (string.IsNullOrEmpty(n) || baseSet.Contains(n) || d.ContainsKey(n)) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(n.Replace("\n", "").Replace("\t", "")).Append('\t').Append(day);
                added = true;
            }
            if (added) p.m_customData[SaveKey] = sb.ToString();
        }
    }
}
