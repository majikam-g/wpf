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
/// مدیریت فهرست و فرم ثبت و ویرایش تولید
/// </summary>
public sealed class ProductionsViewModel : ObservableObject
{
    private readonly ProductionService _service;
    private string _searchText = string.Empty;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private string _notes = string.Empty;
    private string _storagePath = string.Empty;
    private string _productionCode = string.Empty;
    private string _errorMessage = string.Empty;
    private string _editorTitle = "ثبت تولید جدید";
    private string _newCollectionTitle = string.Empty;
    private DateTime _deliveryDate = DateTime.Today;
    private DateTime? _productionDate;
    private bool _isBasedOnContent;
    private bool _useContentTopics;
    private bool _hasLogoFile;
    private bool _hasNoLogoFile;
    private bool _isEditorVisible;
    private bool _isBusy;
    private bool _isRefreshing;
    private bool _isRefreshingTopics;
    private int? _editingId;
    private decimal _countQuantity;
    private decimal _minutes;
    private decimal _seconds;
    private Content? _selectedContent;
    private Producer? _selectedProducer;
    private ProductionFormat? _selectedFormat;
    private Branch? _selectedBranch;
    private Topic? _selectedPrimaryTopic;
    private Topic? _selectedSecondaryTopic;
    private ProductionCollection? _selectedCollection;

    public ObservableCollection<ProductionListItem> Productions { get; } = new();
    public ObservableCollection<Content> Contents { get; } = new();
    public ObservableCollection<Producer> Producers { get; } = new();
    public ObservableCollection<ProductionFormat> Formats { get; } = new();
    public ObservableCollection<Branch> Branches { get; } = new();
    public ObservableCollection<Topic> Topics { get; } = new();
    public ObservableCollection<Topic> PrimaryTopics { get; } = new();
    public ObservableCollection<Topic> SecondaryTopics { get; } = new();
    public ObservableCollection<ProductionCollection> Collections { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) _ = LoadAsync(); }
    }

    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }
    public string StoragePath { get => _storagePath; private set => SetProperty(ref _storagePath, value); }
    public string ProductionCode { get => _productionCode; private set => SetProperty(ref _productionCode, value); }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string EditorTitle { get => _editorTitle; private set => SetProperty(ref _editorTitle, value); }
    public string NewCollectionTitle { get => _newCollectionTitle; set => SetProperty(ref _newCollectionTitle, value); }
    public bool CanChangeProducer => !_editingId.HasValue;
    public DateTime DeliveryDate { get => _deliveryDate; set => SetProperty(ref _deliveryDate, value); }
    public DateTime? ProductionDate { get => _productionDate; set => SetProperty(ref _productionDate, value); }
    public bool IsBasedOnContent
    {
        get => _isBasedOnContent;
        set
        {
            if (SetProperty(ref _isBasedOnContent, value))
            {
                if (value) SelectedCollection = null;
                OnPropertyChanged(nameof(IsIndependentContent));
                OnPropertyChanged(nameof(IsTopicEditable));
                ClearSecondaryTopicCommand.RaiseCanExecuteChanged();
                UpdateTopicSelection();
            }
        }
    }
    public bool IsIndependentContent
    {
        get => !IsBasedOnContent;
        set => IsBasedOnContent = !value;
    }
    public bool IsTopicEditable => !IsBasedOnContent || !UseContentTopics;
    public bool UseContentTopics
    {
        get => _useContentTopics;
        set
        {
            if (SetProperty(ref _useContentTopics, value))
            {
                OnPropertyChanged(nameof(IsTopicEditable));
                ClearSecondaryTopicCommand.RaiseCanExecuteChanged();
                UpdateTopicSelection();
            }
        }
    }
    public bool HasLogoFile { get => _hasLogoFile; set => SetProperty(ref _hasLogoFile, value); }
    public bool HasNoLogoFile { get => _hasNoLogoFile; set => SetProperty(ref _hasNoLogoFile, value); }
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
    public bool IsDurationFormat => SelectedFormat?.QuantityUnit == "Minute";
    public bool IsCountFormat => SelectedFormat?.QuantityUnit == "Count";
    public decimal CountQuantity { get => _countQuantity; set => SetProperty(ref _countQuantity, value); }
    public decimal Minutes { get => _minutes; set => SetProperty(ref _minutes, value); }
    public decimal Seconds { get => _seconds; set => SetProperty(ref _seconds, value); }

    public Content? SelectedContent
    {
        get => _selectedContent;
        set
        {
            if (SetProperty(ref _selectedContent, value))
            {
                if (IsBasedOnContent && !UseContentTopics && value is not null)
                {
                    SelectedPrimaryTopic = Topics.FirstOrDefault(x => x.Id == value.PrimaryTopicId);
                    SelectedSecondaryTopic = value.SecondaryTopicId.HasValue
                        ? Topics.FirstOrDefault(x => x.Id == value.SecondaryTopicId.Value) : null;
                }
                UpdateTopicSelection();
                UpdateStoragePath();
            }
        }
    }

    public Producer? SelectedProducer { get => _selectedProducer; set { if (SetProperty(ref _selectedProducer, value)) UpdateStoragePath(); } }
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
    public Branch? SelectedBranch { get => _selectedBranch; set => SetProperty(ref _selectedBranch, value); }
    public Topic? SelectedPrimaryTopic
    {
        get => _selectedPrimaryTopic;
        set
        {
            if (SetProperty(ref _selectedPrimaryTopic, value))
            {
                RefreshTopicCollections();
                UpdateTopicSelection();
            }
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
    public ProductionCollection? SelectedCollection { get => _selectedCollection; set => SetProperty(ref _selectedCollection, value); }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand OpenFolderCommand { get; }
    public RelayCommand AddCollectionCommand { get; }
    public RelayCommand ClearSecondaryTopicCommand { get; }

    public ProductionsViewModel(ProductionService service)
    {
        _service = service;
        RefreshCommand = new RelayCommand(_ => _ = LoadAsync(), _ => !IsBusy);
        AddCommand = new RelayCommand(_ => _ = BeginAddAsync());
        EditCommand = new RelayCommand(p => { if (p is ProductionListItem item) _ = BeginEditAsync(item.Id); });
        SaveCommand = new RelayCommand(_ => _ = SaveAsync(), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => { IsEditorVisible = false; ErrorMessage = string.Empty; });
        OpenFolderCommand = new RelayCommand(_ => OpenFolder());
        AddCollectionCommand = new RelayCommand(_ => _ = AddCollectionAsync());
        ClearSecondaryTopicCommand = new RelayCommand(_ => SelectedSecondaryTopic = null, _ => IsTopicEditable);
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath) || IsBusy || _isRefreshing) return;
        try
        {
            _isRefreshing = true;
            IsBusy = true;
            ErrorMessage = string.Empty;
            var rows = await _service.GetProductionsAsync(SearchText);
            Productions.Clear();
            foreach (var row in rows) Productions.Add(row);
        }
        catch (Exception ex) { ErrorMessage = $"خطا در بارگذاری تولیدات: {ex.Message}"; }
        finally { IsBusy = false; _isRefreshing = false; }
    }

    private async Task LoadEditorDataAsync(int? producerId = null, int? formatId = null,
        int? branchId = null, int? primaryTopicId = null, int? secondaryTopicId = null)
    {
        var tasks = new Task[]
        {
            FillAsync(Contents, _service.GetContentsAsync()),
            FillAsync(Producers, _service.GetProducersAsync(producerId)),
            FillAsync(Formats, _service.GetFormatsAsync(formatId)),
            FillAsync(Branches, _service.GetBranchesAsync(branchId)),
            FillAsync(Topics, _service.GetTopicsAsync(primaryTopicId, secondaryTopicId)),
            FillAsync(Collections, _service.GetCollectionsAsync())
        };
        await Task.WhenAll(tasks);
    }

    private static async Task FillAsync<T>(ObservableCollection<T> target, Task<List<T>> task)
    {
        var values = await task;
        target.Clear();
        foreach (var value in values) target.Add(value);
    }

    private async Task BeginAddAsync()
    {
        if (!File.Exists(AppDbContext.DatabasePath)) return;
        try
        {
            IsBusy = true;
            _editingId = null;
            OnPropertyChanged(nameof(CanChangeProducer));
            EditorTitle = "ثبت تولید جدید";
            Title = Description = Notes = StoragePath = ErrorMessage = string.Empty;
            ProductionCode = await _service.GetNextCodeAsync();
            DeliveryDate = DateTime.Today;
            ProductionDate = null;
            UseContentTopics = true;
            HasLogoFile = HasNoLogoFile = false;
            CountQuantity = Minutes = Seconds = 0;
            await LoadEditorDataAsync();
            IsBasedOnContent = Contents.Count > 0;
            SelectedContent = null;
            SelectedProducer = Producers.FirstOrDefault();
            SelectedFormat = Formats.FirstOrDefault();
            SelectedBranch = Branches.FirstOrDefault();
            SelectedCollection = null;
            SelectedPrimaryTopic = Topics.FirstOrDefault();
            SelectedSecondaryTopic = null;
            IsEditorVisible = true;
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    private async Task BeginEditAsync(int id)
    {
        try
        {
            IsBusy = true;
            var item = await _service.GetProductionAsync(id)
                ?? throw new InvalidOperationException("تولید موردنظر پیدا نشد.");
            _editingId = id;
            OnPropertyChanged(nameof(CanChangeProducer));
            EditorTitle = "ویرایش تولید";
            ProductionCode = item.Code;
            Title = item.Title;
            Description = item.Description;
            Notes = item.Notes;
            StoragePath = item.StoragePath;
            DeliveryDate = item.DeliveryDate.ToDateTime(TimeOnly.MinValue);
            ProductionDate = item.ProductionDate?.ToDateTime(TimeOnly.MinValue);
            HasLogoFile = item.HasLogoFile;
            HasNoLogoFile = item.HasNoLogoFile;
            await LoadEditorDataAsync(item.ProducerId, item.ProductionFormatId, item.BranchId,
                item.PrimaryTopicId, item.SecondaryTopicId);
            IsBasedOnContent = item.ContentId.HasValue;
            UseContentTopics = item.ContentId.HasValue &&
                Contents.FirstOrDefault(x => x.Id == item.ContentId.Value) is Content c &&
                c.PrimaryTopicId == item.PrimaryTopicId && c.SecondaryTopicId == item.SecondaryTopicId;
            SelectedContent = item.ContentId.HasValue ? Contents.FirstOrDefault(x => x.Id == item.ContentId.Value) : null;
            SelectedProducer = Producers.FirstOrDefault(x => x.Id == item.ProducerId);
            SelectedFormat = Formats.FirstOrDefault(x => x.Id == item.ProductionFormatId);
            SelectedBranch = Branches.FirstOrDefault(x => x.Id == item.BranchId);
            SelectedPrimaryTopic = Topics.FirstOrDefault(x => x.Id == item.PrimaryTopicId);
            SelectedSecondaryTopic = item.SecondaryTopicId.HasValue
                ? Topics.FirstOrDefault(x => x.Id == item.SecondaryTopicId.Value) : null;
            SelectedCollection = item.ProductionCollectionId.HasValue
                ? Collections.FirstOrDefault(x => x.Id == item.ProductionCollectionId.Value) : null;
            SetQuantity(item.Quantity);
            IsEditorVisible = true;
            ErrorMessage = string.Empty;
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    private void SetQuantity(decimal quantity)
    {
        if (SelectedFormat?.QuantityUnit == "Minute")
        {
            int total = decimal.ToInt32(Math.Round(quantity, 0, MidpointRounding.AwayFromZero));
            Minutes = total / 60;
            Seconds = total % 60;
        }
        else CountQuantity = quantity;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title)) { ErrorMessage = "عنوان تولید را وارد کنید."; return; }
        if (SelectedProducer is null || SelectedFormat is null || SelectedBranch is null)
        { ErrorMessage = "تولیدکننده، قالب تولید و شعبه را انتخاب کنید."; return; }
        if (IsBasedOnContent && SelectedContent is null)
        { ErrorMessage = "محتوای مرتبط را انتخاب کنید یا حالت مستقل از محتوا را فعال کنید."; return; }
        if (!IsBasedOnContent && SelectedPrimaryTopic is null)
        { ErrorMessage = "موضوع اول را انتخاب کنید."; return; }
        if (IsBasedOnContent && !UseContentTopics && SelectedPrimaryTopic is null)
        { ErrorMessage = "موضوع اول تولید را انتخاب کنید."; return; }

        if (ProductionDate.HasValue && DeliveryDate.Date > ProductionDate.Value.Date)
        {
            ErrorMessage = "تاریخ تحویل به تولیدکننده نباید بعد از تاریخ تولید باشد.";
            return;
        }

        decimal quantity = SelectedFormat.QuantityUnit == "Minute"
            ? (Minutes * 60) + Seconds : CountQuantity;
        int primaryId = UseContentTopics && SelectedContent is not null
            ? SelectedContent.PrimaryTopicId : SelectedPrimaryTopic!.Id;
        int? secondaryId = UseContentTopics && SelectedContent is not null
            ? SelectedContent.SecondaryTopicId : SelectedSecondaryTopic?.Id;
        int? contentId = IsBasedOnContent ? SelectedContent?.Id : null;
        int? collectionId = !IsBasedOnContent ? SelectedCollection?.Id : null;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _service.SaveAsync(_editingId, contentId, collectionId, Title, Description, Notes,
                SelectedProducer.Id, SelectedFormat.Id, SelectedBranch.Id, primaryId, secondaryId,
                UseContentTopics && IsBasedOnContent, DeliveryDate, ProductionDate, quantity, HasLogoFile, HasNoLogoFile);
            IsEditorVisible = false;
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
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

    private void UpdateTopicSelection()
    {
        if (UseContentTopics && IsBasedOnContent && SelectedContent is not null)
        {
            SelectedPrimaryTopic = Topics.FirstOrDefault(x => x.Id == SelectedContent.PrimaryTopicId);
            SelectedSecondaryTopic = SelectedContent.SecondaryTopicId.HasValue
                ? Topics.FirstOrDefault(x => x.Id == SelectedContent.SecondaryTopicId.Value) : null;
        }
    }

    private void UpdateStoragePath()
    {
        if (_editingId.HasValue && !string.IsNullOrWhiteSpace(StoragePath)) return;
        if (SelectedProducer is null || string.IsNullOrWhiteSpace(ProductionCode)) return;
        _ = UpdateStoragePathAsync();
    }

    private async Task UpdateStoragePathAsync()
    {
        try
        {
            if (SelectedProducer is null || string.IsNullOrWhiteSpace(ProductionCode)) return;
            StoragePath = await _service.GetStoragePathAsync(SelectedProducer.Id, ProductionCode);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private void OpenFolder()
    {
        if (string.IsNullOrWhiteSpace(StoragePath)) { ErrorMessage = "مسیر پوشه مشخص نیست."; return; }
        try
        {
            Directory.CreateDirectory(StoragePath);
            Process.Start(new ProcessStartInfo { FileName = StoragePath, UseShellExecute = true });
        }
        catch (Exception ex) { ErrorMessage = $"بازکردن پوشه ناموفق بود: {ex.Message}"; }
    }

    private async Task AddCollectionAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCollectionTitle))
        {
            ErrorMessage = "نام مجموعه را وارد کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            int id = await _service.CreateCollectionAsync(NewCollectionTitle);
            var collections = await _service.GetCollectionsAsync();
            Collections.Clear();
            foreach (var collection in collections) Collections.Add(collection);
            SelectedCollection = Collections.FirstOrDefault(x => x.Id == id);
            NewCollectionTitle = string.Empty;
            ErrorMessage = string.Empty;
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
