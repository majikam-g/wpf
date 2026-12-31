using System.Collections.ObjectModel;
using ChanelManagement.Services;
using ChanelManagement.Data;
using System.IO;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت قالب‌های تولید در بخش تنظیمات
/// </summary>
public sealed class ProductionFormatsViewModel : ObservableObject
{
    private readonly ProductionFormatService _service;
    private string _searchText = string.Empty;
    private string _title = string.Empty;
    private string _quantityUnit = "Count";
    private bool _isActive = true;
    private bool _isEditorVisible;
    private bool _isBusy;
    private int? _editingId;
    private string _errorMessage = string.Empty;
    private string _editorTitle = "افزودن قالب تولید";

    public ObservableCollection<ProductionFormatListItem> Formats { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) _ = LoadAsync(); }
    }

    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string QuantityUnit { get => _quantityUnit; set => SetProperty(ref _quantityUnit, value); }
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }
    public bool IsEditorVisible { get => _isEditorVisible; private set => SetProperty(ref _isEditorVisible, value); }
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string EditorTitle { get => _editorTitle; private set => SetProperty(ref _editorTitle, value); }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }

    public ProductionFormatsViewModel(ProductionFormatService service)
    {
        _service = service;
        RefreshCommand = new RelayCommand(_ => _ = LoadAsync(), _ => !IsBusy);
        AddCommand = new RelayCommand(_ => BeginAdd());
        EditCommand = new RelayCommand(p => { if (p is ProductionFormatListItem item) BeginEdit(item); });
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => IsEditorVisible = false);
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath))
            return;

        if (IsBusy) return;
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            var rows = await _service.GetAllAsync(SearchText);
            Formats.Clear();
            foreach (var row in rows)
                Formats.Add(new ProductionFormatListItem
                {
                    Id = row.Id, Title = row.Title,
                    QuantityUnit = row.QuantityUnit, IsActive = row.IsActive
                });
        }
        catch (Exception ex) { ErrorMessage = $"خطا در بارگذاری قالب‌ها: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private void BeginAdd()
    {
        _editingId = null;
        EditorTitle = "افزودن قالب تولید";
        Title = string.Empty;
        QuantityUnit = "Count";
        IsActive = true;
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private void BeginEdit(ProductionFormatListItem item)
    {
        _editingId = item.Id;
        EditorTitle = "ویرایش قالب تولید";
        Title = item.Title;
        QuantityUnit = item.QuantityUnit;
        IsActive = item.IsActive;
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            ErrorMessage = "عنوان قالب را وارد کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _service.SaveAsync(_editingId, Title, QuantityUnit, IsActive);
            IsEditorVisible = false;
            var rows = await _service.GetAllAsync(SearchText);
            Formats.Clear();
            foreach (var row in rows)
                Formats.Add(new ProductionFormatListItem
                {
                    Id = row.Id, Title = row.Title,
                    QuantityUnit = row.QuantityUnit, IsActive = row.IsActive
                });
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}