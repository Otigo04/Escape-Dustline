using System.Collections.Generic;

namespace Dustline.UI
{
    // Reads Resources/Credits.txt: headings with "#", one name per line, what for after "|", notes after "//". Plain C#.
    public static class CreditsList
    {
        public sealed class Line
        {
            public string Name, What;
        }

        public sealed class Block
        {
            public string Title;
            public readonly List<Line> Lines = new List<Line>();
        }

        // Blocks without a name are left out.
        public static List<Block> Read(string text)
        {
            var blocks = new List<Block>();
            Block block = null;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line.StartsWith("//", System.StringComparison.Ordinal))
                    continue;
                if (line[0] == '#')
                {
                    blocks.Add(block = new Block { Title = line.TrimStart('#').Trim() });
                    continue;
                }
                if (block == null)
                    blocks.Add(block = new Block { Title = "" });
                int bar = line.IndexOf('|');
                string name = bar < 0 ? line : line.Substring(0, bar).Trim();
                if (name.Length > 0)
                    block.Lines.Add(new Line { Name = name, What = bar < 0 ? "" : line.Substring(bar + 1).Trim() });
            }
            blocks.RemoveAll(b => b.Lines.Count == 0);
            return blocks;
        }
    }
}
