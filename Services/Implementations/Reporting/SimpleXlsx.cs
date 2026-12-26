using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace ChurchPortal.Services.Implementations.Reporting
{
    /// <summary>How a row of a worksheet looks.</summary>
    public enum XlsxRowStyle
    {
        Normal,
        Title,
        Subtitle,
        Header,
        Total,
        Section
    }

    /// <summary>How numbers in a column are shown.</summary>
    public enum XlsxFormat
    {
        Text,
        Int,
        Decimal,
        Percent,
        Date
    }

    /// <summary>A SUM (or other) formula with its cached result, so every viewer shows the value.</summary>
    public sealed record XlsxFormula(string Formula, double Value);

    public sealed class XlsxRow
    {
        public XlsxRow(XlsxRowStyle style, params object?[] cells)
        {
            Style = style;
            Cells = cells;
        }

        public XlsxRowStyle Style { get; }

        /// <summary>string, int, double, decimal, DateTime, XlsxFormula or null.</summary>
        public object?[] Cells { get; }

        /// <summary>Merge the first cell across this many columns (titles).</summary>
        public int MergeAcross { get; init; }
    }

    public sealed class XlsxSheet
    {
        public XlsxSheet(string name)
        {
            Name = name;
        }

        public string Name { get; }
        public List<XlsxRow> Rows { get; } = new();
        public double[] Widths { get; init; } = Array.Empty<double>();
        public XlsxFormat[] Formats { get; init; } = Array.Empty<XlsxFormat>();

        /// <summary>1-based row number of the table header: rows above it stay frozen and it gets a filter.</summary>
        public int HeaderRow { get; set; }

        /// <summary>Last row covered by the filter (defaults to the last row).</summary>
        public int FilterLastRow { get; set; }

        public XlsxSheet Add(XlsxRowStyle style, params object?[] cells)
        {
            Rows.Add(new XlsxRow(style, cells));
            return this;
        }

        public XlsxSheet Title(string text, int width)
        {
            Rows.Add(new XlsxRow(XlsxRowStyle.Title, text) { MergeAcross = width });
            return this;
        }

        public XlsxSheet Subtitle(string text, int width)
        {
            Rows.Add(new XlsxRow(XlsxRowStyle.Subtitle, text) { MergeAcross = width });
            return this;
        }

        /// <summary>1-based number of the next row to be added.</summary>
        public int NextRow => Rows.Count + 1;
    }

    /// <summary>
    /// Writes real Excel workbooks (.xlsx, Office Open XML) with no extra packages: several sheets,
    /// column widths, a frozen header with a filter, merged titles, bold header and total rows,
    /// number, date and percent formats, and formulas.
    /// </summary>
    public static class SimpleXlsx
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static readonly string[] Fonts =
        {
            "<font><sz val=\"11\"/><color theme=\"1\"/><name val=\"Calibri\"/><family val=\"2\"/></font>",
            "<font><b/><sz val=\"11\"/><color theme=\"1\"/><name val=\"Calibri\"/><family val=\"2\"/></font>",
            "<font><b/><sz val=\"15\"/><color rgb=\"FF1F3864\"/><name val=\"Calibri\"/><family val=\"2\"/></font>",
            "<font><sz val=\"10\"/><color rgb=\"FF595959\"/><name val=\"Calibri\"/><family val=\"2\"/></font>",
            "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/><family val=\"2\"/></font>",
            "<font><b/><sz val=\"12\"/><color rgb=\"FF1F3864\"/><name val=\"Calibri\"/><family val=\"2\"/></font>"
        };

        private static readonly string[] Fills =
        {
            "<fill><patternFill patternType=\"none\"/></fill>",
            "<fill><patternFill patternType=\"gray125\"/></fill>",
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF2F5597\"/><bgColor indexed=\"64\"/></patternFill></fill>",
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE7ECF5\"/><bgColor indexed=\"64\"/></patternFill></fill>"
        };

        private static readonly string[] Borders =
        {
            "<border><left/><right/><top/><bottom/><diagonal/></border>",
            "<border><left/><right/><top/><bottom style=\"thin\"><color rgb=\"FFBFBFBF\"/></bottom><diagonal/></border>",
            "<border><left/><right/><top style=\"thin\"><color rgb=\"FF2F5597\"/></top><bottom style=\"double\"><color rgb=\"FF2F5597\"/></bottom><diagonal/></border>"
        };

        private const string NumFmts =
            "<numFmts count=\"3\"><numFmt numFmtId=\"164\" formatCode=\"d mmm yyyy\"/><numFmt numFmtId=\"165\" formatCode=\"#,##0.0\"/><numFmt numFmtId=\"166\" formatCode=\"0.0%\"/></numFmts>";

        private static int NumFmtId(XlsxFormat format) => format switch
        {
            XlsxFormat.Int => 3,
            XlsxFormat.Decimal => 165,
            XlsxFormat.Percent => 166,
            XlsxFormat.Date => 164,
            _ => 49
        };

        private static (int Font, int Fill, int Border) Look(XlsxRowStyle style) => style switch
        {
            XlsxRowStyle.Title => (2, 0, 0),
            XlsxRowStyle.Subtitle => (3, 0, 0),
            XlsxRowStyle.Header => (4, 2, 0),
            XlsxRowStyle.Total => (1, 3, 2),
            XlsxRowStyle.Section => (5, 0, 0),
            _ => (0, 0, 1)
        };

        private sealed class Styles
        {
            private readonly List<string> _xfs = new() { "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" };
            private readonly Dictionary<string, int> _index = new();

            public int Get(XlsxRowStyle style, XlsxFormat format)
            {
                var (font, fill, border) = Look(style);
                var numFmt = NumFmtId(format);
                var key = $"{font}|{fill}|{border}|{numFmt}";
                if (_index.TryGetValue(key, out var id)) return id;
                var wrap = style == XlsxRowStyle.Header;
                _xfs.Add(
                    $"<xf numFmtId=\"{numFmt}\" fontId=\"{font}\" fillId=\"{fill}\" borderId=\"{border}\" xfId=\"0\" " +
                    "applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\"" +
                    (wrap ? " applyAlignment=\"1\"><alignment vertical=\"center\" wrapText=\"1\"/></xf>" : "/>"));
                id = _xfs.Count - 1;
                _index[key] = id;
                return id;
            }

            public string Xml() =>
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                NumFmts +
                $"<fonts count=\"{Fonts.Length}\">{string.Concat(Fonts)}</fonts>" +
                $"<fills count=\"{Fills.Length}\">{string.Concat(Fills)}</fills>" +
                $"<borders count=\"{Borders.Length}\">{string.Concat(Borders)}</borders>" +
                "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                $"<cellXfs count=\"{_xfs.Count}\">{string.Concat(_xfs)}</cellXfs>" +
                "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
                "</styleSheet>";
        }

        public static string ColumnName(int index)
        {
            var n = index + 1;
            var name = string.Empty;
            while (n > 0)
            {
                var rem = (n - 1) % 26;
                name = (char)('A' + rem) + name;
                n = (n - 1) / 26;
            }

            return name;
        }

        private static string Esc(string value)
        {
            var clean = new StringBuilder(value.Length);
            foreach (var ch in value)
            {
                // Characters XML 1.0 does not allow are dropped.
                if (ch == '\t' || ch == '\n' || ch == '\r' || (ch >= 0x20 && ch != 0xFFFE && ch != 0xFFFF))
                {
                    clean.Append(ch);
                }
            }

            return SecurityElement.Escape(clean.ToString()) ?? string.Empty;
        }

        private static double ExcelDate(DateTime date) => (date.Date - new DateTime(1899, 12, 30)).TotalDays;

        private static string CellXml(string reference, object? value, XlsxRowStyle style, XlsxFormat? format, Styles styles)
        {
            var styled = style is XlsxRowStyle.Header or XlsxRowStyle.Total;
            switch (value)
            {
                case null:
                case string { Length: 0 }:
                    return styled ? $"<c r=\"{reference}\" s=\"{styles.Get(style, XlsxFormat.Text)}\"/>" : string.Empty;
                case DateTime d:
                    return $"<c r=\"{reference}\" s=\"{styles.Get(style, XlsxFormat.Date)}\"><v>{ExcelDate(d).ToString(Inv)}</v></c>";
                case XlsxFormula f:
                {
                    var fmt = format is XlsxFormat.Int or XlsxFormat.Decimal or XlsxFormat.Percent ? format.Value : XlsxFormat.Int;
                    return $"<c r=\"{reference}\" s=\"{styles.Get(style, fmt)}\"><f>{Esc(f.Formula)}</f><v>{f.Value.ToString(Inv)}</v></c>";
                }
                case string text:
                    return $"<c r=\"{reference}\" t=\"inlineStr\" s=\"{styles.Get(style, XlsxFormat.Text)}\"><is><t xml:space=\"preserve\">{Esc(text)}</t></is></c>";
            }

            double number;
            try
            {
                number = Convert.ToDouble(value, Inv);
            }
            catch (Exception)
            {
                var text = Convert.ToString(value, Inv) ?? string.Empty;
                return $"<c r=\"{reference}\" t=\"inlineStr\" s=\"{styles.Get(style, XlsxFormat.Text)}\"><is><t xml:space=\"preserve\">{Esc(text)}</t></is></c>";
            }

            if (double.IsNaN(number) || double.IsInfinity(number)) return string.Empty;
            var numberFormat = format is XlsxFormat.Int or XlsxFormat.Decimal or XlsxFormat.Percent
                ? format.Value
                : number % 1 == 0 ? XlsxFormat.Int : XlsxFormat.Decimal;
            return $"<c r=\"{reference}\" s=\"{styles.Get(style, numberFormat)}\"><v>{number.ToString("R", Inv)}</v></c>";
        }

        private static (string Xml, string? FilterRef) SheetXml(XlsxSheet sheet, Styles styles)
        {
            var columnCount = Math.Max(1, Math.Max(sheet.Rows.Count == 0 ? 1 : sheet.Rows.Max(r => r.Cells.Length), sheet.Widths.Length));
            var lastColumn = ColumnName(columnCount - 1);
            var merges = new List<string>();
            var rows = new StringBuilder();
            for (var i = 0; i < sheet.Rows.Count; i++)
            {
                var row = sheet.Rows[i];
                var r = i + 1;
                var height = row.Style == XlsxRowStyle.Title ? " ht=\"24\" customHeight=\"1\"" : row.Style == XlsxRowStyle.Header ? " ht=\"20\" customHeight=\"1\"" : string.Empty;
                rows.Append($"<row r=\"{r}\"{height}>");
                for (var c = 0; c < row.Cells.Length; c++)
                {
                    XlsxFormat? format = c < sheet.Formats.Length ? sheet.Formats[c] : null;
                    rows.Append(CellXml($"{ColumnName(c)}{r}", row.Cells[c], row.Style, format, styles));
                }

                rows.Append("</row>");
                if (row.MergeAcross > 1)
                {
                    merges.Add($"A{r}:{ColumnName(row.MergeAcross - 1)}{r}");
                }
            }

            var lastRow = Math.Max(1, sheet.Rows.Count);
            string? filterRef = null;
            if (sheet.HeaderRow > 0 && sheet.HeaderRow <= lastRow)
            {
                var filterLast = Math.Max(sheet.HeaderRow, sheet.FilterLastRow > 0 ? sheet.FilterLastRow : lastRow);
                filterRef = $"A{sheet.HeaderRow}:{lastColumn}{filterLast}";
            }

            var pane = sheet.HeaderRow > 0
                ? $"<pane ySplit=\"{sheet.HeaderRow}\" topLeftCell=\"A{sheet.HeaderRow + 1}\" activePane=\"bottomLeft\" state=\"frozen\"/><selection pane=\"bottomLeft\" activeCell=\"A{sheet.HeaderRow + 1}\" sqref=\"A{sheet.HeaderRow + 1}\"/>"
                : string.Empty;
            var cols = sheet.Widths.Length > 0
                ? "<cols>" + string.Concat(sheet.Widths.Select((w, i) =>
                    $"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{Math.Clamp(w, 4, 80).ToString(Inv)}\" customWidth=\"1\"/>")) + "</cols>"
                : string.Empty;

            var xml =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                $"<dimension ref=\"A1:{lastColumn}{lastRow}\"/>" +
                $"<sheetViews><sheetView workbookViewId=\"0\">{pane}</sheetView></sheetViews>" +
                "<sheetFormatPr defaultRowHeight=\"15\"/>" +
                cols +
                $"<sheetData>{rows}</sheetData>" +
                (filterRef != null ? $"<autoFilter ref=\"{filterRef}\"/>" : string.Empty) +
                (merges.Count > 0 ? $"<mergeCells count=\"{merges.Count}\">{string.Concat(merges.Select(m => $"<mergeCell ref=\"{m}\"/>"))}</mergeCells>" : string.Empty) +
                "<pageMargins left=\"0.5\" right=\"0.5\" top=\"0.6\" bottom=\"0.6\" header=\"0.3\" footer=\"0.3\"/>" +
                "<pageSetup orientation=\"landscape\" fitToWidth=\"1\" fitToHeight=\"0\"/>" +
                "</worksheet>";
            return (xml, filterRef);
        }

        private static string SafeSheetName(string name, HashSet<string> used)
        {
            var cleaned = new string(name.Select(ch => "[]:*?/\\".IndexOf(ch) >= 0 ? ' ' : ch).ToArray()).Trim();
            if (cleaned.Length == 0) cleaned = "Sheet";
            if (cleaned.Length > 31) cleaned = cleaned[..31];
            var candidate = cleaned;
            for (var n = 2; used.Contains(candidate.ToLowerInvariant()); n++)
            {
                var suffix = $" ({n})";
                candidate = cleaned[..Math.Min(cleaned.Length, 31 - suffix.Length)] + suffix;
            }

            used.Add(candidate.ToLowerInvariant());
            return candidate;
        }

        public static byte[] Build(IReadOnlyList<XlsxSheet> sheets, string title, string author)
        {
            var styles = new Styles();
            var used = new HashSet<string>();
            var names = sheets.Select(s => SafeSheetName(s.Name, used)).ToList();
            var built = sheets.Select(s => SheetXml(s, styles)).ToList();

            var definedNames = new StringBuilder();
            for (var i = 0; i < built.Count; i++)
            {
                if (built[i].FilterRef == null) continue;
                var absolute = string.Join(":", built[i].FilterRef!.Split(':').Select(part =>
                {
                    var letters = new string(part.TakeWhile(char.IsLetter).ToArray());
                    return $"${letters}${part[letters.Length..]}";
                }));
                definedNames.Append(
                    $"<definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"{i}\" hidden=\"1\">'{Esc(names[i].Replace("'", "''"))}'!{absolute}</definedName>");
            }

            var workbook =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                "<bookViews><workbookView activeTab=\"0\"/></bookViews>" +
                "<sheets>" + string.Concat(names.Select((n, i) => $"<sheet name=\"{Esc(n)}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>")) + "</sheets>" +
                (definedNames.Length > 0 ? $"<definedNames>{definedNames}</definedNames>" : string.Empty) +
                "<calcPr calcId=\"191029\" fullCalcOnLoad=\"1\"/>" +
                "</workbook>";

            var workbookRels =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                string.Concat(names.Select((_, i) =>
                    $"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>")) +
                $"<Relationship Id=\"rId{names.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>";

            var now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv);
            var core =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">" +
                $"<dc:title>{Esc(title)}</dc:title><dc:creator>{Esc(author)}</dc:creator>" +
                $"<dcterms:created xsi:type=\"dcterms:W3CDTF\">{now}</dcterms:created><dcterms:modified xsi:type=\"dcterms:W3CDTF\">{now}</dcterms:modified>" +
                "</cp:coreProperties>";

            const string app =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Properties xmlns=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\"><Application>Church Portal</Application></Properties>";

            var contentTypes =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                string.Concat(names.Select((_, i) =>
                    $"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>")) +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>" +
                "<Override PartName=\"/docProps/app.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.extended-properties+xml\"/>" +
                "</Types>";

            const string rootRels =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>" +
                "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties\" Target=\"docProps/app.xml\"/>" +
                "</Relationships>";

            using var output = new MemoryStream();
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                void Add(string path, string content)
                {
                    var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
                    using var stream = entry.Open();
                    var bytes = new UTF8Encoding(false).GetBytes(content);
                    stream.Write(bytes, 0, bytes.Length);
                }

                Add("[Content_Types].xml", contentTypes);
                Add("_rels/.rels", rootRels);
                Add("docProps/core.xml", core);
                Add("docProps/app.xml", app);
                Add("xl/workbook.xml", workbook);
                Add("xl/_rels/workbook.xml.rels", workbookRels);
                for (var i = 0; i < built.Count; i++)
                {
                    Add($"xl/worksheets/sheet{i + 1}.xml", built[i].Xml);
                }

                // Styles last: the table fills up while the sheets are written.
                Add("xl/styles.xml", styles.Xml());
            }

            return output.ToArray();
        }
    }
}
