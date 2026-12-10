using OrarScolar.Data;
using OrarScolar.Solver;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace OrarScolar.Export;

public static class PdfExport
{
    // QuestPDF Community License: free for education, individuals, non-profits and companies under $1M revenue.
    static PdfExport() => QuestPDF.Settings.License = LicenseType.Community;

    /// <summary>A4 landscape, one 5×7 grid per page.</summary>
    public static byte[] Build(IEnumerable<OrarGridModel> grids) => Document.Create(doc =>
    {
        foreach (var g in grids)
            doc.Page(p =>
            {
                p.Size(PageSizes.A4.Landscape());
                p.Margin(20);
                p.DefaultTextStyle(x => x.FontSize(8));
                p.Header().PaddingBottom(8).Text(g.Title).FontSize(16).Bold();
                p.Content().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(58); for (int d = 0; d < Slots.Days; d++) c.RelativeColumn(); });
                    t.Header(h =>
                    {
                        h.Cell().Element(Cell).Text("Ora").Bold();
                        foreach (var day in Slots.DayNames) h.Cell().Element(Cell).Text(day).Bold();
                    });
                    for (int per = 0; per < Slots.Periods; per++)
                    {
                        t.Cell().Element(Cell).Text(x => { x.Line($"{per + 1}").Bold(); x.Span(BellSchedule.Current.Label(per)).FontSize(7); });
                        for (int d = 0; d < Slots.Days; d++)
                            t.Cell().Element(Cell).Text(string.Join("\n", g.Cells[d * Slots.Periods + per]));
                    }
                });
                p.Footer().AlignRight().Text(x => { x.CurrentPageNumber(); x.Span(" / "); x.TotalPages(); });
            });
    }).GeneratePdf();

    /// <summary>
    /// The school-wide timetable on one A3 page (for the notice board): classes on columns, days × lessons on rows.
    /// Portrait up to 20 classes, landscape above; the table is scaled down if needed so it always fits one page.
    /// </summary>
    public static byte[] BuildGeneral(List<GeneralRow> rows) => Document.Create(doc =>
        doc.Page(p =>
        {
            p.Size(rows.Count <= 20 ? PageSizes.A3 : PageSizes.A3.Landscape());
            p.Margin(15);
            p.DefaultTextStyle(x => x.FontSize(5.5f));
            p.Header().PaddingBottom(6).Text("Orarul general al școlii").FontSize(14).Bold();
            p.Content().ScaleToFit().Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(40); // day
                    c.ConstantColumn(16); // lesson number
                    foreach (var _ in rows) c.RelativeColumn();
                });
                t.Header(h =>
                {
                    h.Cell().Element(Small).AlignMiddle().Text("Ziua").Bold().FontSize(7);
                    h.Cell().Element(Small).AlignMiddle().AlignCenter().Text("Ora").Bold().FontSize(6);
                    foreach (var r in rows) h.Cell().Element(Small).AlignCenter().Text(r.ClassName).Bold().FontSize(7);
                });
                for (int d = 0; d < Slots.Days; d++)
                {
                    t.Cell().RowSpan((uint)Slots.Periods).Element(DayCell).AlignMiddle().AlignCenter().Text(Slots.DayNames[d]).Bold().FontSize(8);
                    for (int per = 0; per < Slots.Periods; per++)
                    {
                        int s = d * Slots.Periods + per;
                        bool first = per == 0;
                        t.Cell().Element(x => SmallRow(x, first)).AlignMiddle().AlignCenter().Text($"{per + 1}").Bold();
                        foreach (var r in rows)
                        {
                            var c = r.Cells[s];
                            t.Cell().Element(x => SmallRow(x, first)).Text(c == null ? "" : $"{c.Subject}\n{c.Teacher}\n{c.Room}");
                        }
                    }
                }
            });
        })).GeneratePdf();

    /// <summary>Thin border; a thicker top line on the first lesson of each day.</summary>
    static IContainer SmallRow(IContainer c, bool dayStart) => dayStart ? DayCell(c) : Small(c);

    static IContainer DayCell(IContainer c) => c.BorderTop(1.2f).BorderLeft(0.4f).BorderRight(0.4f).BorderBottom(0.4f).Padding(1.5f);

    static IContainer Small(IContainer c) => c.Border(0.4f).Padding(1.5f);

    static IContainer Cell(IContainer c) => c.Border(0.5f).Padding(3).MinHeight(48);
}
