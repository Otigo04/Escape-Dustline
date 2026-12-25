namespace Dustline.Online
{
    // Compares versions like 0.7.0 and 0.10. Something unreadable counts as 0.
    public static class AppVersion
    {
        public static bool IsOlder(string version, string than)
        {
            string[] a = (version ?? "").Split('.'), b = (than ?? "").Split('.');
            for (int i = 0; i < a.Length || i < b.Length; i++)
            {
                int x = Part(a, i), y = Part(b, i);
                if (x != y)
                    return x < y;
            }
            return false;
        }

        static int Part(string[] parts, int i) => i < parts.Length && int.TryParse(parts[i], out int n) ? n : 0;
    }
}
