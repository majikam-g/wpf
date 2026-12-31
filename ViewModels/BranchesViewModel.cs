using System.Collections.ObjectModel;
using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت فهرست، جستجو و فرم ثبت یا ویرایش شعب
/// </summary>
public sealed class BranchesViewModel : ObservableObject
{
    private readonly BranchService _branchService;

    private string _searchText = string.Empty;
    private string _branchTitle = string.Empty;
    private bool _branchIsActive = true;
    private bool _isEditorVisible;
    private bool _isEditing;
    private int? _editingBranchId;
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _editorTitle = "ثبت شعبه جدید";

    public ObservableCollection<BranchListItem> Branches { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadBranchesAsync();
        }
    }

    public string BranchTitle
    {
        get => _branchTitle;
        set => SetProperty(ref _branchTitle, value);
    }

    public bool BranchIsActive
    {
        get => _branchIsActive;
        set => SetProperty(ref _branchIsActive, value);
    }

    public bool IsEditorVisible
    {
        get => _isEditorVisible;
        private set => SetProperty(ref _isEditorVisible, value);
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set => SetProperty(ref _isEditing, value);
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
    public RelayCommand CancelCommand { get; }
    public RelayCommand SaveCommand { get; }

    public BranchesViewModel(BranchService branchService)
    {
        _branchService = branchService;

        RefreshCommand = new RelayCommand(
            _ => _ = LoadBranchesAsync(),
            _ => !IsBusy);

        AddCommand = new RelayCommand(_ => BeginAdd());
        EditCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is BranchListItem item)
                    BeginEdit(item);
            });

        CancelCommand = new RelayCommand(_ => CloseEditor());
        SaveCommand = new RelayCommand(
            _ => _ = SaveAsync(),
            _ => !IsBusy);

        _ = LoadBranchesAsync();
    }

    private async Task LoadBranchesAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var items = await _branchService.GetBranchesAsync(SearchText);

            Branches.Clear();
            foreach (var branch in items)
            {
                Branches.Add(new BranchListItem
                {
                    Id = branch.Id,
                    Title = branch.Title,
                    IsActive = branch.IsActive
                });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"خطا در بارگذاری شعب: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BeginAdd()
    {
        _editingBranchId = null;
        IsEditing = false;
        EditorTitle = "ثبت شعبه جدید";
        BranchTitle = string.Empty;
        BranchIsActive = true;
        ErrorMessage = string.Empty;
        IsEditorVisible = true;
    }

    private void BeginEdit(BranchListItem item)
    {
        _editingBranchId = item.Id;
        IsEditing = true;
        EditorTitle = "ویرایش شعبه";
        BranchTitle = item.Title;
        BranchIsActive = item.IsActive;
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
        if (string.IsNullOrWhiteSpace(BranchTitle))
        {
            ErrorMessage = "نام شعبه را وارد کنید.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            await _branchService.SaveBranchAsync(
                _editingBranchId,
                BranchTitle,
                BranchIsActive);

            IsEditorVisible = false;
            await LoadBranchesAfterSaveAsync();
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

    private async Task LoadBranchesAfterSaveAsync()
    {
        var items = await _branchService.GetBranchesAsync(SearchText);

        Branches.Clear();
        foreach (var branch in items)
        {
            Branches.Add(new BranchListItem
            {
                Id = branch.Id,
                Title = branch.Title,
                IsActive = branch.IsActive
            });
        }
    }
}
