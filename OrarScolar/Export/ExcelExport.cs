using ClosedXML.Excel;
using OrarScolar.Data;
using OrarScolar.Solver;

namespace OrarScolar.Export;

public static class ExcelExport
{
    /// <summary>The school-wide sheet first, then one sheet per class, teacher and room.</summary>
    public static byte[] Build(OrarView v)
    {
        using var wb = new XLWorkbook();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddGeneralSheet(wb, v, SheetName("Orar general", used));
        foreach (var tip in new[] { Tip.Clasa, Tip.Profesor, Tip.Sala })
            foreach (var (id, name) in v.Entities(tip))
            {
                var g = v.Grid(tip, id)!;
                var ws = wb.AddWorksheet(SheetName(name, used));
                ws.Cell(1, 1).Value = g.Title;
                ws.Cell(1, 1).Style.Font.Bold = true;
                ws.Cell(2, 1).Value = "Ora";
                for (int d = 0; d < Slots.Days; d++) ws.Cell(2, d + 2).Value = Slots.DayNames[d];
                ws.Row(2).Style.Font.Bold = true;
                for (int p = 0; p < Slots.Periods; p++)
                {
                    ws.Cell(p + 3, 1).Value = $"{p + 1}\n{BellSchedule.Current.Label(p)}";
                    ws.Cell(p + 3, 1).Style.Alignment.WrapText = true;
                    for (int d = 0; d < Slots.Days; d++)
                    {
                        var cell = ws.Cell(p + 3, d + 2);
                        cell.Value = string.Join("\n", g.Cells[d * Slots.Periods + p]);
                        cell.Style.Alignment.WrapText = true;
                    }
                }
                var range = ws.Range(2, 1, Slots.Periods + 2, Slots.Days + 1);
                range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                ws.Column(1).Width = 13;
                ws.Columns(2, Slots.Days + 1).Width = 22;
            }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Classes on columns, days × lessons on rows; each cell "subject / teacher / room".</summary>
    static void AddGeneralSheet(XLWorkbook wb, OrarView v, string name)
    {
        var rows = v.General();
        int lastCol = 2 + rows.Count, lastRow = 2 + Slots.Count;
        var ws = wb.AddWorksheet(name);
        ws.Cell(1, 1).Value = "Orarul general al școlii";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = "Ziua";
        ws.Cell(2, 2).Value = "Ora";
        for (int k = 0; k < rows.Count; k++) ws.Cell(2, 3 + k).Value = rows[k].ClassName;
        var head = ws.Range(2, 1, 2, lastCol);
        head.Style.Font.Bold = true;
        head.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        head.Style.Fill.BackgroundColor = XLColor.LightGray;
        for (int d = 0; d < Slots.Days; d++)
        {
            int r0 = 3 + d * Slots.Periods;
            ws.Cell(r0, 1).Value = Slots.DayNames[d];
            var day = ws.Range(r0, 1, r0 + Slots.Periods - 1, 1).Merge();
            day.Style.Font.Bold = true;
            day.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            day.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            day.Style.Alignment.TextRotation = 90;
            day.Style.Fill.BackgroundColor = XLColor.LightGray;
            for (int p = 0; p < Slots.Periods; p++)
            {
                var num = ws.Cell(r0 + p, 2);
                num.Value = p + 1;
                num.Style.Font.Bold = true;
                num.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                for (int k = 0; k < rows.Count; k++)
                    if (rows[k].Cells[d * Slots.Periods + p] is { } c)
                    {
                        var cell = ws.Cell(r0 + p, 3 + k);
                        cell.Value = $"{c.Subject}\n{c.Teacher}\n{c.Room}";
                        cell.Style.Alignment.WrapText = true;
                        cell.Style.Font.FontSize = 8;
                    }
            }
        }
        var all = ws.Range(2, 1, lastRow, lastCol);
        all.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        all.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        ws.Range(3, 2, lastRow, lastCol).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        for (int d = 1; d < Slots.Days; d++) // thicker line between days
            ws.Range(3 + d * Slots.Periods, 1, 3 + d * Slots.Periods, lastCol).Style.Border.TopBorder = XLBorderStyleValues.Medium;
        ws.Column(1).Width = 5;
        ws.Column(2).Width = 4;
        ws.Columns(3, lastCol).Width = 11;
        ws.SheetView.FreezeRows(2);
        ws.SheetView.FreezeColumns(2);
        ws.PageSetup.PageOrientation = rows.Count <= 20 ? XLPageOrientation.Portrait : XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A3Paper;
        ws.PageSetup.FitToPages(1, 1);
    }

    /// <summary>Strips : \ / ? * [ ] and edge apostrophes, truncates to 31, dedups case-insensitively with " (2)", " (3)"…</summary>
    public static string SheetName(string raw, HashSet<string> used)
    {
        var clean = new string(raw.Where(ch => @":\/?*[]".IndexOf(ch) < 0).ToArray()).Trim().Trim('\'');
        if (clean.Length == 0) clean = "Foaie";
        var name = (clean.Length > 31 ? clean[..31] : clean).TrimEnd('\'');
        for (int k = 2; !used.Add(name); k++)
        {
            var suffix = $" ({k})";
            name = (clean.Length > 31 - suffix.Length ? clean[..(31 - suffix.Length)] : clean).TrimEnd('\'') + suffix;
        }
        return name;
    }
}
