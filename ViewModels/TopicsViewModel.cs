using System.Collections.ObjectModel;
using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست موضوعات اصلی و زیرموضوع‌های موضوع انتخاب‌شده
/// </summary>
public sealed class TopicsViewModel : ObservableObject
{
    private readonly TopicService _topicService;
    private string _mainTopicSearch = string.Empty;
    private string _subTopicSearch = string.Empty;
    private TopicListItem? _selectedMainTopic;
    private string _topicTitle = string.Empty;
    private bool _topicIsActive = true;
    private bool _isSubTopicEditor;
    private bool _isEditorVisible;
    private bool _isBusy;
    private int? _editingTopicId;
    private int? _editorMainTopicId;
    private string _editorTitle = "افزودن موضوع اصلی";
    private string _errorMessage = string.Empty;
    private List<TopicListItem> _availableMainTopics = new();

    public ObservableCollection<TopicListItem> MainTopics { get; } = new();
    public ObservableCollection<TopicListItem> SubTopics { get; } = new();
    public ObservableCollection<TopicListItem> AvailableMainTopics { get; } = new();

    public string MainTopicSearch
    {
        get => _mainTopicSearch;
        set
        {
            if (SetProperty(ref _mainTopicSearch, value))
                _ = LoadMainTopicsAsync();
        }
    }

    public string SubTopicSearch
    {
        get => _subTopicSearch;
        set
        {
            if (SetProperty(ref _subTopicSearch, value))
                _ = LoadSubTopicsAsync();
        }
    }

    public TopicListItem? SelectedMainTopic
    {
        get => _selectedMainTopic;
        set
        {
            if (SetProperty(ref _selectedMainTopic, value))
            {
                OnPropertyChanged(nameof(CanAddSubTopic));
                SubTopicSearch = string.Empty;
                _ = LoadSubTopicsAsync();
            }
        }
    }

    public bool CanAddSubTopic => SelectedMainTopic?.IsActive == true;

    public string TopicTitle
    {
        get => _topicTitle;
        set => SetProperty(ref _topicTitle, value);
    }

    public bool TopicIsActive
    {
        get => _topicIsActive;
        set => SetProperty(ref _topicIsActive, value);
    }

    public bool IsSubTopicEditor
    {
        get => _isSubTopicEditor;
        private set
        {
            if (SetProperty(ref _isSubTopicEditor, value))
                OnPropertyChanged(nameof(IsMainTopicEditor));
        }
    }

    public bool IsMainTopicEditor => !IsSubTopicEditor;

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

    public bool IsEditing => _editingTopicId.HasValue;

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

    public int? EditorMainTopicId
    {
        get => _editorMainTopicId;
        set => SetProperty(ref _editorMainTopicId, value);
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddMainTopicCommand { get; }
    public RelayCommand AddSubTopicCommand { get; }
    public RelayCommand EditMainTopicCommand { get; }
    public RelayCommand EditSubTopicCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }

    public TopicsViewModel(TopicService topicService)
    {
        _topicService = topicService;

        RefreshCommand = new RelayCommand(_ => _ = RefreshAsync(), _ => !IsBusy);
        AddMainTopicCommand = new RelayCommand(_ => BeginAddMainTopic());
        AddSubTopicCommand = new RelayCommand(_ => BeginAddSubTopic(), _ => CanAddSubTopic);
        EditMainTopicCommand = new RelayCommand(p =>
        {
            if (p is TopicListItem item) BeginEditMainTopic(item);
        });
        EditSubTopicCommand = new RelayCommand(p =>
        {
            if (p is TopicListItem item) BeginEditSubTopic(item);
        });
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => CloseEditor());

        _ = LoadMainTopicsAsync();
    }

    private async Task RefreshAsync()
    {
        await LoadMainTopicsAsync();
        await LoadSubTopicsAsync();
    }

    private async Task LoadMainTopicsAsync()
    {
        if (IsBusy) return;

        int? previousId = SelectedMainTopic?.Id;
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            var rows = await _topicService.GetMainTopicsAsync(MainTopicSearch);

            MainTopics.Clear();
            foreach (var row in rows)
            {
                MainTopics.Add(new TopicListItem
                {
                    Id = row.Id,
                    Title = row.Title,
                    IsActive = row.IsActive
                });
            }

            SelectedMainTopic = MainTopics.FirstOrDefault(x => x.Id == previousId)
                                ?? MainTopics.FirstOrDefault();
            OnPropertyChanged(nameof(CanAddSubTopic));
            AddSubTopicCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت موضوعات اصلی: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSubTopicsAsync()
    {
        if (SelectedMainTopic is null)
        {
            SubTopics.Clear();
            return;
        }

        try
        {
            var rows = await _topicService.GetSubTopicsAsync(
                SelectedMainTopic.Id, SubTopicSearch);

            SubTopics.Clear();
            foreach (var row in rows)
            {
                SubTopics.Add(new TopicListItem
                {
                    Id = row.Id,
                    MainTopicId = row.MainTopicId,
                    Title = row.Title,
                    IsActive = row.IsActive
                });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت موضوعات فرعی: {ex.Message}";
        }
    }

    private void BeginAddMainTopic()
    {
        _editingTopicId = null;
        EditorTitle = "افزودن موضوع اصلی";
        IsSubTopicEditor = false;
        TopicTitle = string.Empty;
        TopicIsActive = true;
        EditorMainTopicId = null;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(IsEditing));
        IsEditorVisible = true;
    }

    private async void BeginAddSubTopic()
    {
        if (SelectedMainTopic is null || !SelectedMainTopic.IsActive) return;

        _editingTopicId = null;
        EditorTitle = "افزودن موضوع فرعی";
        IsSubTopicEditor = true;
        TopicTitle = string.Empty;
        TopicIsActive = true;
        _availableMainTopics = await _topicService.GetMainTopicsForSubTopicAsync();
        SetAvailableMainTopics();
        EditorMainTopicId = SelectedMainTopic.Id;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(IsEditing));
        IsEditorVisible = true;
    }

    private void BeginEditMainTopic(TopicListItem item)
    {
        _editingTopicId = item.Id;
        EditorTitle = "ویرایش موضوع اصلی";
        IsSubTopicEditor = false;
        TopicTitle = item.Title;
        TopicIsActive = item.IsActive;
        EditorMainTopicId = null;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(IsEditing));
        IsEditorVisible = true;
    }

    private async void BeginEditSubTopic(TopicListItem item)
    {
        _editingTopicId = item.Id;
        EditorTitle = "ویرایش موضوع فرعی";
        IsSubTopicEditor = true;
        TopicTitle = item.Title;
        TopicIsActive = item.IsActive;
        _availableMainTopics = await _topicService.GetMainTopicsForSubTopicAsync(item.MainTopicId);
        SetAvailableMainTopics();
        EditorMainTopicId = item.MainTopicId;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(IsEditing));
        IsEditorVisible = true;
    }

    private void SetAvailableMainTopics()
    {
        AvailableMainTopics.Clear();
        foreach (var topic in _availableMainTopics)
        {
            AvailableMainTopics.Add(new TopicListItem
            {
                Id = topic.Id,
                Title = topic.Title,
                IsActive = topic.IsActive
            });
        }
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(TopicTitle))
        {
            ErrorMessage = "عنوان موضوع را وارد کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            if (IsSubTopicEditor)
            {
                if (!EditorMainTopicId.HasValue)
                {
                    ErrorMessage = "موضوع اصلی را انتخاب کنید.";
                    return;
                }

                await _topicService.SaveSubTopicAsync(
                    _editingTopicId, EditorMainTopicId.Value, TopicTitle, TopicIsActive);
            }
            else
            {
                await _topicService.SaveMainTopicAsync(
                    _editingTopicId, TopicTitle, TopicIsActive);
            }

            IsEditorVisible = false;
            await LoadMainTopicsAsync();
            await LoadSubTopicsAsync();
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

    private void CloseEditor()
    {
        IsEditorVisible = false;
        ErrorMessage = string.Empty;
    }
}
