using System.Globalization;
using ClosedXML.Excel;

namespace QuanLyKetQua.Web.Application.Abstractions;

public record ExcelRow(int Number, string[] Cells);

public record ImportResult(bool Ok, string Message, int Added = 0, int Updated = 0, int Skipped = 0, List<string>? Errors = null)
{
    public static ImportResult Done(int added, int updated, int skipped, List<string> errors) =>
        new(true, $"Thêm mới {added}, ghi đè {updated}, bỏ qua {skipped}, lỗi {errors.Count} dòng.", added, updated, skipped, errors);
}

public static class ExcelHelper
{
    private const int MaxRows = 5000;

    public static byte[] CreateTemplate(string[] headers, params string[][] samples)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("DuLieu");
        // Định dạng Text để Excel không làm mất số 0 đầu (CCCD, số điện thoại)
        sheet.Columns(1, headers.Length).Style.NumberFormat.Format = "@";

        for (var c = 0; c < headers.Length; c++)
        {
            sheet.Cell(1, c + 1).Value = headers[c];
            for (var r = 0; r < samples.Length; r++)
                sheet.Cell(r + 2, c + 1).Value = samples[r][c];
        }

        var header = sheet.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#DBEAFE");
        sheet.Columns(1, headers.Length).Width = 22;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>Đọc sheet đầu tiên. Trả về lỗi nếu file hỏng hoặc sai tiêu đề cột.</summary>
    public static (List<ExcelRow> Rows, string? Error) Read(Stream file, string[] headers)
    {
        try
        {
            using var workbook = new XLWorkbook(file);
            var sheet = workbook.Worksheet(1);

            for (var c = 0; c < headers.Length; c++)
                if (!string.Equals(sheet.Cell(1, c + 1).GetString().Trim(), headers[c], StringComparison.OrdinalIgnoreCase))
                    return ([], $"Sai cấu trúc file: cột {c + 1} phải là \"{headers[c]}\". Hãy dùng file mẫu.");

            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            if (lastRow - 1 > MaxRows)
                return ([], $"File vượt quá {MaxRows} dòng.");

            var rows = new List<ExcelRow>();
            for (var r = 2; r <= lastRow; r++)
            {
                var cells = Enumerable.Range(1, headers.Length).Select(c => Text(sheet.Cell(r, c))).ToArray();
                if (cells.Any(x => x.Length > 0))
                    rows.Add(new ExcelRow(r, cells));
            }
            return rows.Count == 0 ? (rows, "File không có dòng dữ liệu nào.") : (rows, null);
        }
        catch (Exception)
        {
            return ([], "Không đọc được file. Hãy chọn file Excel .xlsx hợp lệ.");
        }
    }

    private static string Text(IXLCell cell) => cell.DataType switch
    {
        XLDataType.DateTime => cell.GetDateTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
        _ => cell.GetString().Trim()
    };
}
