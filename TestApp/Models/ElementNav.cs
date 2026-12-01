using System.ComponentModel;

namespace MesFilms.Models;

/// <summary>
/// Le modèle minimal d'un item de la navigation : seul le badge
/// par item (ItemBadgeTextPath de la ListBox, v56) a besoin d'un
/// DataContext — il lit NbVus sur l'item. La page, elle, voyage
/// toujours dans DataHelper.Data (voir MainWindow.xaml).
/// </summary>
public class ElementNav : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private int? _nbVus;

    /// <summary>Nombre à montrer en pastille (null = pas de pastille).</summary>
    public int? NbVus
    {
        get => _nbVus;
        set
        {
            if (_nbVus == value) return;
            _nbVus = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NbVus)));
        }
    }
}
