using System.Text;
using System.Text.RegularExpressions;

namespace ModbusASCIIClient.Services
{
    /* 去掉模型 Markdown 星号/标题标记，得到可读纯文本。 */
    public static class AiMd
    {
        public static string Md_ToPlain(string src)
        {
            string s;
            string[] lines;
            StringBuilder sb;
            int i;
            string line;
            s = src ?? "";
            s = s.Replace("\r\n", "\n").Replace('\r', '\n');
            s = Regex.Replace(s, "```[a-zA-Z]*\\n?", "\n");
            s = s.Replace("```", "");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "$1");
            s = Regex.Replace(s, @"__(.+?)__", "$1");
            s = Regex.Replace(s, @"(?<!\*)\*(?!\*)([^*]+?)(?<!\*)\*(?!\*)", "$1");
            s = Regex.Replace(s, @"\[(.+?)\]\((.+?)\)", "$1");
            lines = s.Split('\n');
            sb = new StringBuilder();
            for (i = 0; i < lines.Length; i++)
            {
                line = lines[i].TrimEnd();
                line = Regex.Replace(line, @"^#{1,6}\s*", "");
                line = Regex.Replace(line, @"^\s*[-*+]\s+", "· ");
                sb.AppendLine(line);
            }
            return sb.ToString().TrimEnd() + "\r\n";
        }

        public static string Md_CleanLine(string line)
        {
            string s;
            s = line ?? "";
            s = Regex.Replace(s, @"^\s*[-*+]\s+", "· ");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "$1");
            s = Regex.Replace(s, @"__(.+?)__", "$1");
            s = Regex.Replace(s, @"(?<!\*)\*(?!\*)([^*]+?)(?<!\*)\*(?!\*)", "$1");
            return s;
        }

        public static bool Md_IsHead(string line)
        {
            return (line ?? "").TrimStart().StartsWith("#");
        }

        public static string Md_StripHead(string line)
        {
            return Regex.Replace((line ?? "").TrimStart(), @"^#{1,6}\s*", "");
        }
    }
}
