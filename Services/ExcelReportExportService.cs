using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System.Data;
using System.Globalization;

namespace ChanelManagement.Services;

/// <summary>
/// ساخت فایل Excel با سربرگ، فیلتر و عرض متناسب ستون‌ها
/// </summary>
public static class ExcelReportExportService
{
    public static void Export(DataTable data, string filePath, string sheetName)
    {
        using var document = SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook);
        var workbookPart = document.AddWorkbookPart();
        workbookPart.Workbook = new Workbook();
        var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
        stylesPart.Stylesheet = CreateStylesheet();
        stylesPart.Stylesheet.Save();

        var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
        var sheetData = new SheetData();
        var columns = new Columns();
        for (int i = 0; i < data.Columns.Count; i++)
        {
            int maxLength = data.Columns[i].ColumnName.Length;
            foreach (DataRow row in data.Rows)
                maxLength = Math.Max(maxLength, Convert.ToString(row[i], CultureInfo.CurrentCulture)?.Length ?? 0);
            columns.Append(new Column
            {
                Min = (uint)(i + 1),
                Max = (uint)(i + 1),
                Width = Math.Clamp(maxLength + 3, 12, 48),
                CustomWidth = true
            });
        }

        var view = new SheetView { WorkbookViewId = 0, RightToLeft = true };
        view.Append(new Pane { VerticalSplit = 1, TopLeftCell = "A2", ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen });
        worksheetPart.Worksheet = new Worksheet(new SheetViews(view), columns, sheetData);

        var header = new Row();
        foreach (DataColumn column in data.Columns)
            header.Append(TextCell(column.ColumnName, 1));
        sheetData.Append(header);

        foreach (DataRow dataRow in data.Rows)
        {
            var row = new Row();
            foreach (DataColumn column in data.Columns)
                row.Append(TextCell(Convert.ToString(dataRow[column], CultureInfo.CurrentCulture) ?? string.Empty));
            sheetData.Append(row);
        }

        if (data.Columns.Count > 0)
            worksheetPart.Worksheet.Append(new AutoFilter { Reference = $"A1:{ColumnName(data.Columns.Count)}{data.Rows.Count + 1}" });

        var sheets = workbookPart.Workbook.AppendChild(new Sheets());
        sheets.Append(new Sheet
        {
            Id = workbookPart.GetIdOfPart(worksheetPart),
            SheetId = 1,
            Name = string.IsNullOrWhiteSpace(sheetName) ? "گزارش" : sheetName[..Math.Min(31, sheetName.Length)]
        });
        workbookPart.Workbook.Save();
    }

    private static Cell TextCell(string value, uint style = 0) => new()
    {
        DataType = CellValues.InlineString,
        StyleIndex = style,
        InlineString = new InlineString(new Text(value) { Space = SpaceProcessingModeValues.Preserve })
    };

    private static string ColumnName(int number)
    {
        string result = string.Empty;
        while (number > 0)
        {
            number--;
            result = (char)('A' + number % 26) + result;
            number /= 26;
        }
        return result;
    }

    private static Stylesheet CreateStylesheet()
    {
        var fonts = new Fonts(
            new Font(new FontSize { Val = 10 }, new FontName { Val = "Segoe UI" }),
            new Font(new Bold(), new FontSize { Val = 10 }, new FontName { Val = "Segoe UI" }, new Color { Rgb = "FFFFFFFF" }));
        var fills = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
            new Fill(new PatternFill(new ForegroundColor { Rgb = "FF3478D4" }) { PatternType = PatternValues.Solid }));
        var borders = new Borders(new Border(), new Border(
            new LeftBorder { Style = BorderStyleValues.Thin },
            new RightBorder { Style = BorderStyleValues.Thin },
            new TopBorder { Style = BorderStyleValues.Thin },
            new BottomBorder { Style = BorderStyleValues.Thin }));
        var formats = new CellFormats(
            new CellFormat { FontId = 0, FillId = 0, BorderId = 1, ApplyBorder = true },
            new CellFormat { FontId = 1, FillId = 2, BorderId = 1, ApplyFont = true, ApplyFill = true, ApplyBorder = true, Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Center, Vertical = VerticalAlignmentValues.Center, WrapText = true } });
        return new Stylesheet(fonts, fills, borders, new CellStyleFormats(new CellFormat()), formats);
    }
}
