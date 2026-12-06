using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace RMPLAYER
{
    class ini
    {
        public static Dictionary<string, string> LoadIni(string path)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return d;

            string section = "";
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;

                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    section = line.Substring(1, line.Length - 2) + ".";
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                d[section + line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return d;
        }

        public static void SaveIni(string path, Dictionary<string, string> d)
        {
            var lines = new List<string>();
            foreach (var kv in d) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(path, lines.ToArray());
        }
    }
}
