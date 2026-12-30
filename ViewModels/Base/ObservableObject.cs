using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ChanelManagement.ViewModels.Base;

/// <summary>
/// کلاس پایه برای ViewModelها و اطلاع‌رسانی تغییرات Propertyها به رابط کاربری
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// اطلاع‌رسانی تغییر مقدار یک Property
    /// </summary>
    protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// تغییر مقدار Property و اطلاع‌رسانی در صورت تغییر واقعی مقدار
    /// </summary>
    protected bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);

        return true;
    }
}