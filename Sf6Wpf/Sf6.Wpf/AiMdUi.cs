using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf
{
    /* AI 回答区：Markdown → FlowDocument，界面不露 **。 */
    internal static class AiMdUi
    {
        public static void Fill(FlowDocument doc, string src)
        {
            string plain;
            string[] lines;
            int i;
            string line;
            Paragraph p;
            switch (doc == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            doc.Blocks.Clear();
            doc.FontFamily = new FontFamily("Microsoft YaHei UI");
            doc.FontSize = 13.5;
            doc.PagePadding = new Thickness(8, 6, 8, 6);
            doc.LineHeight = 22;
            plain = (src ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            lines = plain.Split('\n');
            for (i = 0; i < lines.Length; i++)
            {
                line = lines[i];
                p = new Paragraph { Margin = new Thickness(0, 0, 0, 3) };
                switch (AiMd.Md_IsHead(line) ? 1 : 0)
                {
                    case 1:
                        p.Margin = new Thickness(0, 8, 0, 3);
                        p.Inlines.Add(new Run(AiMd.Md_StripHead(line))
                        {
                            FontWeight = FontWeights.SemiBold,
                            FontSize = 14.5,
                            Foreground = new SolidColorBrush(Color.FromRgb(0x20, 0x2B, 0x36))
                        });
                        break;
                    default:
                        AddRuns(p, line);
                        break;
                }
                doc.Blocks.Add(p);
            }
            switch (doc.Blocks.Count > 0 ? 1 : 0)
            {
                case 0:
                    doc.Blocks.Add(new Paragraph(new Run("")));
                    break;
                default:
                    break;
            }
        }

        private static void AddRuns(Paragraph p, string line)
        {
            string t;
            MatchCollection ms;
            int last;
            int i;
            Match m;
            t = AiMd.Md_CleanLine(line);
            /* 仍可能残留 **，按段加粗 */
            ms = Regex.Matches(t, @"\*\*(.+?)\*\*|__(.+?)__");
            last = 0;
            for (i = 0; i < ms.Count; i++)
            {
                m = ms[i];
                switch (m.Index > last ? 1 : 0)
                {
                    case 1:
                        p.Inlines.Add(new Run(StripLeft(t.Substring(last, m.Index - last))));
                        break;
                    default:
                        break;
                }
                p.Inlines.Add(new Run(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)
                {
                    FontWeight = FontWeights.SemiBold
                });
                last = m.Index + m.Length;
            }
            switch (last < t.Length ? 1 : 0)
            {
                case 1:
                    p.Inlines.Add(new Run(StripLeft(t.Substring(last))));
                    break;
                default:
                    switch (ms.Count > 0 ? 1 : 0)
                    {
                        case 0:
                            p.Inlines.Add(new Run(StripLeft(t)));
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static string StripLeft(string s)
        {
            return AiMd.Md_CleanLine(s ?? "");
        }
    }
}
