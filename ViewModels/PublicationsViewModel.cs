using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using ChanelManagement.Class;
using ChanelManagement.Data;
using ChanelManagement.Models;
using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست و فرم ثبت/ویرایش انتشارها
/// </summary>
public sealed class PublicationsViewModel : ObservableObject
{
    private readonly PublicationService _service;
    private int? _editingId;
    private bool _isBusy;
    private bool _isEditorVisible;
    private bool _isAcquired = true;
    private bool _isRefreshing;
    private string _searchText = string.Empty;
    private string _errorMessage = string.Empty;
    private string _publicationCode = string.Empty;
    private string _editorTitle = string.Empty;
    private string _title = string.Empty;
    private string _link = string.Empty;
    private string _description = string.Empty;
    private DateTime _publicationDate = DateTime.Today;
    private decimal _countQuantity;
    private decimal _minutes;
    private decimal _seconds;
    private Topic? _selectedPrimaryTopic;
    private Topic? _selectedSecondaryTopic;
    private bool _isRefreshingTopics;
    private ProductionFormat? _selectedFormat;
    private Production? _selectedProduction;

    public ObservableCollection<PublicationListItem> Publications { get; } = new();
    public ObservableCollection<Topic> Topics { get; } = new();
    public ObservableCollection<Topic> PrimaryTopics { get; } = new();
    public ObservableCollection<Topic> SecondaryTopics { get; } = new();
    public ObservableCollection<ProductionFormat> Formats { get; } = new();
    public ObservableCollection<Production> ProductionsLookup { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadAsync();
        }
    }

    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string PublicationCode { get => _publicationCode; private set => SetProperty(ref _publicationCode, value); }
    public string EditorTitle { get => _editorTitle; private set => SetProperty(ref _editorTitle, value); }
    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string Link { get => _link; set => SetProperty(ref _link, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public DateTime PublicationDate { get => _publicationDate; set => SetProperty(ref _publicationDate, value); }
    public decimal CountQuantity { get => _countQuantity; set => SetProperty(ref _countQuantity, value); }
    public decimal Minutes { get => _minutes; set => SetProperty(ref _minutes, value); }
    public decimal Seconds { get => _seconds; set => SetProperty(ref _seconds, value); }

    public bool IsAcquired
    {
        get => _isAcquired;
        set
        {
            if (SetProperty(ref _isAcquired, value))
            {
                OnPropertyChanged(nameof(IsOwnProduction));
                OnPropertyChanged(nameof(IsDurationFormat));
                OnPropertyChanged(nameof(IsCountFormat));
            }
        }
    }

    public bool IsOwnProduction
    {
        get => !IsAcquired;
        set => IsAcquired = !value;
    }

    public bool IsDurationFormat => IsAcquired && SelectedFormat?.QuantityUnit == "Minute";
    public bool IsCountFormat => IsAcquired && SelectedFormat?.QuantityUnit == "Count";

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

    public Topic? SelectedPrimaryTopic
    {
        get => _selectedPrimaryTopic;
        set
        {
            if (SetProperty(ref _selectedPrimaryTopic, value))
                RefreshTopicCollections();
        }
    }

    public Topic? SelectedSecondaryTopic
    {
        get => _selectedSecondaryTopic;
        set
        {
            if (value is not null && SelectedPrimaryTopic?.Id == value.Id)
            {
                ErrorMessage = "موضوع اول و دوم نمی‌توانند یکسان باشند.";
                return;
            }
            if (SetProperty(ref _selectedSecondaryTopic, value) && !_isRefreshingTopics)
                RefreshTopicCollections();
        }
    }

    public ProductionFormat? SelectedFormat
    {
        get => _selectedFormat;
        set
        {
            if (SetProperty(ref _selectedFormat, value))
            {
                OnPropertyChanged(nameof(IsDurationFormat));
                OnPropertyChanged(nameof(IsCountFormat));
            }
        }
    }

    public Production? SelectedProduction
    {
        get => _selectedProduction;
        set
        {
            if (SetProperty(ref _selectedProduction, value))
                _ = UpdateProductionDetailsAsync();
        }
    }

    public string ProductionTitle { get; private set; } = string.Empty;
    public string ProductionPrimaryTopicTitle { get; private set; } = string.Empty;
    public string ProductionSecondaryTopicTitle { get; private set; } = string.Empty;
    public string ProductionFormatTitle { get; private set; } = string.Empty;
    public string ProductionQuantityText { get; private set; } = string.Empty;

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand ClearSecondaryTopicCommand { get; }

    public PublicationsViewModel(PublicationService service)
    {
        _service = service;
        RefreshCommand = new RelayCommand(_ => _ = LoadAsync(), _ => !IsBusy);
        AddCommand = new RelayCommand(_ => _ = BeginAddAsync());
        EditCommand = new RelayCommand(p => { if (p is PublicationListItem item) _ = BeginEditAsync(item.Id); });
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => { IsEditorVisible = false; ErrorMessage = string.Empty; });
        ClearSecondaryTopicCommand = new RelayCommand(_ => SelectedSecondaryTopic = null);
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath) || IsBusy || _isRefreshing)
            return;

        try
        {
            _isRefreshing = true;
            IsBusy = true;
            ErrorMessage = string.Empty;
            var rows = await _service.GetPublicationsAsync(SearchText);
            Publications.Clear();
            foreach (var row in rows)
                Publications.Add(row);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در بارگذاری انتشارها: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            _isRefreshing = false;
        }
    }

    private async Task LoadEditorLookupsAsync(int? topicId = null, int? secondaryTopicId = null, int? formatId = null)
    {
        var tasks = new Task[]
        {
            FillAsync(Topics, _service.GetTopicsAsync(topicId, secondaryTopicId)),
            FillAsync(Formats, _service.GetFormatsAsync(formatId)),
            FillAsync(ProductionsLookup, _service.GetProductionsAsync())
        };
        await Task.WhenAll(tasks);
    }

    private static async Task FillAsync<T>(ObservableCollection<T> target, Task<List<T>> task)
    {
        var values = await task;
        target.Clear();
        foreach (var value in values)
            target.Add(value);
    }

    private async Task BeginAddAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath))
            return;

        try
        {
            IsBusy = true;
            _editingId = null;
            EditorTitle = "ثبت انتشار جدید";
            PublicationCode = await _service.GetNextCodeAsync();
            Title = Link = Description = ErrorMessage = string.Empty;
            PublicationDate = DateTime.Today;
            CountQuantity = Minutes = Seconds = 0;
            IsAcquired = true;
            await LoadEditorLookupsAsync();
            SelectedPrimaryTopic = Topics.FirstOrDefault();
            SelectedSecondaryTopic = null;
            RefreshTopicCollections();
            SelectedFormat = Formats.FirstOrDefault();
            SelectedProduction = null;
            ClearProductionDetails();
            IsEditorVisible = true;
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

    private async Task BeginEditAsync(int id)
    {
        try
        {
            IsBusy = true;
            var data = await _service.GetPublicationAsync(id)
                ?? throw new InvalidOperationException("انتشار موردنظر پیدا نشد.");
            var publication = data.Publication;

            _editingId = id;
            EditorTitle = "ویرایش انتشار";
            PublicationCode = publication.Code;
            Title = publication.Title;
            Link = publication.Link;
            Description = publication.Description;
            PublicationDate = publication.PublicationDate.ToDateTime(TimeOnly.MinValue);
            IsAcquired = !publication.ProductionId.HasValue;

            await LoadEditorLookupsAsync(
                publication.PrimaryTopicId,
                publication.SecondaryTopicId,
                publication.ProductionFormatId);

            SelectedPrimaryTopic = publication.PrimaryTopicId.HasValue
                ? Topics.FirstOrDefault(x => x.Id == publication.PrimaryTopicId.Value) : null;
            SelectedSecondaryTopic = publication.SecondaryTopicId.HasValue
                ? Topics.FirstOrDefault(x => x.Id == publication.SecondaryTopicId.Value) : null;
            RefreshTopicCollections();
            SelectedFormat = publication.ProductionFormatId.HasValue
                ? Formats.FirstOrDefault(x => x.Id == publication.ProductionFormatId.Value) : null;
            SelectedProduction = publication.ProductionId.HasValue
                ? ProductionsLookup.FirstOrDefault(x => x.Id == publication.ProductionId.Value) : null;

            if (publication.Quantity.HasValue)
                SetQuantity(publication.Quantity.Value);

            SetProductionDetails(data);
            ErrorMessage = string.Empty;
            IsEditorVisible = true;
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

    private void SetQuantity(decimal quantity)
    {
        if (SelectedFormat?.QuantityUnit == "Minute")
        {
            int totalSeconds = decimal.ToInt32(Math.Round(quantity, 0, MidpointRounding.AwayFromZero));
            Minutes = totalSeconds / 60;
            Seconds = totalSeconds % 60;
        }
        else
        {
            CountQuantity = quantity;
        }
    }

    private async Task UpdateProductionDetailsAsync()
    {
        if (SelectedProduction is null)
        {
            ClearProductionDetails();
            return;
        }

        try
        {
            var data = await _service.GetPublicationAsyncForProduction(SelectedProduction.Id);
            if (data is null)
            {
                ClearProductionDetails();
                return;
            }
            SetProductionDetails(data);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در دریافت مشخصات تولید: {ex.Message}";
        }
    }

    private void RefreshTopicCollections()
    {
        if (_isRefreshingTopics) return;

        _isRefreshingTopics = true;
        try
        {
            int? primaryId = SelectedPrimaryTopic?.Id;
            int? secondaryId = SelectedSecondaryTopic?.Id;

            PrimaryTopics.Clear();
            foreach (var topic in Topics.Where(x =>
                         (x.IsActive || x.Id == primaryId) && x.Id != secondaryId)
                     .OrderBy(x => x.Title))
                PrimaryTopics.Add(topic);

            SecondaryTopics.Clear();
            foreach (var topic in Topics.Where(x =>
                         (x.IsActive || x.Id == secondaryId) && x.Id != primaryId)
                     .OrderBy(x => x.Title))
                SecondaryTopics.Add(topic);

            var primary = PrimaryTopics.FirstOrDefault(x => x.Id == primaryId);
            var secondary = SecondaryTopics.FirstOrDefault(x => x.Id == secondaryId);

            if (!ReferenceEquals(_selectedPrimaryTopic, primary))
            {
                _selectedPrimaryTopic = primary;
                OnPropertyChanged(nameof(SelectedPrimaryTopic));
            }

            if (!ReferenceEquals(_selectedSecondaryTopic, secondary))
            {
                _selectedSecondaryTopic = secondary;
                OnPropertyChanged(nameof(SelectedSecondaryTopic));
            }
        }
        finally
        {
            _isRefreshingTopics = false;
        }
    }

    private void SetProductionDetails(PublicationEditData data)
    {
        ProductionTitle = data.ProductionTitle;
        ProductionPrimaryTopicTitle = data.ProductionPrimaryTopicTitle;
        ProductionSecondaryTopicTitle = data.ProductionSecondaryTopicTitle;
        ProductionFormatTitle = data.ProductionFormatTitle;
        ProductionQuantityText = data.ProductionQuantityText;
        OnPropertyChanged(nameof(ProductionTitle));
        OnPropertyChanged(nameof(ProductionPrimaryTopicTitle));
        OnPropertyChanged(nameof(ProductionSecondaryTopicTitle));
        OnPropertyChanged(nameof(ProductionFormatTitle));
        OnPropertyChanged(nameof(ProductionQuantityText));
    }

    private void ClearProductionDetails()
    {
        ProductionTitle = ProductionPrimaryTopicTitle = ProductionSecondaryTopicTitle =
            ProductionFormatTitle = ProductionQuantityText = string.Empty;
        OnPropertyChanged(nameof(ProductionTitle));
        OnPropertyChanged(nameof(ProductionPrimaryTopicTitle));
        OnPropertyChanged(nameof(ProductionSecondaryTopicTitle));
        OnPropertyChanged(nameof(ProductionFormatTitle));
        OnPropertyChanged(nameof(ProductionQuantityText));
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            ErrorMessage = "عنوان انتشار را وارد کنید.";
            return;
        }

        if (IsOwnProduction && SelectedProduction is null)
        {
            ErrorMessage = "یک تولید را انتخاب کنید.";
            return;
        }

        if (IsAcquired)
        {
            if (SelectedPrimaryTopic is null)
            {
                ErrorMessage = "موضوع اول را انتخاب کنید.";
                return;
            }
            if (SelectedFormat is null)
            {
                ErrorMessage = "قالب اثر را انتخاب کنید.";
                return;
            }
            if (SelectedFormat.QuantityUnit == "Minute" && (Minutes < 0 || Seconds < 0 || Seconds > 59))
            {
                ErrorMessage = "دقیقه باید نامنفی و ثانیه بین صفر تا ۵۹ باشد.";
                return;
            }
            if (SelectedFormat.QuantityUnit == "Count" && CountQuantity <= 0)
            {
                ErrorMessage = "تعداد اثر را وارد کنید.";
                return;
            }
        }

        decimal? quantity = null;
        if (IsAcquired)
            quantity = SelectedFormat!.QuantityUnit == "Minute"
                ? (Minutes * 60) + Seconds
                : CountQuantity;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _service.SaveAsync(
                _editingId, PublicationDate, Title, Link, Description,
                IsOwnProduction ? SelectedProduction!.Id : null,
                IsAcquired ? SelectedPrimaryTopic?.Id : null,
                IsAcquired ? SelectedSecondaryTopic?.Id : null,
                IsAcquired ? SelectedFormat?.Id : null,
                quantity);
            IsEditorVisible = false;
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
}
