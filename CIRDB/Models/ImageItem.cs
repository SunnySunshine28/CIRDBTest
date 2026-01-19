using Avalonia.Media.Imaging;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIRDB.Models;

public class ImageItem
{
    private bool _isSelected;

    public string FilePath { get; }
    public Bitmap Image { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            OnPropertyChanged(nameof(IsSelected));
        }
    }

    public ImageItem(string filePath)
    {
        FilePath = filePath;
        Image = new Bitmap(filePath);
    }

    public ImageItem(Avalonia.Media.Imaging.Bitmap bitmap)
    {
        Image = bitmap;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
