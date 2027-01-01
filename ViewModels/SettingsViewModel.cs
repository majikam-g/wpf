using ChanelManagement.Class;
using ChanelManagement.Data;
using System.IO;
using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;
using System.Windows;
using System.Collections.ObjectModel;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت تنظیمات عمومی، مسیرها و عملیات پشتیبان‌گیری
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly DatabaseBackupService _backupService;
    private readonly LegacyDatabaseUpgradeService _legacyUpgradeService;
    private readonly SettingsFileDialogService _fileDialog;
    private readonly BranchesViewModel _branchesViewModel;
    private readonly ProductionFormatsViewModel _formatsViewModel;
    private readonly UserPreferencesService _preferencesService;
    private string _selectedFontName = UserPreferencesService.DefaultFontName;

    private string _productionRootPath = string.Empty;
    private string _contentRootPath = string.Empty;
    private string _backupFolderPath = string.Empty;
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isBusy;
    private bool _isHome = true;
    private bool _isInitialSetup;
    private object? _currentSectionViewModel;

    public ObservableCollection<string> AvailableFonts { get; } = new()
    {
        "Shabnam Light FD",
        "B Yekan"
    };
    public string SelectedFontName { get => _selectedFontName; set => SetProperty(ref _selectedFontName, value); }
    public string ProductionRootPath { get => _productionRootPath; set => SetProperty(ref _productionRootPath, value); }
    public string ContentRootPath { get => _contentRootPath; set => SetProperty(ref _contentRootPath, value); }
    public string BackupFolderPath { get => _backupFolderPath; set => SetProperty(ref _backupFolderPath, value); }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                SaveStorageCommand.RaiseCanExecuteChanged();
                OpenBranchesCommand.RaiseCanExecuteChanged();
                OpenFormatsCommand.RaiseCanExecuteChanged();
                SaveBackupFolderCommand.RaiseCanExecuteChanged();
                CreateBackupCommand.RaiseCanExecuteChanged();
                RestoreBackupCommand.RaiseCanExecuteChanged();
                ImportLegacyDatabaseCommand.RaiseCanExecuteChanged();
            }
        }
    }
    public bool IsHome { get => _isHome; private set => SetProperty(ref _isHome, value); }
    public bool IsInitialSetup { get => _isInitialSetup; private set => SetProperty(ref _isInitialSetup, value); }
    public object? CurrentSectionViewModel { get => _currentSectionViewModel; private set => SetProperty(ref _currentSectionViewModel, value); }

    public RelayCommand BrowseProductionCommand { get; }
    public RelayCommand BrowseContentCommand { get; }
    public RelayCommand SaveStorageCommand { get; }
    public RelayCommand BrowseBackupCommand { get; }
    public RelayCommand SaveBackupFolderCommand { get; }
    public RelayCommand CreateBackupCommand { get; }
    public RelayCommand RestoreBackupCommand { get; }
    public RelayCommand ImportLegacyDatabaseCommand { get; }
    public RelayCommand OpenBranchesCommand { get; }
    public RelayCommand OpenFormatsCommand { get; }
    public RelayCommand BackCommand { get; }
    public RelayCommand SaveAppearanceCommand { get; }

    public SettingsViewModel(SettingsService settingsService,
        DatabaseBackupService backupService,
        LegacyDatabaseUpgradeService legacyUpgradeService,
        SettingsFileDialogService fileDialog,
        BranchesViewModel branchesViewModel,
        ProductionFormatsViewModel formatsViewModel,
        UserPreferencesService preferencesService)
    {
        _settingsService = settingsService;
        _backupService = backupService;
        _legacyUpgradeService = legacyUpgradeService;
        _fileDialog = fileDialog;
        _branchesViewModel = branchesViewModel;
        _formatsViewModel = formatsViewModel;
        _preferencesService = preferencesService;
        SelectedFontName = _preferencesService.FontName;

        BrowseProductionCommand = new RelayCommand(_ => BrowseProduction());
        BrowseContentCommand = new RelayCommand(_ => BrowseContent());
        SaveStorageCommand = new RelayCommand(_ => _ = SaveStorageAsync(), _ => !IsBusy && !IsInitialSetup);
        BrowseBackupCommand = new RelayCommand(_ => BrowseBackup());
        SaveBackupFolderCommand = new RelayCommand(_ => _ = SaveBackupFolderAsync(), _ => !IsBusy && !IsInitialSetup);
        CreateBackupCommand = new RelayCommand(_ => _ = CreateBackupAsync(), _ => !IsBusy && !IsInitialSetup);
        RestoreBackupCommand = new RelayCommand(_ => _ = RestoreBackupAsync(), _ => !IsBusy && !IsInitialSetup);
        ImportLegacyDatabaseCommand = new RelayCommand(_ => _ = ImportLegacyDatabaseAsync(), _ => !IsBusy);
        OpenBranchesCommand = new RelayCommand(_ => OpenSection(_branchesViewModel), _ => !IsInitialSetup);
        OpenFormatsCommand = new RelayCommand(_ => OpenSection(_formatsViewModel), _ => !IsInitialSetup);
        BackCommand = new RelayCommand(_ => { IsHome = true; CurrentSectionViewModel = null; });
        SaveAppearanceCommand = new RelayCommand(_ => SaveAppearance());

    }

    private void SaveAppearance()
    {
        _preferencesService.FontName = SelectedFontName;
        _preferencesService.ApplyFont();
        _preferencesService.Save();
        StatusMessage = "تنظیمات ظاهری با موفقیت ذخیره شد.";
        ErrorMessage = string.Empty;
    }

    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;

            // در اولین اجرا هنوز دیتابیسی وجود ندارد؛ نباید با خواندن تنظیمات فایل خالی ساخته شود.
            if (!File.Exists(AppDbContext.DatabasePath))
            {
                StatusMessage = "برای شروع، دیتابیس پشتیبان نرم‌افزار قبلی را از بخش انتقال اطلاعات انتخاب کنید.";
                return;
            }

            var settings = await _settingsService.GetAsync();
            ProductionRootPath = settings.ProductionRootPath;
            ContentRootPath = settings.ContentRootPath;
            BackupFolderPath = settings.BackupFolderPath ?? string.Empty;
        }
        catch (Exception ex) { ErrorMessage = $"خطا در خواندن تنظیمات: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private void BrowseProduction()
    {
        var path = _fileDialog.SelectFolder("انتخاب مسیر اصلی ذخیره تولیدات", ProductionRootPath);
        if (path is not null) ProductionRootPath = path;
    }

    private void BrowseContent()
    {
        var path = _fileDialog.SelectFolder("انتخاب مسیر اصلی ذخیره محتوا", ContentRootPath);
        if (path is not null) ContentRootPath = path;
    }

    private void BrowseBackup()
    {
        var path = _fileDialog.SelectFolder("انتخاب محل ذخیره فایل‌های پشتیبان", BackupFolderPath);
        if (path is not null) BackupFolderPath = path;
    }

    private async Task SaveStorageAsync()
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;

        try
        {
            bool hasStoredSettings = await _settingsService.HasStoredSettingsAsync();
            var current = await _settingsService.GetAsync();
            bool changed =
                !string.Equals(current.ProductionRootPath, ProductionRootPath.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(current.ContentRootPath, ContentRootPath.Trim(), StringComparison.OrdinalIgnoreCase);

            if (changed && hasStoredSettings &&
                MessageBox.Show(
                    "با تغییر مسیر، فقط فایل‌ها و ثبت‌های جدید در مسیر انتخاب‌شده ذخیره می‌شوند. اطلاعات و پوشه‌های قبلی جابه‌جا نخواهند شد.\n\nآیا ادامه می‌دهید؟",
                    "تأیید تغییر مسیر ذخیره‌سازی",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            IsBusy = true;
            await _settingsService.SaveStoragePathsAsync(ProductionRootPath, ContentRootPath, changed);
            StatusMessage = "مسیرهای ذخیره‌سازی با موفقیت ذخیره شدند.";
        }
        catch (Exception ex) { ErrorMessage = $"خطا در ذخیره مسیرها: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task SaveBackupFolderAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _settingsService.SaveBackupFolderAsync(BackupFolderPath);
            StatusMessage = "مسیر پشتیبان‌گیری ذخیره شد.";
        }
        catch (Exception ex) { ErrorMessage = $"خطا در ذخیره مسیر پشتیبان‌گیری: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task CreateBackupAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            string file = await _backupService.CreateBackupAsync();
            StatusMessage = $"پشتیبان‌گیری با موفقیت انجام شد.\n{file}";
            MessageBox.Show(StatusMessage, "پشتیبان‌گیری", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { ErrorMessage = $"خطا در پشتیبان‌گیری: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task RestoreBackupAsync()
    {
        string? selectedFile = _fileDialog.SelectBackupFile();
        if (selectedFile is null) return;

        if (MessageBox.Show(
            "با بازیابی این فایل، اطلاعات فعلی دیتابیس جایگزین می‌شود. ابتدا از دیتابیس فعلی نسخه اضطراری گرفته خواهد شد.\n\nپس از بازیابی باید برنامه را ببندید و دوباره اجرا کنید.\n\nآیا ادامه می‌دهید؟",
            "تأیید بازیابی دیتابیس",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            string emergencyFile = await _backupService.RestoreBackupAsync(selectedFile);
            StatusMessage = $"بازیابی با موفقیت انجام شد.\nنسخه اضطراری دیتابیس قبلی:\n{emergencyFile}";
            MessageBox.Show(StatusMessage + "\n\nبرای بارگذاری اطلاعات بازیابی‌شده، برنامه را ببندید و دوباره اجرا کنید.",
                "بازیابی اطلاعات", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { ErrorMessage = $"بازیابی انجام نشد: {ex.Message}"; }
        finally { IsBusy = false; }
    }


    private async Task ImportLegacyDatabaseAsync()
    {
        string? selectedFile = _fileDialog.SelectLegacyDatabaseFile();
        if (selectedFile is null)
            return;

        if (MessageBox.Show(
            "اطلاعات دیتابیس نسخه قبلی به ساختار جدید منتقل می‌شود. این عملیات ادغام نیست و دیتابیس فعلی با نسخه تبدیل‌شده جایگزین خواهد شد.\n\n" +
            "اطلاعات فایل ورودی تغییر نمی‌کند. از دیتابیس فعلی نیز نسخه اضطراری تهیه می‌شود.\n\n" +
            "پس از انتقال موفق باید برنامه را ببندید و دوباره اجرا کنید. آیا ادامه می‌دهید؟",
            "تأیید انتقال اطلاعات نسخه قبلی",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            StatusMessage = "در حال بررسی و انتقال اطلاعات نسخه قبلی...";

            string emergencyFile = await _legacyUpgradeService.UpgradeAsync(
                selectedFile, BackupFolderPath);

            StatusMessage = string.IsNullOrWhiteSpace(emergencyFile)
                ? "انتقال اطلاعات با موفقیت انجام شد."
                : $"انتقال اطلاعات با موفقیت انجام شد.\nنسخه اضطراری دیتابیس قبلی:\n{emergencyFile}";

            MessageBox.Show(
                StatusMessage + "\n\nبرای استفاده از ساختار جدید، برنامه را ببندید و دوباره اجرا کنید.",
                "انتقال اطلاعات",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusMessage = string.Empty;
            ErrorMessage = $"انتقال اطلاعات انجام نشد: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void SetInitialSetupMode()
    {
        IsInitialSetup = true;
        SaveStorageCommand.RaiseCanExecuteChanged();
        SaveBackupFolderCommand.RaiseCanExecuteChanged();
        CreateBackupCommand.RaiseCanExecuteChanged();
        RestoreBackupCommand.RaiseCanExecuteChanged();
        OpenBranchesCommand.RaiseCanExecuteChanged();
        OpenFormatsCommand.RaiseCanExecuteChanged();
    }

    public void ShowHome()
    {
        IsHome = true;
        CurrentSectionViewModel = null;

        // در حالت انتقال دیتابیس نباید اتصال دیگری به فایل مقصد باز شود.
        if (!IsInitialSetup)
            _ = LoadAsync();
    }

    private void OpenSection(object viewModel)
    {
        CurrentSectionViewModel = viewModel;
        IsHome = false;
        if (viewModel is BranchesViewModel branches)
            branches.RefreshCommand.Execute(null);
        else if (viewModel is ProductionFormatsViewModel formats)
            formats.RefreshCommand.Execute(null);
    }
}