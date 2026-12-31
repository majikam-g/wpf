using System.Collections.ObjectModel;
using ChanelManagement.Services;
using ChanelManagement.Data;
using System.IO;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست، جستجو و فرم ثبت یا ویرایش تولیدکنندگان
/// </summary>
public sealed class ProducersViewModel : ObservableObject
{
    private readonly ProducerService _service;
    private string _searchText = string.Empty;
    private string _fullName = string.Empty;
    private string _folderPath = string.Empty;
    private bool _isActive = true;
    private bool _isEditorVisible;
    private bool _isBusy;
    private int? _editingId;
    private string _errorMessage = string.Empty;
    private string _editorTitle = "افزودن تولیدکننده";

    public ObservableCollection<ProducerListItem> Producers { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadAsync();
        }
    }

    public string FullName
    {
        get => _fullName;
        set
        {
            if (SetProperty(ref _fullName, value))
                _ = UpdateFolderPathAsync();
        }
    }

    public string FolderPath
    {
        get => _folderPath;
        private set => SetProperty(ref _folderPath, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public bool IsEditorVisible
    {
        get => _isEditorVisible;
        private set => SetProperty(ref _isEditorVisible, value);
    }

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

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public string EditorTitle
    {
        get => _editorTitle;
        private set => SetProperty(ref _editorTitle, value);
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }

    public ProducersViewModel(ProducerService service)
    {
        _service = service;

        RefreshCommand = new RelayCommand(_ => _ = LoadAsync(), _ => !IsBusy);
        AddCommand = new RelayCommand(_ => BeginAdd());
        EditCommand = new RelayCommand(parameter =>
        {
            if (parameter is ProducerListItem item)
                BeginEdit(item);
        });
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => CloseEditor());

        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath))
            return;

        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var items = await _service.GetProducersAsync(SearchText);
            Producers.Clear();

            foreach (var producer in items)
            {
                Producers.Add(new ProducerListItem
                {
                    Id = producer.Id,
                    FullName = producer.FullName,
                    FolderPath = producer.FolderPath,
                    IsActive = producer.IsActive
                });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت فهرست تولیدکنندگان: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BeginAdd()
    {
        _editingId = null;
        FullName = string.Empty;
        FolderPath = string.Empty;
        IsActive = true;
        EditorTitle = "افزودن تولیدکننده";
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private void BeginEdit(ProducerListItem item)
    {
        _editingId = item.Id;
        FullName = item.FullName;
        FolderPath = item.FolderPath;
        IsActive = item.IsActive;
        EditorTitle = "ویرایش تولیدکننده";
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private void CloseEditor()
    {
        IsEditorVisible = false;
        ErrorMessage = string.Empty;
    }

    private async Task UpdateFolderPathAsync()
    {
        // مسیر نمایشی از مسیر پایه تنظیمات و نام واردشده ساخته می‌شود.
        try
        {
            FolderPath = await _service.GetFolderPathAsync(FullName);
        }
        catch
        {
            FolderPath = string.Empty;
        }
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(FullName))
        {
            ErrorMessage = "نام تولیدکننده را وارد کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            await _service.SaveAsync(_editingId, FullName, IsActive);
            IsEditorVisible = false;
            await LoadAfterSaveAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadAfterSaveAsync()
    {
        var items = await _service.GetProducersAsync(SearchText);
        Producers.Clear();

        foreach (var producer in items)
        {
            Producers.Add(new ProducerListItem
            {
                Id = producer.Id,
                FullName = producer.FullName,
                FolderPath = producer.FolderPath,
                IsActive = producer.IsActive
            });
        }
    }
}
