using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;
using MesFilms.Models;
using MesFilms.Services;

namespace MesFilms.Pages;

/// <summary>
/// Page Statistiques : vue d'ensemble (pourcentage de films vus,
/// compteurs, période, aperçu de taille de police, heure de séance)
/// et répartition par genre. Tout se recalcule selon la période
/// choisie (Semaine / Mois / Tout, sur DateSortie).
/// </summary>
public partial class PageStatistiques : UserControl
{
    // Vrai pendant qu'on pose des valeurs en code (chargement,
    // reconstruction des segments) : les handlers ignorent alors les
    // événements, pour ne pas recalculer en cascade. Vrai dès le
    // départ : les événements levés pendant InitializeComponent
    // (ex. : le Slider borné à son Minimum) sont ignorés aussi.
    private bool _chargement = true;

    // Période choisie : 0 = Semaine, 1 = Mois, 2 = Tout.
    private int _periodeIndex = 2;

    public PageStatistiques()
    {
        InitializeComponent();

        // L'aperçu de police part de la taille des paramètres.
        sldPolice.Value = Math.Clamp(DonneesService.Parametres.TaillePolice, 10, 28);
        txtApercu.FontSize = sldPolice.Value;

        ReconstruireSegments();
        _chargement = false;

        Langues.LangueChangee += SurLangueChangee;
        Rafraichir();
    }

    private void SurLangueChangee()
    {
        ReconstruireSegments();
        Rafraichir();
    }

    // (Re)pose les segments de période dans la langue active.
    // SegmentedItem n'est pas un DependencyObject : {DynamicResource}
    // ne peut pas suivre la langue tout seul, on reconstruit la liste
    // en gardant l'index choisi.
    private void ReconstruireSegments()
    {
        _chargement = true;
        segPeriode.ItemsSource = new List<SegmentedItem>
        {
            new SegmentedItem(Langues.Get("per_semaine"), null),
            new SegmentedItem(Langues.Get("per_mois"), null),
            new SegmentedItem(Langues.Get("per_tout"), null)
        };
        segPeriode.SelectedIndex = _periodeIndex;
        _chargement = false;
    }

    private void Periode_Changee(object sender, SelectionChangedEventArgs e)
    {
        if (_chargement) return;
        if (segPeriode.SelectedIndex < 0) return;
        _periodeIndex = segPeriode.SelectedIndex;
        Rafraichir();
    }

    private void Police_Changee(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_chargement) return;
        txtApercu.FontSize = e.NewValue;
    }

    private void HeureSeance_Changee(object sender, RoutedPropertyChangedEventArgs<TimeSpan?> e)
    {
        if (_chargement) return;

        if (e.NewValue == null)
        {
            // Champ vidé : une heure de séance doit toujours exister,
            // on repose celle des paramètres.
            _chargement = true;
            heureSeance.SelectedTime = DonneesService.Parametres.HeureRappel;
            _chargement = false;
            return;
        }

        DonneesService.Parametres.HeureRappel = e.NewValue.Value;
        DonneesService.Sauvegarder();
    }

    /// <summary>Recalcule les statistiques selon la période choisie.</summary>
    public void Rafraichir()
    {
        _chargement = true;

        List<Film> films = FilmsPeriode();
        int total = films.Count;
        int vus = films.Count(f => f.Vu);
        int pct = total == 0 ? 0 : (int)Math.Round(vus * 100.0 / total);
        double moyenne = total == 0 ? 0 : films.Average(f => f.Note);

        jaugeVus.Value = pct;
        txtVusPct.Text = Langues.Format("stats_vus_pct", pct);
        txtTotal.Text = total.ToString();
        txtVus.Text = vus.ToString();
        txtNoteMoyenne.Text = moyenne.ToString("0.0");

        heureSeance.SelectedTime = DonneesService.Parametres.HeureRappel;
        txtApercu.FontSize = sldPolice.Value;

        RemplirGenres(films);

        _chargement = false;
    }

    // Les films de la période : DateSortie >= dateMax - période, où
    // dateMax est la date de sortie la plus récente de la liste.
    // "Tout" (index 2) = aucun filtre.
    private List<Film> FilmsPeriode()
    {
        List<Film> films = DonneesService.Films;
        if (_periodeIndex == 2 || films.Count == 0)
            return films.ToList();

        DateTime dateMax = films.Max(f => f.DateSortie);
        DateTime debut = _periodeIndex == 0 ? dateMax.AddDays(-7) : dateMax.AddMonths(-1);
        return films.Where(f => f.DateSortie >= debut).ToList();
    }

    // Une section par genre présent dans la période : un Divider au
    // nom du genre (l'étiquette de la section), une barre en
    // pourcentage des films de la période et le compteur de films.
    // Les pinceaux sont posés par SetResourceReference pour suivre
    // les changements de thème comme les {DynamicResource} du XAML.
    private void RemplirGenres(List<Film> films)
    {
        panneauGenres.Children.Clear();

        if (films.Count == 0)
        {
            TextBlock vide = new TextBlock { Text = Langues.Get("films_aucun"), FontSize = 14 };
            vide.SetResourceReference(TextBlock.ForegroundProperty, "ThemeForegroundSecondary");
            panneauGenres.Children.Add(vide);
            return;
        }

        foreach (var groupe in films.GroupBy(f => f.Genre).OrderBy(g => g.Key))
        {
            int nb = groupe.Count();
            double pct = nb * 100.0 / films.Count;

            DividerCustom separateur = new DividerCustom
            {
                Text = groupe.Key,
                Margin = new Thickness(0, 12, 0, 6)
            };
            separateur.SetResourceReference(DividerCustom.TextForegroundProperty, "ThemeForeground");
            separateur.SetResourceReference(DividerCustom.TextBackgroundProperty, "ThemeBackground");
            separateur.SetResourceReference(DividerCustom.LineBrushProperty, "ThemeBorder");
            panneauGenres.Children.Add(separateur);

            ProgressBarCustom barre = new ProgressBarCustom
            {
                Minimum = 0,
                Maximum = 100,
                Value = pct,
                ShowPercentage = true,
                Height = 22
            };
            barre.SetResourceReference(Control.ForegroundProperty, "ThemeForeground");
            barre.SetResourceReference(ProgressBarCustom.FillBrushProperty, "ThemeAccent");
            barre.SetResourceReference(ProgressBarCustom.TrackBrushProperty, "ThemeBorder");
            barre.SetResourceReference(ProgressBarCustom.PercentageForegroundProperty, "ThemeForeground");

            TextBlock compteur = new TextBlock
            {
                Text = Langues.Format("stats_nb", nb),
                FontSize = 13,
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            compteur.SetResourceReference(TextBlock.ForegroundProperty, "ThemeForegroundSecondary");

            Grid ligne = new Grid();
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(barre, 0);
            Grid.SetColumn(compteur, 1);
            ligne.Children.Add(barre);
            ligne.Children.Add(compteur);
            panneauGenres.Children.Add(ligne);
        }
    }
}
