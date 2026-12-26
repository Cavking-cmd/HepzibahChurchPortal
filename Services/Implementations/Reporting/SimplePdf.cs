using System.Globalization;
using System.Text;

namespace ChurchPortal.Services.Implementations.Reporting
{
    /// <summary>
    /// A small PDF writer for server-side reports (no extra packages): a title block, headings,
    /// paragraphs, summary figures, bar charts and tables that continue across pages, with
    /// "Page X of Y" on every page. Text uses the built-in Helvetica fonts, so characters outside
    /// Latin-1 are replaced.
    /// </summary>
    public sealed class SimplePdf
    {
        private const double PageWidth = 612;   // US Letter, portrait
        private const double PageHeight = 792;
        private const double Margin = 44;
        private const double ContentWidth = PageWidth - Margin * 2;
        private const double Bottom = Margin + 28;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Colours (r g b, 0-1)
        private const string Ink = "0.120 0.140 0.200";
        private const string Muted = "0.420 0.450 0.500";
        private const string Rule = "0.820 0.840 0.870";
        private const string Accent = "0.184 0.333 0.592";
        private const string Band = "0.950 0.960 0.980";
        private const string Stripe = "0.980 0.980 0.990";
        private const string White = "1.000 1.000 1.000";

        private readonly string _organisation;
        private readonly string _title;
        private readonly string _footer;
        private readonly List<StringBuilder> _pages = new();
        private StringBuilder _page = new();
        private double _y;

        public SimplePdf(string organisation, string title, string? subtitle, IEnumerable<string> meta, string footer)
        {
            _organisation = organisation;
            _title = title;
            _footer = footer;

            NewPage();
            Text(Margin, _y - 10, 9, organisation.ToUpperInvariant(), true, Accent);
            _y -= 34;
            foreach (var line in Wrap(title, ContentWidth, 20, true))
            {
                Text(Margin, _y, 20, line, true, Ink);
                _y -= 24;
            }

            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                Text(Margin, _y, 11, subtitle!, false, Muted);
                _y -= 16;
            }

            foreach (var line in meta)
            {
                Text(Margin, _y, 9, line, false, Muted);
                _y -= 13;
            }

            _y -= 4;
            Line(Margin, _y, PageWidth - Margin, _y, Accent, 1.2);
            _y -= 20;
        }

        // ------------------------------------------------------------------ blocks

        public void Heading(string text)
        {
            Ensure(60);
            _y -= 4;
            Text(Margin, _y - 13, 13, text, true, Accent);
            _y -= 20;
            Line(Margin, _y, Margin + 40, _y, Accent, 1.5);
            _y -= 14;
        }

        public void Paragraph(string text, bool muted = false)
        {
            foreach (var line in Wrap(text, ContentWidth, 9.5, false))
            {
                Ensure(14);
                Text(Margin, _y - 9.5, 9.5, line, false, muted ? Muted : Ink);
                _y -= 13.5;
            }

            _y -= 6;
        }

        /// <summary>Boxes with a label, a big value and an optional note, several per row.</summary>
        public void Stats(IReadOnlyList<(string Label, string Value, string? Note)> items, int columns = 4)
        {
            const double gap = 8;
            const double boxHeight = 48;
            var boxWidth = (ContentWidth - gap * (columns - 1)) / columns;
            for (var i = 0; i < items.Count; i += columns)
            {
                Ensure(boxHeight + gap);
                for (var j = 0; j < columns && i + j < items.Count; j++)
                {
                    var item = items[i + j];
                    var x = Margin + j * (boxWidth + gap);
                    Rect(x, _y - boxHeight, boxWidth, boxHeight, Band);
                    Rect(x, _y - boxHeight, 2.5, boxHeight, Accent);
                    Text(x + 10, _y - 15, 7.5, Fit(item.Label.ToUpperInvariant(), boxWidth - 16, 7.5, true), true, Muted);
                    Text(x + 10, _y - 33, 15, Fit(item.Value, boxWidth - 16, 15, true), true, Ink);
                    if (!string.IsNullOrWhiteSpace(item.Note))
                    {
                        Text(x + 10, _y - 43, 7, Fit(item.Note!, boxWidth - 16, 7, false), false, Muted);
                    }
                }

                _y -= boxHeight + gap;
            }

            _y -= 8;
        }

        /// <summary>A vertical bar chart with one value per label.</summary>
        public void Bars(string title, IReadOnlyList<string> labels, IReadOnlyList<double> values, double height = 150)
        {
            if (labels.Count == 0)
            {
                return;
            }

            Ensure(height + 60);
            Text(Margin, _y - 11, 11, title, true, Ink);
            _y -= 26;

            const double axisWidth = 34;
            var plotX = Margin + axisWidth;
            var plotWidth = ContentWidth - axisWidth;
            var plotBottom = _y - height;
            var max = values.Count == 0 ? 0 : values.Max();
            var (scaleMax, step) = NiceScale(max);

            for (var tick = 0.0; tick <= scaleMax + 1e-9; tick += step)
            {
                var ty = plotBottom + tick / scaleMax * height;
                Line(plotX, ty, plotX + plotWidth, ty, tick == 0 ? Muted : Rule, tick == 0 ? 0.8 : 0.4);
                var label = Compact(tick);
                Text(plotX - 5 - Measure(label, 7, false), ty - 2.5, 7, label, false, Muted);
            }

            var slot = plotWidth / labels.Count;
            var barWidth = Math.Max(2, Math.Min(28, slot * 0.6));
            var labelEvery = Math.Max(1, (int)Math.Ceiling(labels.Count * 40 / plotWidth));
            for (var i = 0; i < labels.Count; i++)
            {
                var value = i < values.Count ? values[i] : 0;
                var mid = plotX + slot * (i + 0.5);
                if (value > 0)
                {
                    var top = plotBottom + value / scaleMax * height;
                    Rect(mid - barWidth / 2, plotBottom, barWidth, top - plotBottom, Accent);
                    if (labels.Count <= 16)
                    {
                        var v = Compact(value);
                        Text(mid - Measure(v, 7, true) / 2, top + 3, 7, v, true, Ink);
                    }
                }

                if (i % labelEvery == 0)
                {
                    var l = Fit(labels[i], slot * labelEvery - 2, 7, false);
                    Text(mid - Measure(l, 7, false) / 2, plotBottom - 11, 7, l, false, Muted);
                }
            }

            _y = plotBottom - 26;
        }

        /// <param name="widths">Relative column widths.</param>
        /// <param name="rightAlign">Which columns are right-aligned (numbers).</param>
        /// <param name="totalRow">Draw the last row bold, as totals.</param>
        public void Table(string? title, IReadOnlyList<string> headers, IReadOnlyList<double> widths, IReadOnlyList<bool> rightAlign,
            IReadOnlyList<string[]> rows, bool totalRow = false, string? emptyText = null)
        {
            const double headerHeight = 20;
            const double rowHeight = 16;
            const double size = 8;
            var totalWeight = widths.Sum();
            var cols = widths.Select(w => w / totalWeight * ContentWidth).ToArray();

            void DrawHeader()
            {
                Rect(Margin, _y - headerHeight, ContentWidth, headerHeight, Accent);
                var x = Margin;
                for (var i = 0; i < headers.Count; i++)
                {
                    var label = Fit(headers[i], cols[i] - 8, size, true);
                    var tx = rightAlign[i] ? x + cols[i] - 4 - Measure(label, size, true) : x + 4;
                    Text(tx, _y - 13.5, size, label, true, White);
                    x += cols[i];
                }

                _y -= headerHeight;
            }

            Ensure(headerHeight + rowHeight * Math.Min(3, Math.Max(1, rows.Count)) + (title != null ? 22 : 0));
            if (title != null)
            {
                Text(Margin, _y - 11, 11, title, true, Ink);
                _y -= 22;
            }

            DrawHeader();

            if (rows.Count == 0)
            {
                Text(Margin + 4, _y - 12, size, emptyText ?? "Nothing recorded.", false, Muted);
                _y -= rowHeight;
            }

            for (var r = 0; r < rows.Count; r++)
            {
                if (_y - rowHeight < Bottom)
                {
                    NewPage(continued: true);
                    if (title != null)
                    {
                        Text(Margin, _y - 11, 9, title + " (continued)", true, Muted);
                        _y -= 18;
                    }

                    DrawHeader();
                }

                var isTotal = totalRow && r == rows.Count - 1;
                if (isTotal)
                {
                    Rect(Margin, _y - rowHeight, ContentWidth, rowHeight, Band);
                    Line(Margin, _y, Margin + ContentWidth, _y, Accent, 0.9);
                }
                else if (r % 2 == 1)
                {
                    Rect(Margin, _y - rowHeight, ContentWidth, rowHeight, Stripe);
                }

                var x = Margin;
                for (var i = 0; i < headers.Count; i++)
                {
                    var cell = Fit(i < rows[r].Length ? rows[r][i] ?? string.Empty : string.Empty, cols[i] - 8, size, isTotal);
                    var tx = rightAlign[i] ? x + cols[i] - 4 - Measure(cell, size, isTotal) : x + 4;
                    Text(tx, _y - 11, size, cell, isTotal, Ink);
                    x += cols[i];
                }

                _y -= rowHeight;
                Line(Margin, _y, Margin + ContentWidth, _y, Rule, 0.4);
            }

            _y -= 18;
        }

        // ------------------------------------------------------------------ output

        public byte[] Build()
        {
            // Footers need the page count, so they are drawn last.
            for (var i = 0; i < _pages.Count; i++)
            {
                _page = _pages[i];
                Line(Margin, Margin + 6, PageWidth - Margin, Margin + 6, Rule, 0.4);
                Text(Margin, Margin - 6, 7.5, _footer, false, Muted);
                var number = $"Page {i + 1} of {_pages.Count}";
                Text(PageWidth - Margin - Measure(number, 7.5, false), Margin - 6, 7.5, number, false, Muted);
            }

            var objects = new List<string>
            {
                string.Empty, // object numbers start at 1
                "<< /Type /Catalog /Pages 2 0 R >>",
                string.Empty, // pages, filled below
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
            };

            var kids = new List<string>();
            foreach (var page in _pages)
            {
                var stream = page.ToString();
                var length = Latin1.GetByteCount(stream);
                objects.Add($"<< /Length {length} >>\nstream\n{stream}\nendstream");
                var contentId = objects.Count - 1;
                objects.Add(
                    $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth.ToString(Inv)} {PageHeight.ToString(Inv)}] " +
                    $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>");
                kids.Add($"{objects.Count - 1} 0 R");
            }

            objects[2] = $"<< /Type /Pages /Kids [{string.Join(" ", kids)}] /Count {_pages.Count} >>";

            using var output = new MemoryStream();
            var offsets = new long[objects.Count];
            void Write(string s)
            {
                var bytes = Latin1.GetBytes(s);
                output.Write(bytes, 0, bytes.Length);
            }

            Write("%PDF-1.4\n");
            for (var id = 1; id < objects.Count; id++)
            {
                offsets[id] = output.Position;
                Write($"{id} 0 obj\n{objects[id]}\nendobj\n");
            }

            var xref = output.Position;
            var sb = new StringBuilder();
            sb.Append($"xref\n0 {objects.Count}\n0000000000 65535 f \n");
            for (var id = 1; id < objects.Count; id++)
            {
                sb.Append(offsets[id].ToString("D10", Inv)).Append(" 00000 n \n");
            }

            sb.Append($"trailer\n<< /Size {objects.Count} /Root 1 0 R >>\nstartxref\n{xref.ToString(Inv)}\n%%EOF\n");
            Write(sb.ToString());
            return output.ToArray();
        }

        // ------------------------------------------------------------------ drawing helpers

        private static readonly Encoding Latin1 = Encoding.Latin1;

        private void NewPage(bool continued = false)
        {
            _page = new StringBuilder();
            _pages.Add(_page);
            _y = PageHeight - Margin;
            if (continued)
            {
                Text(Margin, _y - 8, 8, $"{_organisation} - {_title}", false, Muted);
                _y -= 16;
                Line(Margin, _y, PageWidth - Margin, _y, Rule, 0.6);
                _y -= 16;
            }
        }

        private void Ensure(double height)
        {
            if (_y - height < Bottom)
            {
                NewPage(continued: true);
            }
        }

        private static string N(double v) => v.ToString("0.##", Inv);

        private void Text(double x, double y, double size, string content, bool bold, string color)
        {
            _page.Append("BT /").Append(bold ? "F2" : "F1").Append(' ').Append(N(size)).Append(" Tf ")
                .Append(color).Append(" rg 1 0 0 1 ").Append(N(x)).Append(' ').Append(N(y)).Append(" Tm (")
                .Append(Escape(Sanitize(content))).Append(") Tj ET\n");
        }

        private void Rect(double x, double y, double w, double h, string color)
        {
            _page.Append(color).Append(" rg ").Append(N(x)).Append(' ').Append(N(y)).Append(' ')
                .Append(N(w)).Append(' ').Append(N(h)).Append(" re f\n");
        }

        private void Line(double x1, double y1, double x2, double y2, string color, double width)
        {
            _page.Append(color).Append(" RG ").Append(N(width)).Append(" w ").Append(N(x1)).Append(' ').Append(N(y1))
                .Append(" m ").Append(N(x2)).Append(' ').Append(N(y2)).Append(" l S\n");
        }

        /// <summary>Keeps characters Helvetica (WinAnsi) can show; swaps common ones and drops the rest.</summary>
        public static string Sanitize(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (var ch in value)
            {
                switch (ch)
                {
                    case '\u2018':
                    case '\u2019':
                        sb.Append('\'');
                        continue;
                    case '\u201C':
                    case '\u201D':
                        sb.Append('"');
                        continue;
                    case '\u2013':
                    case '\u2014':
                    case '\u2022':
                    case '\u2212':
                        sb.Append('-');
                        continue;
                    case '\u2026':
                        sb.Append("...");
                        continue;
                }

                if (ch < 0x20 || ch == 0x7f)
                {
                    sb.Append(' ');
                }
                else if (ch <= 0x7e || (ch >= 0xa0 && ch <= 0xff))
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append('?');
                }
            }

            return sb.ToString();
        }

        private static string Escape(string value) =>
            value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        private static int Units(char ch, bool bold)
        {
            if (ch == ' ') return 278;
            if (ch >= '0' && ch <= '9') return 556;
            if (ch >= 'A' && ch <= 'Z') return bold ? 722 : 667;
            if (ch >= 'a' && ch <= 'z') return bold ? 556 : 500;
            if (".,:;'!|".IndexOf(ch) >= 0) return 278;
            if ("()[]{}-/\\\"".IndexOf(ch) >= 0) return 333;
            if ("$#%&@".IndexOf(ch) >= 0) return 556;
            return bold ? 556 : 500;
        }

        public static double Measure(string text, double size, bool bold)
        {
            var units = 0;
            foreach (var ch in Sanitize(text))
            {
                units += Units(ch, bold);
            }

            return units / 1000.0 * size;
        }

        private static string Fit(string text, double maxWidth, double size, bool bold)
        {
            text = Sanitize(text);
            if (Measure(text, size, bold) <= maxWidth) return text;
            var end = text.Length;
            while (end > 0 && Measure(text[..end] + "...", size, bold) > maxWidth) end--;
            return text[..end] + "...";
        }

        private static List<string> Wrap(string text, double width, double size, bool bold)
        {
            var lines = new List<string>();
            var line = string.Empty;
            foreach (var word in Sanitize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (Measure(next, size, bold) <= width || line.Length == 0)
                {
                    line = next;
                }
                else
                {
                    lines.Add(line);
                    line = word;
                }
            }

            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        private static (double Max, double Step) NiceScale(double max, int ticks = 5)
        {
            if (double.IsNaN(max) || max <= 0) return (ticks, 1);
            var raw = max / ticks;
            var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            var norm = raw / magnitude;
            var nice = norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 2.5 ? 2.5 : norm <= 5 ? 5 : 10;
            var step = nice * magnitude;
            return (Math.Ceiling(max / step) * step, step);
        }

        private static string Compact(double value)
        {
            if (Math.Abs(value) >= 1000) return (Math.Round(value / 100) / 10).ToString("0.#", Inv) + "k";
            return value % 1 == 0 ? value.ToString("0", Inv) : value.ToString("0.0", Inv);
        }
    }
}
