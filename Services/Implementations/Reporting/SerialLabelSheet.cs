using System.Globalization;
using System.Text;

namespace ChurchPortal.Services.Implementations.Reporting
{
    /// <summary>One label: either just a serial, or "Printer S/N -" above the serial.</summary>
    public sealed record SerialLabel(string Serial, string? ItemName);

    /// <summary>A run of labels that starts on a fresh page, e.g. one sub-category.</summary>
    public sealed record SerialLabelSection(string Title, IReadOnlyList<SerialLabel> Labels);

    /// <summary>
    /// Pages of serial-number labels, 30 to a US Letter page (3 across, 10 down) in the Avery 5160 /
    /// 8160 layout, so the PDF prints straight onto those label sheets or onto plain paper to cut out.
    /// Each section starts on a new page, and its name is printed in the page margin.
    /// </summary>
    public sealed class SerialLabelSheet
    {
        private const double PageWidth = 612;
        private const double PageHeight = 792;
        private const double LeftMargin = 13.5;   // 0.1875 in
        private const double TopMargin = 36;      // 0.5 in
        private const double LabelWidth = 189;    // 2.625 in
        private const double LabelHeight = 72;    // 1 in
        private const double ColumnPitch = 198;   // 2.75 in
        private const int Columns = 3;
        private const int Rows = 10;
        private const int PerPage = Columns * Rows;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly Encoding Latin1 = Encoding.Latin1;

        private readonly string _organisation;
        private readonly bool _cutLines;

        public SerialLabelSheet(string organisation, bool cutLines)
        {
            _organisation = organisation;
            _cutLines = cutLines;
        }

        public byte[] Build(IReadOnlyList<SerialLabelSection> sections)
        {
            var pages = new List<(StringBuilder Content, string Title)>();
            foreach (var section in sections)
            {
                for (var start = 0; start < section.Labels.Count; start += PerPage)
                {
                    var page = new StringBuilder();
                    var chunk = section.Labels.Skip(start).Take(PerPage).ToList();
                    for (var i = 0; i < chunk.Count; i++)
                    {
                        DrawLabel(page, i / Columns, i % Columns, chunk[i]);
                    }

                    var last = Math.Min(section.Labels.Count, start + PerPage);
                    var caption = section.Labels.Count > PerPage
                        ? $"{section.Title}  ({start + 1}-{last} of {section.Labels.Count})"
                        : $"{section.Title}  ({section.Labels.Count} label{(section.Labels.Count == 1 ? "" : "s")})";
                    pages.Add((page, caption));
                }
            }

            if (pages.Count == 0)
            {
                var empty = new StringBuilder();
                Text(empty, LeftMargin + 10, PageHeight / 2, 12, "No serial numbers to print.", false, "0.4 0.4 0.4");
                pages.Add((empty, string.Empty));
            }

            // Captions in the top and bottom margins, clear of the labels.
            for (var p = 0; p < pages.Count; p++)
            {
                var (content, title) = pages[p];
                Text(content, LeftMargin + 4, PageHeight - 22, 8, Fit($"{_organisation} - serial numbers", 300, 8, true), true, "0.35 0.35 0.4");
                if (title.Length > 0)
                {
                    Text(content, LeftMargin + 4, 14, 7.5, Fit(title, 460, 7.5, false), false, "0.35 0.35 0.4");
                }

                var number = $"Page {p + 1} of {pages.Count}";
                Text(content, PageWidth - LeftMargin - 4 - SimplePdf.Measure(number, 7.5, false), 14, 7.5, number, false, "0.35 0.35 0.4");
            }

            return Assemble(pages.Select(p => p.Content.ToString()).ToList());
        }

        private void DrawLabel(StringBuilder page, int row, int column, SerialLabel label)
        {
            var x = LeftMargin + column * ColumnPitch;
            var top = PageHeight - TopMargin - row * LabelHeight;
            var bottom = top - LabelHeight;
            var centre = x + LabelWidth / 2;
            const double inner = LabelWidth - 16;

            if (_cutLines)
            {
                page.Append("0.8 0.8 0.8 RG 0.4 w [2 2] 0 d ")
                    .Append(N(x + 2)).Append(' ').Append(N(bottom + 2)).Append(' ')
                    .Append(N(LabelWidth - 4)).Append(' ').Append(N(LabelHeight - 4)).Append(" re S [] 0 d\n");
            }

            if (string.IsNullOrWhiteSpace(label.ItemName))
            {
                // Bulk items: just the serial, as large as fits.
                var size = 13.0;
                while (size > 7 && SimplePdf.Measure(label.Serial, size, true) > inner)
                {
                    size -= 0.5;
                }

                Centred(page, centre, bottom + LabelHeight / 2 - size * 0.35, size, Fit(label.Serial, inner, size, true), true);
                return;
            }

            // Single pieces of equipment: "Printer S/N - HPZ/OFC/PRN/OFF 001".
            var oneLine = $"{label.ItemName!.Trim()} S/N - {label.Serial}";
            if (SimplePdf.Measure(oneLine, 9.5, true) <= inner)
            {
                Centred(page, centre, bottom + LabelHeight / 2 - 3.3, 9.5, oneLine, true);
                return;
            }

            var nameLine = Fit($"{label.ItemName.Trim()}", inner - SimplePdf.Measure(" S/N -", 9, false), 9, false) + " S/N -";
            var serialSize = 11.5;
            while (serialSize > 7 && SimplePdf.Measure(label.Serial, serialSize, true) > inner)
            {
                serialSize -= 0.5;
            }

            Centred(page, centre, bottom + LabelHeight / 2 + 5, 9, nameLine, false);
            Centred(page, centre, bottom + LabelHeight / 2 - 12, serialSize, Fit(label.Serial, inner, serialSize, true), true);
        }

        private static void Centred(StringBuilder page, double centre, double y, double size, string text, bool bold) =>
            Text(page, centre - SimplePdf.Measure(text, size, bold) / 2, y, size, text, bold, "0.05 0.05 0.1");

        private static string N(double v) => v.ToString("0.##", Inv);

        private static void Text(StringBuilder page, double x, double y, double size, string content, bool bold, string color)
        {
            var safe = SimplePdf.Sanitize(content).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
            page.Append("BT /").Append(bold ? "F2" : "F1").Append(' ').Append(N(size)).Append(" Tf ")
                .Append(color).Append(" rg 1 0 0 1 ").Append(N(x)).Append(' ').Append(N(y)).Append(" Tm (")
                .Append(safe).Append(") Tj ET\n");
        }

        private static string Fit(string text, double maxWidth, double size, bool bold)
        {
            text = SimplePdf.Sanitize(text);
            if (SimplePdf.Measure(text, size, bold) <= maxWidth) return text;
            var end = text.Length;
            while (end > 0 && SimplePdf.Measure(text[..end] + "...", size, bold) > maxWidth) end--;
            return text[..end] + "...";
        }

        private static byte[] Assemble(IReadOnlyList<string> pages)
        {
            var objects = new List<string>
            {
                string.Empty,
                "<< /Type /Catalog /Pages 2 0 R >>",
                string.Empty,
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
            };

            var kids = new List<string>();
            foreach (var stream in pages)
            {
                objects.Add($"<< /Length {Latin1.GetByteCount(stream)} >>\nstream\n{stream}\nendstream");
                var contentId = objects.Count - 1;
                objects.Add(
                    $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(PageWidth)} {N(PageHeight)}] " +
                    $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>");
                kids.Add($"{objects.Count - 1} 0 R");
            }

            objects[2] = $"<< /Type /Pages /Kids [{string.Join(" ", kids)}] /Count {pages.Count} >>";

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
    }
}
