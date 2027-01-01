using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;
using ChanelManagement.Views;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Data;
using System.Windows;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فیلترها، تولید گزارش، خروجی اکسل و چاپ
/// </summary>
public sealed class ReportsViewModel : ObservableObject
{
    private readonly ReportService _reportService;
    private string _selectedReportType = ChanelManagement.Services.ReportTypes.Contents;
    private ReportFilterItem? _selectedPrimaryTopic;
    private ReportFilterItem? _selectedSecondaryTopic;
    private ReportFilterItem? _selectedProducer;
    private ReportFilterItem? _selectedContentProducer;
    private ReportFilterItem? _selectedBranch;
    private ReportFilterItem? _selectedFormat;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private bool _onlySupplied;
    private bool _useProductionDate = true;
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _reportTitle = string.Empty;
    private DataView? _reportRows;

    public ObservableCollection<string> ReportTypeOptions { get; } = new(ChanelManagement.Services.ReportTypes.All);
    public ObservableCollection<ReportFilterItem> Topics { get; } = new();
    public ObservableCollection<ReportFilterItem> Producers { get; } = new();
    public ObservableCollection<ReportFilterItem> ContentProducers { get; } = new();
    public ObservableCollection<ReportFilterItem> Branches { get; } = new();
    public ObservableCollection<ReportFilterItem> Formats { get; } = new();

    public string SelectedReportType
    {
        get => _selectedReportType;
        set
        {
            if (SetProperty(ref _selectedReportType, value))
            {
                OnPropertyChanged(nameof(ShowProducerFilter));
                OnPropertyChanged(nameof(ShowContentProducerFilter));
                OnPropertyChanged(nameof(ShowBranchFilter));
                OnPropertyChanged(nameof(ShowFormatFilter));
                OnPropertyChanged(nameof(ShowSuppliedFilter));
                OnPropertyChanged(nameof(ShowProductionDateMode));
                OnPropertyChanged(nameof(IsProducerFilterEnabled));
                OnPropertyChanged(nameof(IsBranchFilterEnabled));
            }
        }
    }

    public ReportFilterItem? SelectedPrimaryTopic { get => _selectedPrimaryTopic; set => SetProperty(ref _selectedPrimaryTopic, value); }
    public ReportFilterItem? SelectedSecondaryTopic { get => _selectedSecondaryTopic; set => SetProperty(ref _selectedSecondaryTopic, value); }
    public ReportFilterItem? SelectedProducer { get => _selectedProducer; set => SetProperty(ref _selectedProducer, value); }
    public ReportFilterItem? SelectedContentProducer { get => _selectedContentProducer; set => SetProperty(ref _selectedContentProducer, value); }
    public ReportFilterItem? SelectedBranch { get => _selectedBranch; set => SetProperty(ref _selectedBranch, value); }
    public ReportFilterItem? SelectedFormat { get => _selectedFormat; set => SetProperty(ref _selectedFormat, value); }
    public DateTime? FromDate { get => _fromDate; set => SetProperty(ref _fromDate, value); }
    public DateTime? ToDate { get => _toDate; set => SetProperty(ref _toDate, value); }
    public bool OnlySupplied { get => _onlySupplied; set { if (SetProperty(ref _onlySupplied, value)) { OnPropertyChanged(nameof(IsProducerFilterEnabled)); OnPropertyChanged(nameof(IsBranchFilterEnabled)); } } }
    public bool UseProductionDate { get => _useProductionDate; set { if (SetProperty(ref _useProductionDate, value)) OnPropertyChanged(nameof(UseDeliveryDate)); } }
    public bool UseDeliveryDate { get => !_useProductionDate; set { if (value) UseProductionDate = false; } }
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                GenerateReportCommand.RaiseCanExecuteChanged();
                ExportExcelCommand.RaiseCanExecuteChanged();
                PrintCommand.RaiseCanExecuteChanged();
            }
        }
    }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string ReportTitle { get => _reportTitle; private set => SetProperty(ref _reportTitle, value); }
    public DataView? ReportRows { get => _reportRows; private set { if (SetProperty(ref _reportRows, value)) OnPropertyChanged(nameof(HasReport)); } }
    public bool HasReport => ReportRows is not null && ReportRows.Count > 0;

    public bool ShowProducerFilter => SelectedReportType is ChanelManagement.Services.ReportTypes.Productions or ChanelManagement.Services.ReportTypes.Publications or ChanelManagement.Services.ReportTypes.Producers;
    public bool ShowContentProducerFilter => SelectedReportType is ChanelManagement.Services.ReportTypes.Contents or ChanelManagement.Services.ReportTypes.ContentProducers;
    public bool ShowBranchFilter => SelectedReportType is ChanelManagement.Services.ReportTypes.Productions or ChanelManagement.Services.ReportTypes.Publications or ChanelManagement.Services.ReportTypes.Producers;
    public bool ShowFormatFilter => SelectedReportType is ChanelManagement.Services.ReportTypes.Productions or ChanelManagement.Services.ReportTypes.Publications or ChanelManagement.Services.ReportTypes.Topics or ChanelManagement.Services.ReportTypes.ProductionFormats or ChanelManagement.Services.ReportTypes.PublicationFormats;
    public bool ShowSuppliedFilter => SelectedReportType == ChanelManagement.Services.ReportTypes.Publications || SelectedReportType == ChanelManagement.Services.ReportTypes.PublicationFormats;
    public bool ShowProductionDateMode => SelectedReportType is ChanelManagement.Services.ReportTypes.Productions or ChanelManagement.Services.ReportTypes.Producers or ChanelManagement.Services.ReportTypes.Topics or ChanelManagement.Services.ReportTypes.ProductionFormats;
    public bool IsProducerFilterEnabled => !(ShowSuppliedFilter && OnlySupplied);
    public bool IsBranchFilterEnabled => !(ShowSuppliedFilter && OnlySupplied);

    public RelayCommand RefreshCommand { get; }
    public RelayCommand GenerateReportCommand { get; }
    public RelayCommand ExportExcelCommand { get; }
    public RelayCommand PrintCommand { get; }
    public RelayCommand ClearFiltersCommand { get; }

    public ReportsViewModel(ReportService reportService)
    {
        _reportService = reportService;
        RefreshCommand = new RelayCommand(_ => _ = LoadFiltersAsync(), _ => !IsBusy);
        GenerateReportCommand = new RelayCommand(async _ => await GenerateReportAsync(), _ => !IsBusy);
        ExportExcelCommand = new RelayCommand(_ => ExportExcel(), _ => HasReport && !IsBusy);
        PrintCommand = new RelayCommand(_ => PrintReport(), _ => HasReport && !IsBusy);
        ClearFiltersCommand = new RelayCommand(_ => ClearFilters(), _ => !IsBusy);
    }

    private async Task LoadFiltersAsync()
    {
        try
        {
            IsBusy = true;
            var topics = await _reportService.GetTopicsAsync();
            var producers = await _reportService.GetProducersAsync();
            var contentProducers = await _reportService.GetContentProducersAsync();
            var branches = await _reportService.GetBranchesAsync();
            var formats = await _reportService.GetFormatsAsync();
            Replace(Topics, topics);
            Replace(Producers, producers);
            Replace(ContentProducers, contentProducers);
            Replace(Branches, branches);
            Replace(Formats, formats);
            SelectedPrimaryTopic = Topics.FirstOrDefault();
            SelectedSecondaryTopic = Topics.FirstOrDefault();
            SelectedProducer = Producers.FirstOrDefault();
            SelectedContentProducer = ContentProducers.FirstOrDefault();
            SelectedBranch = Branches.FirstOrDefault();
            SelectedFormat = Formats.FirstOrDefault();
        }
        catch (Exception ex) { ErrorMessage = $"بارگذاری فیلترها ناموفق بود: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private static void Replace(ObservableCollection<ReportFilterItem> target, IEnumerable<ReportFilterItem> source)
    {
        target.Clear();
        foreach (var item in source) target.Add(item);
    }

    private async Task GenerateReportAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            if (FromDate.HasValue && ToDate.HasValue && FromDate.Value.Date > ToDate.Value.Date)
                throw new InvalidOperationException("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");

            var filter = new ReportFilter
            {
                PrimaryTopicId = SelectedPrimaryTopic?.Id,
                SecondaryTopicId = SelectedSecondaryTopic?.Id,
                ProducerId = IsProducerFilterEnabled ? SelectedProducer?.Id : null,
                ContentProducerId = SelectedContentProducer?.Id,
                BranchId = IsBranchFilterEnabled ? SelectedBranch?.Id : null,
                FormatId = SelectedFormat?.Id,
                FromDate = FromDate.HasValue ? DateOnly.FromDateTime(FromDate.Value) : null,
                ToDate = ToDate.HasValue ? DateOnly.FromDateTime(ToDate.Value) : null,
                OnlySupplied = OnlySupplied,
                UseProductionDate = UseProductionDate
            };

            var table = await _reportService.GetReportAsync(SelectedReportType, filter);
            ReportRows = table.DefaultView;
            ReportTitle = $"گزارش {SelectedReportType}";
            if (table.Rows.Count == 0) ErrorMessage = "موردی مطابق فیلترهای انتخاب‌شده یافت نشد.";
        }
        catch (Exception ex) { ErrorMessage = $"تهیه گزارش ناموفق بود: {ex.Message}"; }
        finally
        {
            IsBusy = false;
            GenerateReportCommand.RaiseCanExecuteChanged();
            ExportExcelCommand.RaiseCanExecuteChanged();
            PrintCommand.RaiseCanExecuteChanged();
        }
    }

    private void ClearFilters()
    {
        SelectedPrimaryTopic = Topics.FirstOrDefault();
        SelectedSecondaryTopic = Topics.FirstOrDefault();
        SelectedProducer = Producers.FirstOrDefault();
        SelectedContentProducer = ContentProducers.FirstOrDefault();
        SelectedBranch = Branches.FirstOrDefault();
        SelectedFormat = Formats.FirstOrDefault();
        FromDate = null;
        ToDate = null;
        OnlySupplied = false;
        UseProductionDate = true;
        ReportRows = null;
        ReportTitle = string.Empty;
        ErrorMessage = string.Empty;
    }

    private void ExportExcel()
    {
        if (ReportRows?.Table is not { } table || ReportRows.Count == 0) return;
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"گزارش_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
            Title = "ذخیره گزارش اکسل",
            AddExtension = true
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            ExcelReportExportService.Export(table, dialog.FileName, ReportTitle);
            ErrorMessage = $"فایل اکسل ذخیره شد: {dialog.FileName}";
        }
        catch (Exception ex) { ErrorMessage = $"ایجاد فایل اکسل ناموفق بود: {ex.Message}"; }
    }

    private void PrintReport()
    {
        if (ReportRows?.Table is not { } table || ReportRows.Count == 0) return;

        try
        {
            var preview = new ReportPrintPreviewWindow(table, ReportTitle)
            {
                Owner = Application.Current.MainWindow
            };
            preview.ShowDialog();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"بازکردن پیش‌نمایش چاپ ناموفق بود: {ex.Message}";
        }
    }
}
