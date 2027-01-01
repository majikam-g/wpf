using System.Data;
using System.Globalization;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ChanelManagement.Views;

/// <summary>
/// پیش‌نمایش صفحه‌بندی‌شده گزارش و تنظیمات چاپ
/// </summary>
public partial class ReportPrintPreviewWindow : Window
{
    private readonly DataTable _table;
    private readonly string _reportTitle;
    private FlowDocument _document = null!;

    public ReportPrintPreviewWindow(DataTable table, string reportTitle)
    {
        InitializeComponent();
        _table = table;
        _reportTitle = reportTitle;
        UpdatePreview();
    }

    private void PrintSettings_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsInitialized && PaperSizeCombo.SelectedItem is not null &&
            OrientationCombo.SelectedItem is not null)
        {
            UpdatePreview();
        }
    }

    /// <summary>
    /// ساخت مجدد پیش‌نمایش بر اساس اندازه و جهت انتخاب‌شده
    /// </summary>
    private void UpdatePreview()
    {
        var (width, height) = GetPaperDimensions();
        bool landscape = GetOrientation() == PageOrientation.Landscape;
        if (landscape)
            (width, height) = (height, width);

        _document = CreatePrintDocument(width, height);
        PreviewViewer.Document = _document;
        PageInfoText.Text = $"«{GetPaperName()}» - {(landscape ? "افقی" : "عمودی")} - {_table.Rows.Count} ردیف";
    }

    private (double Width, double Height) GetPaperDimensions()
    {
        // ابعاد استاندارد کاغذ بر حسب میلی‌متر به واحد WPF تبدیل می‌شود.
        const double factor = 96d / 25.4d;
        string paper = GetPaperName();
        return paper switch
        {
            "A5" => (148 * factor, 210 * factor),
            "Letter" => (215.9 * factor, 279.4 * factor),
            "Legal" => (215.9 * factor, 355.6 * factor),
            _ => (210 * factor, 297 * factor)
        };
    }

    private string GetPaperName() =>
        (PaperSizeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "A4";

    private PageOrientation GetOrientation() =>
        (OrientationCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "Landscape"
            ? PageOrientation.Landscape
            : PageOrientation.Portrait;

    private FlowDocument CreatePrintDocument(double pageWidth, double pageHeight)
    {
        // حاشیه ۴۰ واحدی برای نمایش و چاپ در نظر گرفته می‌شود.
        const double margin = 40;
        var document = new FlowDocument
        {
            FlowDirection = FlowDirection.RightToLeft,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 9,
            PageWidth = pageWidth,
            PageHeight = pageHeight,
            PagePadding = new Thickness(margin),
            PageBackground = Brushes.White,
            ColumnWidth = pageWidth - (margin * 2),
            IsColumnWidthFlexible = false
        };

        document.Blocks.Add(new Paragraph(new Run(_reportTitle))
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        });
        document.Blocks.Add(new Paragraph(new Run($"تاریخ تهیه گزارش: {DateTime.Now:yyyy/MM/dd HH:mm}"))
        {
            FontSize = 8,
            TextAlignment = TextAlignment.Left,
            Margin = new Thickness(0, 0, 0, 12)
        });

        var reportTable = new Table { CellSpacing = 0 };
        int columnCount = Math.Max(1, _table.Columns.Count);
        double printableWidth = pageWidth - (margin * 2);
        double columnWidth = printableWidth / columnCount;

        for (int i = 0; i < columnCount; i++)
            reportTable.Columns.Add(new TableColumn { Width = new GridLength(columnWidth) });

        var group = new TableRowGroup();
        var header = new TableRow();
        foreach (DataColumn column in _table.Columns)
            header.Cells.Add(CreateCell(column.ColumnName, true));
        group.Rows.Add(header);

        foreach (DataRow dataRow in _table.Rows)
        {
            var row = new TableRow();
            foreach (DataColumn column in _table.Columns)
            {
                string value = Convert.ToString(dataRow[column], CultureInfo.CurrentCulture) ?? string.Empty;
                row.Cells.Add(CreateCell(value, false));
            }
            group.Rows.Add(row);
        }

        reportTable.RowGroups.Add(group);
        document.Blocks.Add(reportTable);
        return document;
    }

    private static TableCell CreateCell(string value, bool isHeader)
    {
        var paragraph = new Paragraph(new Run(value))
        {
            Margin = new Thickness(2),
            FontWeight = isHeader ? FontWeights.Bold : FontWeights.Normal,
            TextAlignment = TextAlignment.Right
        };

        return new TableCell(paragraph)
        {
            Padding = new Thickness(4),
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(0.5),
            Background = isHeader
                ? new SolidColorBrush(Color.FromRgb(226, 234, 245))
                : Brushes.White
        };
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
                return;

            // اندازه فیزیکی کاغذ در تنظیمات چاپ portrait است و جهت جداگانه اعمال می‌شود.
            var (width, height) = GetPaperDimensions();
            var ticket = dialog.PrintTicket ?? new PrintTicket();
            ticket.PageMediaSize = new PageMediaSize(width, height);
            ticket.PageOrientation = GetOrientation();
            dialog.PrintTicket = ticket;

            // اندازه صفحه‌بندی paginator باید با کاغذی که در پیش‌نمایش ساخته شده یکسان باشد.
            var paginator = ((IDocumentPaginatorSource)_document).DocumentPaginator;
            paginator.PageSize = new Size(_document.PageWidth, _document.PageHeight);
            dialog.PrintDocument(paginator, _reportTitle);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"چاپ گزارش ناموفق بود: {ex.Message}",
                "خطا در چاپ",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}