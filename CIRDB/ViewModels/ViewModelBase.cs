using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CIRDB.ViewModels
{
    public class ViewModelBase : ObservableObject
    {
        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
