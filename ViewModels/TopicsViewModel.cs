using System.Collections.ObjectModel;
using ChanelManagement.Services;
using ChanelManagement.Data;
using System.IO;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست یکپارچه موضوعات
/// </summary>
public sealed class TopicsViewModel : ObservableObject
{
    private readonly TopicService _topicService;
    private string _searchText = string.Empty;
    private TopicListItem? _selectedTopic;
    private string _topicTitle = string.Empty;
    private bool _topicIsActive = true;
    private bool _isEditorVisible;
    private bool _isBusy;
    private int? _editingTopicId;
    private string _editorTitle = "افزودن موضوع";
    private string _errorMessage = string.Empty;

    public ObservableCollection<TopicListItem> Topics { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadAsync();
        }
    }

    public TopicListItem? SelectedTopic
    {
        get => _selectedTopic;
        set => SetProperty(ref _selectedTopic, value);
    }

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
    public string EditorTitle { get => _editorTitle; private set => SetProperty(ref _editorTitle, value); }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddTopicCommand { get; }
    public RelayCommand EditTopicCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }

    public TopicsViewModel(TopicService topicService)
    {
        _topicService = topicService;
        RefreshCommand = new RelayCommand(_ => _ = LoadAsync(), _ => !IsBusy);
        AddTopicCommand = new RelayCommand(_ => BeginAdd());
        EditTopicCommand = new RelayCommand(p =>
        {
            if (p is TopicListItem item)
                BeginEdit(item);
        });
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => CloseEditor());
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (IsBusy || !File.Exists(AppDbContext.DatabasePath))
            return;

        int? selectedId = SelectedTopic?.Id;
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            var rows = await _topicService.GetTopicsAsync(SearchText);

            Topics.Clear();
            foreach (var row in rows)
            {
                Topics.Add(new TopicListItem
                {
                    Id = row.Id,
                    Title = row.Title,
                    IsActive = row.IsActive
                });
            }

            SelectedTopic = Topics.FirstOrDefault(x => x.Id == selectedId)
                ?? Topics.FirstOrDefault();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت موضوعات: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BeginAdd()
    {
        _editingTopicId = null;
        EditorTitle = "افزودن موضوع";
        TopicTitle = string.Empty;
        TopicIsActive = true;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(IsEditing));
        IsEditorVisible = true;
    }

    private void BeginEdit(TopicListItem item)
    {
        _editingTopicId = item.Id;
        EditorTitle = "ویرایش موضوع";
        TopicTitle = item.Title;
        TopicIsActive = item.IsActive;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(IsEditing));
        IsEditorVisible = true;
    }

    private async Task SaveAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _topicService.SaveTopicAsync(_editingTopicId, TopicTitle, TopicIsActive);
            IsEditorVisible = false;

            // پیش از بارگذاری مجدد، وضعیت مشغول بودن آزاد می‌شود تا LoadAsync اجرا شود.
            IsBusy = false;
            await LoadAsync();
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
