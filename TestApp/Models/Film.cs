using System.Collections.ObjectModel;
using System.ComponentModel;

namespace MesFilms.Models;

/// <summary>
/// Un film enregistré : titre, genre, réalisateur, année, durée,
/// note, vu ou non, date de sortie, acteurs (étiquettes) et critique
/// en Markdown. INotifyPropertyChanged écrit à la main (pas de
/// framework). L'année suit la date de sortie à la sauvegarde
/// (Annee = DateSortie.Year, posé par la fiche du film).
/// </summary>
public class Film : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private int _id;
    private string _titre = "";
    private string _genre = "";
    private string _realisateur = "";
    private int _annee;
    private int _dureeMinutes;
    private double _note;
    private bool _vu;
    private DateTime _dateSortie = DateTime.Today;
    private ObservableCollection<string> _tags = new();
    private string _critique = "";

    public int Id
    {
        get => _id;
        set => Definir(ref _id, value, nameof(Id));
    }

    public string Titre
    {
        get => _titre;
        set => Definir(ref _titre, value, nameof(Titre));
    }

    public string Genre
    {
        get => _genre;
        set => Definir(ref _genre, value, nameof(Genre));
    }

    public string Realisateur
    {
        get => _realisateur;
        set => Definir(ref _realisateur, value, nameof(Realisateur));
    }

    public int Annee
    {
        get => _annee;
        set => Definir(ref _annee, value, nameof(Annee));
    }

    public int DureeMinutes
    {
        get => _dureeMinutes;
        set => Definir(ref _dureeMinutes, value, nameof(DureeMinutes));
    }

    public double Note
    {
        get => _note;
        set => Definir(ref _note, value, nameof(Note));
    }

    public bool Vu
    {
        get => _vu;
        set => Definir(ref _vu, value, nameof(Vu));
    }

    public DateTime DateSortie
    {
        get => _dateSortie;
        set => Definir(ref _dateSortie, value, nameof(DateSortie));
    }

    public ObservableCollection<string> Tags
    {
        get => _tags;
        set => Definir(ref _tags, value, nameof(Tags));
    }

    public string Critique
    {
        get => _critique;
        set => Definir(ref _critique, value, nameof(Critique));
    }

    // Pose la valeur et prévient l'interface si elle a vraiment changé.
    private void Definir<T>(ref T champ, T valeur, string nom)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur)) return;
        champ = valeur;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
    }
}
