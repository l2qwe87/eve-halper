using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EveHalper.Host.ViewModels;

public sealed class CharacterItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public CharacterItem(string name, IntPtr handle)
    {
        Name = name;
        Handle = handle;
    }

    public string Name { get; }

    public IntPtr Handle { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
