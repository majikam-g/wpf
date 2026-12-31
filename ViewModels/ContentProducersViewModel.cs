using System.Collections.ObjectModel;
using ChanelManagement.Services;
using ChanelManagement.Data;
using System.IO;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست صفحه‌بندی‌شده تهیه‌کنندگان محتوا
/// </summary>
public sealed class ContentProducersViewModel : ObservableObject
{
    private readonly ContentProducerService _service;

    private string _searchText = string.Empty;
    private string _fullName = string.Empty;
    private bool _isActive = true;
    private bool _isEditorVisible;
    private bool _isBusy;
    private int? _editingId;
    private int _pageNumber = 1;
    private int _pageSize = 10;
    private int _totalCount;
    private int _totalPages;
    private bool _reloadRequested;
    private string _errorMessage = string.Empty;
    private string _editorTitle = "افزودن تهیه‌کننده محتوا";

    public ObservableCollection<ContentProducerListItem> Producers { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _pageNumber = 1;
                _ = LoadAsync();
            }
        }
    }

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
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
                PreviousPageCommand.RaiseCanExecuteChanged();
                NextPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int PageSize
    {
        get => _pageSize;
        set
        {
            if (SetProperty(ref _pageSize, value))
            {
                _pageNumber = 1;
                _ = LoadAsync();
            }
        }
    }

    public int TotalCount
    {
        get => _totalCount;
        private set => SetProperty(ref _totalCount, value);
    }

    public int TotalPages
    {
        get => _totalPages;
        private set
        {
            if (SetProperty(ref _totalPages, value))
                UpdatePageInfo();
        }
    }

    public string PageInfo { get; private set; } = "صفحه ۰ از ۰";

    public string EditorTitle
    {
        get => _editorTitle;
        private set => SetProperty(ref _editorTitle, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand PreviousPageCommand { get; }
    public RelayCommand NextPageCommand { get; }

    public ContentProducersViewModel(ContentProducerService service)
    {
        _service = service;

        RefreshCommand = new RelayCommand(
            _ => _ = LoadAsync(), _ => !IsBusy);

        AddCommand = new RelayCommand(_ => BeginAdd());

        EditCommand = new RelayCommand(parameter =>
        {
            if (parameter is ContentProducerListItem item)
                BeginEdit(item);
        });

        SaveCommand = new RelayCommand(
            _ => _ = SaveAsync(), _ => !IsBusy);

        CancelCommand = new RelayCommand(_ => CloseEditor());

        PreviousPageCommand = new RelayCommand(
            _ => ChangePage(-1),
            _ => !IsBusy && _pageNumber > 1);

        NextPageCommand = new RelayCommand(
            _ => ChangePage(1),
            _ => !IsBusy && _pageNumber < TotalPages);

        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath))
            return;

        if (IsBusy)
        {
            _reloadRequested = true;
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _service.GetPageAsync(
                SearchText, _pageNumber, PageSize);

            // اگر پس از حذف یا جستجو صفحه جاری خارج از محدوده باشد،
            // آخرین صفحه معتبر دوباره دریافت می‌شود.
            if (result.TotalPages > 0 && _pageNumber > result.TotalPages)
            {
                _pageNumber = result.TotalPages;
                result = await _service.GetPageAsync(
                    SearchText, _pageNumber, PageSize);
            }

            Producers.Clear();

            foreach (var producer in result.Items)
            {
                Producers.Add(new ContentProducerListItem
                {
                    Id = producer.Id,
                    FullName = producer.FullName,
                    FolderPath = producer.FolderPath,
                    IsActive = producer.IsActive
                });
            }

            TotalCount = result.TotalCount;
            TotalPages = result.TotalPages;
            UpdatePageInfo();
            UpdatePagingCommands();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت فهرست تهیه‌کنندگان محتوا: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            UpdatePagingCommands();

            if (_reloadRequested)
            {
                _reloadRequested = false;
                _ = LoadAsync();
            }
        }
    }

    private void BeginAdd()
    {
        _editingId = null;
        FullName = string.Empty;
        IsActive = true;
        EditorTitle = "افزودن تهیه‌کننده محتوا";
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private void BeginEdit(ContentProducerListItem item)
    {
        _editingId = item.Id;
        FullName = item.FullName;
        IsActive = item.IsActive;
        EditorTitle = "ویرایش تهیه‌کننده محتوا";
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private void CloseEditor()
    {
        IsEditorVisible = false;
        ErrorMessage = string.Empty;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(FullName))
        {
            ErrorMessage = "نام تهیه‌کننده محتوا را وارد کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            await _service.SaveAsync(_editingId, FullName, IsActive);

            IsEditorVisible = false;
            await ReloadAfterSaveAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
            UpdatePagingCommands();
        }
    }

    private async Task ReloadAfterSaveAsync()
    {
        var result = await _service.GetPageAsync(
            SearchText, _pageNumber, PageSize);

        if (result.TotalPages > 0 && _pageNumber > result.TotalPages)
        {
            _pageNumber = result.TotalPages;
            result = await _service.GetPageAsync(
                SearchText, _pageNumber, PageSize);
        }

        Producers.Clear();

        foreach (var producer in result.Items)
        {
            Producers.Add(new ContentProducerListItem
            {
                Id = producer.Id,
                FullName = producer.FullName,
                FolderPath = producer.FolderPath,
                IsActive = producer.IsActive
            });
        }

        TotalCount = result.TotalCount;
        TotalPages = result.TotalPages;
        UpdatePageInfo();
    }

    private void ChangePage(int offset)
    {
        int nextPage = _pageNumber + offset;

        if (nextPage < 1 || nextPage > TotalPages || IsBusy)
            return;

        _pageNumber = nextPage;
        _ = LoadAsync();
        UpdatePagingCommands();
    }

    private void UpdatePageInfo()
    {
        PageInfo = TotalPages == 0
            ? "موردی برای نمایش وجود ندارد"
            : $"صفحه {_pageNumber} از {TotalPages}  |  تعداد کل: {TotalCount}";

        OnPropertyChanged(nameof(PageInfo));
        UpdatePagingCommands();
    }

    private void UpdatePagingCommands()
    {
        PreviousPageCommand?.RaiseCanExecuteChanged();
        NextPageCommand?.RaiseCanExecuteChanged();
    }
}