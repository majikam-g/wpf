using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using ChanelManagement.Class;
using ChanelManagement.Data;
using ChanelManagement.Models;
using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست و فرم ثبت و ویرایش محتوا
/// </summary>
public sealed class ContentsViewModel : ObservableObject
{
    private readonly ContentService _contentService;
    private readonly TopicService _topicService;
    private readonly List<Topic> _allTopics = new();

    private string _searchText = string.Empty;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private string _storagePath = string.Empty;
    private string _errorMessage = string.Empty;
    private string _contentCode = string.Empty;
    private string _editorTitle = "ثبت محتوای جدید";
    private DateTime? _contentDate = DateTime.Today;
    private ContentProducer? _selectedProducer;
    private Topic? _selectedPrimaryTopic;
    private Topic? _selectedSecondaryTopic;
    private ContentListItem? _selectedContent;
    private bool _isEditorVisible;
    private bool _isBusy;
    private bool _reloadRequested;
    private bool _isRefreshingTopics;
    private int? _editingContentId;

    public ObservableCollection<ContentListItem> Contents { get; } = new();
    public ObservableCollection<ContentProducer> ContentProducers { get; } = new();
    public ObservableCollection<Topic> PrimaryTopics { get; } = new();
    public ObservableCollection<Topic> SecondaryTopics { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadAsync();
        }
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public string StoragePath
    {
        get => _storagePath;
        private set => SetProperty(ref _storagePath, value);
    }

    public string ContentCode
    {
        get => _contentCode;
        private set => SetProperty(ref _contentCode, value);
    }

    public string EditorTitle
    {
        get => _editorTitle;
        private set => SetProperty(ref _editorTitle, value);
    }

    public DateTime? ContentDate
    {
        get => _contentDate;
        set => SetProperty(ref _contentDate, value);
    }

    public ContentProducer? SelectedProducer
    {
        get => _selectedProducer;
        set
        {
            if (SetProperty(ref _selectedProducer, value))
                _ = UpdateStoragePathPreviewAsync();
        }
    }

    public Topic? SelectedPrimaryTopic
    {
        get => _selectedPrimaryTopic;
        set
        {
            if (SetProperty(ref _selectedPrimaryTopic, value) && !_isRefreshingTopics)
                RefreshTopicCollections();
        }
    }

    public Topic? SelectedSecondaryTopic
    {
        get => _selectedSecondaryTopic;
        set
        {
            if (SetProperty(ref _selectedSecondaryTopic, value) && !_isRefreshingTopics)
                RefreshTopicCollections();
        }
    }

    public ContentListItem? SelectedContent
    {
        get => _selectedContent;
        set => SetProperty(ref _selectedContent, value);
    }

    public bool IsEditorVisible
    {
        get => _isEditorVisible;
        private set => SetProperty(ref _isEditorVisible, value);
    }

    public bool IsEditing => _editingContentId.HasValue;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                AddCommand.RaiseCanExecuteChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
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
    public RelayCommand OpenFolderCommand { get; }
    public RelayCommand ClearSecondaryTopicCommand { get; }

    public ContentsViewModel(ContentService contentService, TopicService topicService)
    {
        _contentService = contentService;
        _topicService = topicService;

        RefreshCommand = new RelayCommand(_ => _ = LoadAsync(), _ => !IsBusy);
        AddCommand = new RelayCommand(_ => _ = OpenEditorAsync(null), _ => !IsBusy);
        EditCommand = new RelayCommand(p =>
        {
            if (p is ContentListItem item)
                _ = OpenEditorAsync(item.Id);
        }, _ => !IsBusy);
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => CloseEditor());
        OpenFolderCommand = new RelayCommand(_ => OpenSelectedFolder());
        ClearSecondaryTopicCommand = new RelayCommand(_ => SelectedSecondaryTopic = null);

        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath) ||
            LegacyDatabaseUpgradeService.RequiresInitialSetup(AppDbContext.DatabasePath))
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
            var rows = await _contentService.GetContentsAsync(SearchText);

            Contents.Clear();
            foreach (var row in rows)
                Contents.Add(row);

            if (SelectedContent is not null)
                SelectedContent = Contents.FirstOrDefault(x => x.Id == SelectedContent.Id);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت فهرست محتواها: {ex.Message}";
        }
        finally
        {
            IsBusy = false;

            if (_reloadRequested)
            {
                _reloadRequested = false;
                _ = LoadAsync();
            }
        }
    }

    private async Task OpenEditorAsync(int? contentId)
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            _editingContentId = contentId;
            OnPropertyChanged(nameof(IsEditing));

            Content? content = contentId.HasValue
                ? await _contentService.GetContentAsync(contentId.Value)
                : null;

            if (contentId.HasValue && content is null)
                throw new InvalidOperationException("محتوای موردنظر پیدا نشد.");

            ContentProducers.Clear();
            var producers = await _contentService.GetContentProducersAsync(content?.ContentProducerId);
            foreach (var producer in producers)
                ContentProducers.Add(producer);

            _allTopics.Clear();
            _allTopics.AddRange(await _topicService.GetTopicsAsync(includeInactive: true));

            Title = content?.Title ?? string.Empty;
            Description = content?.Description ?? string.Empty;
            ContentDate = content?.ContentDate.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
            ContentCode = content?.Code ?? await _contentService.GetNextContentCodeAsync();
            SelectedProducer = ContentProducers.FirstOrDefault(x => x.Id == content?.ContentProducerId);
            _selectedPrimaryTopic = _allTopics.FirstOrDefault(x => x.Id == content?.PrimaryTopicId);
            _selectedSecondaryTopic = _allTopics.FirstOrDefault(x => x.Id == content?.SecondaryTopicId);
            OnPropertyChanged(nameof(SelectedPrimaryTopic));
            OnPropertyChanged(nameof(SelectedSecondaryTopic));

            RefreshTopicCollections();
            EditorTitle = contentId.HasValue ? "ویرایش محتوا" : "ثبت محتوای جدید";
            IsEditorVisible = true;
            await UpdateStoragePathPreviewAsync(content?.StoragePath);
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

    private void RefreshTopicCollections()
    {
        _isRefreshingTopics = true;
        try
        {
            int? primaryId = _selectedPrimaryTopic?.Id;
            int? secondaryId = _selectedSecondaryTopic?.Id;

            PrimaryTopics.Clear();
            foreach (var topic in _allTopics.Where(x =>
                         (x.IsActive || x.Id == primaryId) && x.Id != secondaryId)
                     .OrderBy(x => x.Title))
                PrimaryTopics.Add(topic);

            SecondaryTopics.Clear();
            foreach (var topic in _allTopics.Where(x =>
                         (x.IsActive || x.Id == secondaryId) && x.Id != primaryId)
                     .OrderBy(x => x.Title))
                SecondaryTopics.Add(topic);

            _selectedPrimaryTopic = PrimaryTopics.FirstOrDefault(x => x.Id == primaryId);
            _selectedSecondaryTopic = SecondaryTopics.FirstOrDefault(x => x.Id == secondaryId);
            OnPropertyChanged(nameof(SelectedPrimaryTopic));
            OnPropertyChanged(nameof(SelectedSecondaryTopic));
        }
        finally
        {
            _isRefreshingTopics = false;
        }
    }

    private async Task UpdateStoragePathPreviewAsync(string? existingPath = null)
    {
        if (_editingContentId.HasValue &&
            !string.IsNullOrWhiteSpace(existingPath))
        {
            StoragePath = existingPath;
            return;
        }

        if (SelectedProducer is null || string.IsNullOrWhiteSpace(ContentCode))
        {
            StoragePath = string.Empty;
            return;
        }

        try
        {
            // مسیر پیش‌نمایش دقیقاً با همان تنظیمات و قواعد زمان ذخیره ساخته می‌شود.
            StoragePath = await _contentService.GetStoragePathAsync(SelectedProducer.Id, ContentCode);
        }
        catch (Exception ex)
        {
            StoragePath = string.Empty;
            ErrorMessage = ex.Message;
        }
    }

    private async Task SaveAsync()
    {
        if (!ContentDate.HasValue)
        {
            ErrorMessage = "تاریخ محتوا را انتخاب کنید.";
            return;
        }

        if (SelectedProducer is null)
        {
            ErrorMessage = "تهیه‌کننده محتوا را انتخاب کنید.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            ErrorMessage = "عنوان محتوا را وارد کنید.";
            return;
        }

        if (SelectedPrimaryTopic is null)
        {
            ErrorMessage = "موضوع اول را انتخاب کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            await _contentService.SaveAsync(
                _editingContentId,
                ContentDate.Value,
                SelectedProducer.Id,
                Title,
                SelectedPrimaryTopic.Id,
                SelectedSecondaryTopic?.Id,
                Description);

            IsEditorVisible = false;
            _reloadRequested = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;

            if (_reloadRequested)
            {
                _reloadRequested = false;
                await LoadAsync();
            }
        }
    }

    private void CloseEditor()
    {
        IsEditorVisible = false;
        ErrorMessage = string.Empty;
    }

    private void OpenSelectedFolder()
    {
        try
        {
            string path = IsEditorVisible
                ? StoragePath
                : SelectedContent?.StoragePath ?? string.Empty;

            if (string.IsNullOrWhiteSpace(path) ||
                path == "مسیر پس از ذخیره محاسبه می‌شود.")
            {
                ErrorMessage = "مسیر پوشه محتوا مشخص نیست.";
                return;
            }

            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"بازکردن پوشه محتوا ناموفق بود: {ex.Message}";
        }
    }
}