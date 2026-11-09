using ClosedXML.Excel;
using Library.Application.Abstractions;

namespace Library.Infrastructure.Services;

public class ClosedXmlExcelExporter : IExcelExporter
{
    private const int DongTieuDeCot = 4;

    public byte[] Xuat(BangExcel bang)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(bang.TenSheet);

        sheet.Cell(1, 1).Value = bang.TieuDe;
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;
        if (bang.PhuDe is not null) sheet.Cell(2, 1).Value = bang.PhuDe;

        for (var cot = 0; cot < bang.Cots.Count; cot++)
        {
            var o = sheet.Cell(DongTieuDeCot, cot + 1);
            o.Value = bang.Cots[cot].TieuDe;
            o.Style.Font.Bold = true;
            o.Style.Fill.BackgroundColor = XLColor.LightGray;
            sheet.Column(cot + 1).Width = bang.Cots[cot].DoRong;
        }

        for (var dong = 0; dong < bang.Dongs.Count; dong++)
            for (var cot = 0; cot < bang.Dongs[dong].Count; cot++)
                GhiO(sheet.Cell(DongTieuDeCot + 1 + dong, cot + 1), bang.Dongs[dong][cot]);

        sheet.SheetView.FreezeRows(DongTieuDeCot);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void GhiO(IXLCell o, object? giaTri)
    {
        switch (giaTri)
        {
            case null:
                break;
            case int so:
                o.Value = so;
                break;
            case decimal tien:
                o.Value = tien;
                o.Style.NumberFormat.Format = "#,##0";
                break;
            case DateOnly ngay:
                o.Value = ngay.ToDateTime(TimeOnly.MinValue);
                o.Style.DateFormat.Format = "dd/MM/yyyy";
                break;
            default:
                o.Value = giaTri.ToString();
                break;
        }
    }
}
