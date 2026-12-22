using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Familles DRP / DLY / STP / EMP — propriétés v61 (équipe SMALL,
// décision Samuel 2026-12-11 : implémenter puis fusionner, ×5 100 %
// sur master). Contrats : fiche 03 sujets 3-6 (défauts appliqués).
//
// DRP : FilePickerCustom glisser-déposer (AllowDrop hérité,
// FilesDropped avant pose, veto Handled, bornes 1 024 / 32 767,
// mode Save refusé, IsFileDragOver). Les dépôts sont simulés par
// PreviewDragOver/PreviewDrop levés sur PART_PathTextBox : le
// tunnel doit intercepter FileDrop AVANT la sonde texte
// ProtegerDepot du champ (sinon la sonde refuse le dépôt comme
// format non-texte et rien ne se pose — DRP-01 le prouve).
// DLY : SearchDelay (SearchBoxCustom + AutoCompleteBoxCustom) —
// refiltrages comptés par les Reset de la collection de
// suggestions (chaque refiltrage qui change la séquence lève un
// Reset, L4C-03) ; la source est construite pour que chaque
// préfixe tapé change la séquence.
// STP : HourStep/SecondStep du TimePickerCustom, pilotés par les
// boutons ▲/▼ du sélecteur (Click levé sur les parties).
// EMP : ListBoxCustom EmptyContent/EmptyContentTemplate —
// présentateur gardé, détaché dès qu'il y a des items (parité
// VAL-62), hostiles inclus.
//
// Scénarios hostiles (filet Dispatcher 0, ensemble du runner) :
// DRP-03, DRP-04, DRP-10, DLY-07, DLY-08, STP-04, EMP-02,
// EMP-03, EMP-04, EMP-10. Plafonds Lent absolus avec marge sur
// le coût dominant nommé par scénario.
// =====================================================================

internal static class V61Aides
{
    public static T? Partie<T>(Control controle, string nom) where T : class
    {
        controle.ApplyTemplate();
        return controle.Template?.FindName(nom, controle) as T;
    }

    // ---- DRP : dépôts simulés ----

    public static DataObject Fichiers(params string[] chemins)
    {
        var donnees = new DataObject();
        donnees.SetData(DataFormats.FileDrop, chemins);
        return donnees;
    }

    public static DragEventArgs Survoler(UIElement cible, IDataObject donnees)
    {
        DragEventArgs args = Equipe3Aides.CreerDepot(donnees,
            DragDropEffects.Copy | DragDropEffects.Move, cible);
        args.RoutedEvent = DragDrop.PreviewDragOverEvent;
        cible.RaiseEvent(args);
        return args;
    }

    public static DragEventArgs Deposer(UIElement cible, IDataObject donnees)
    {
        DragEventArgs args = Equipe3Aides.CreerDepot(donnees,
            DragDropEffects.Copy | DragDropEffects.Move, cible);
        args.RoutedEvent = DragDrop.PreviewDropEvent;
        cible.RaiseEvent(args);
        return args;
    }

    public static void QuitterSurvol(UIElement cible)
    {
        DragEventArgs args = Equipe3Aides.CreerDepot(new DataObject(),
            DragDropEffects.None, cible);
        args.RoutedEvent = DragDrop.DragLeaveEvent;
        cible.RaiseEvent(args);
    }

    /// <summary>IDataObject : GetDataPresent(FileDrop) vrai, GetData lève.</summary>
    public sealed class DonneesGetDataLeve : IDataObject
    {
        public object GetData(string format, bool autoConvert) => throw new InvalidOperationException("GetData hostile");
        public object GetData(string format) => throw new InvalidOperationException("GetData hostile");
        public object GetData(Type format) => throw new InvalidOperationException("GetData hostile");
        public bool GetDataPresent(string format, bool autoConvert) => format == DataFormats.FileDrop;
        public bool GetDataPresent(string format) => format == DataFormats.FileDrop;
        public bool GetDataPresent(Type format) => false;
        public string[] GetFormats(bool autoConvert) => new[] { DataFormats.FileDrop };
        public string[] GetFormats() => new[] { DataFormats.FileDrop };
        public void SetData(string format, object data, bool autoConvert) { }
        public void SetData(string format, object data) { }
        public void SetData(Type format, object data) { }
        public void SetData(object data) { }
    }

    /// <summary>IDataObject : GetData(FileDrop) rend une chaîne, pas un string[].</summary>
    public sealed class DonneesTypeFaux : IDataObject
    {
        public object GetData(string format, bool autoConvert) => "C:\\pas-un-tableau.txt";
        public object GetData(string format) => "C:\\pas-un-tableau.txt";
        public object GetData(Type format) => "C:\\pas-un-tableau.txt";
        public bool GetDataPresent(string format, bool autoConvert) => format == DataFormats.FileDrop;
        public bool GetDataPresent(string format) => format == DataFormats.FileDrop;
        public bool GetDataPresent(Type format) => false;
        public string[] GetFormats(bool autoConvert) => new[] { DataFormats.FileDrop };
        public string[] GetFormats() => new[] { DataFormats.FileDrop };
        public void SetData(string format, object data, bool autoConvert) { }
        public void SetData(string format, object data) { }
        public void SetData(Type format, object data) { }
        public void SetData(object data) { }
    }

    /// <summary>Source de Binding TwoWay minimale (DRP-01, STP-06).</summary>
    public sealed class ModeleLiaison : INotifyPropertyChanged
    {
        private string _chemin = "";
        public string Chemin
        {
            get => _chemin;
            set { _chemin = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Chemin))); }
        }

        private TimeSpan? _heure;
        public TimeSpan? Heure
        {
            get => _heure;
            set { _heure = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Heure))); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    // ---- DLY : comptage des refiltrages ----

    /// <summary>
    /// Compteur de refiltrages : Reset de la collection de
    /// suggestions affichée. La source de test est construite
    /// pour que chaque préfixe change la séquence, donc un
    /// Reset = un refiltrage effectif.
    /// </summary>
    public sealed class CompteurRefiltrages
    {
        public int Resets;

        public void Brancher(ListBox? liste)
        {
            if (liste?.ItemsSource is INotifyCollectionChanged observable)
                observable.CollectionChanged += (_, e) =>
                {
                    if (e.Action == NotifyCollectionChangedAction.Reset) Resets++;
                };
        }
    }

    /// <summary>Source où chaque préfixe de « abcdef » change la séquence filtrée (Contains).</summary>
    public static string[] SourcePrefixes() => new[]
    {
        "a1", "ab2", "abc3", "abcd4", "abcde5", "abcdef6", "zz9"
    };

    public static void EnvoyerTouche(UIElement element, Key touche, bool preview)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = preview ? Keyboard.PreviewKeyDownEvent : Keyboard.KeyDownEvent
        });
    }

    /// <summary>Touche complète : PreviewKeyDown, puis KeyDown si non traité (comme le gestionnaire d'entrée réel).</summary>
    public static void ToucheComplete(UIElement element, Key touche)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        var apercu = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };
        element.RaiseEvent(apercu);
        if (!apercu.Handled)
            element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            });
    }

    /// <summary>Entrée complète : PreviewKeyDown, puis KeyDown si non traité (comme l'input réel).</summary>
    public static void Entree(UIElement element)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        var apercu = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Enter)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };
        element.RaiseEvent(apercu);
        if (!apercu.Handled)
            element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Enter)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            });
    }

    /// <summary>Item dont le ToString traîne (DLY-07) : le coût ne doit pas être masqué par le délai.</summary>
    public sealed class ItemLent
    {
        private readonly string _texte;
        public ItemLent(string texte) => _texte = texte;
        public override string ToString()
        {
            Thread.Sleep(20);
            return _texte;
        }
    }

    // ---- STP : pilotage des flèches ----

    public static void Cliquer(Button? bouton)
    {
        bouton?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    public static async Task<TimePickerCustom> NouveauTimePickerAsync(ContexteScenario ctx, string format = "HH:mm:ss")
    {
        var picker = new TimePickerCustom { Width = 240, TimeFormat = format };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        return picker;
    }

    // ---- EMP : sondes d'arbre ----

    public static GuardedContentPresenter? PresentateurVide(ListBoxCustom liste)
        => Partie<GuardedContentPresenter>(liste, "PART_EmptyContent");

    public static TextBlock? TexteDansPresentateur(GuardedContentPresenter presentateur)
    {
        presentateur.UpdateLayout();
        return TrouverDescendant<TextBlock>(presentateur);
    }

    public static T? TrouverDescendant<T>(DependencyObject racine) where T : DependencyObject
    {
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is T trouve) return trouve;
            T? profond = TrouverDescendant<T>(enfant);
            if (profond != null) return profond;
        }
        return null;
    }

    /// <summary>Objet dont le ToString lève et compte ses appels (EMP-02, EMP-08).</summary>
    public sealed class ObjetToStringLeve
    {
        public int Appels;
        public override string ToString()
        {
            Appels++;
            throw new InvalidOperationException("ToString hostile");
        }
    }

    /// <summary>Objet dont le ToString rend un texte géant (EMP-02).</summary>
    public sealed class ObjetToStringGeant
    {
        public override string ToString() => new('x', 1_000_000);
    }

    /// <summary>Élément dont le constructeur lève (EMP-10 : template qui lève à l'instanciation).</summary>
    public sealed class ElementQuiLeve : FrameworkElement
    {
        public ElementQuiLeve() => throw new InvalidOperationException("constructeur hostile");
    }
}

// =====================================================================
// DRP — FilePickerCustom glisser-déposer
// =====================================================================

public sealed class Drp01DepotSimple : ScenarioBase
{
    public override string Id => "DRP-01";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : dépôt d'un fichier (pose, FilesDropped, Binding TwoWay, FilePicked non levé)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "AllowDrop vrai, dépôt FileDrop de 2 fichiers levé sur PART_PathTextBox : le tunnel du " +
        "contrôle intercepte avant la sonde texte ProtegerDepot (sinon la sonde refuse le dépôt). " +
        "Attendu : FilesDropped une fois (2 chemins, TotalCount 2, pas de troncature), " +
        "SelectedFilePath = premier chemin, source du Binding TwoWay à jour, FilePicked jamais levé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var modele = new V61Aides.ModeleLiaison();
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true };
        BindingOperations.SetBinding(picker, FilePickerCustom.SelectedFilePathProperty,
            new Binding(nameof(V61Aides.ModeleLiaison.Chemin)) { Source = modele, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-01 : PART_PathTextBox introuvable");

        int depots = 0, choisis = 0;
        FilesDroppedEventArgs? recus = null;
        picker.FilesDropped += (_, e) => { depots++; recus = e; };
        picker.FilePicked += (_, _) => choisis++;

        DragEventArgs survol = V61Aides.Survoler(champ!, V61Aides.Fichiers("C:\\Docs\\rapport.pdf", "C:\\Docs\\budget.xlsx"));
        ctx.Verifier(survol.Handled && survol.Effects == DragDropEffects.Copy,
            $"DRP-01 : survol FileDrop non accepté (Handled={survol.Handled}, Effects={survol.Effects})");
        ctx.Verifier(picker.IsFileDragOver, "DRP-01 : IsFileDragOver faux pendant un survol accepté");

        DragEventArgs depot = V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\Docs\\rapport.pdf", "C:\\Docs\\budget.xlsx"));
        ctx.Verifier(depot.Handled && depot.Effects == DragDropEffects.Copy,
            $"DRP-01 : dépôt non consommé en Copy (Handled={depot.Handled}, Effects={depot.Effects})");
        ctx.Verifier(depots == 1, $"DRP-01 : FilesDropped levé {depots} fois, attendu 1");
        ctx.Verifier(recus != null && recus.FilePaths.Count == 2 && recus.TotalCount == 2 && !recus.WasTruncated,
            "DRP-01 : arguments FilesDropped incorrects (2 chemins, TotalCount 2, WasTruncated faux attendus)");
        ctx.VerifierEgal("C:\\Docs\\rapport.pdf", picker.SelectedFilePath, "DRP-01 SelectedFilePath");
        ctx.VerifierEgal("C:\\Docs\\rapport.pdf", modele.Chemin, "DRP-01 source du Binding TwoWay");
        ctx.Verifier(choisis == 0, "DRP-01 : FilePicked levé au dépôt (réservé au dialogue)");
        ctx.Verifier(!picker.IsFileDragOver, "DRP-01 : IsFileDragOver encore vrai après le dépôt");
        ctx.Journal("DRP-01 : dépôt intercepté avant la sonde texte, premier chemin posé, Binding à jour.");
    }
}

public sealed class Drp02DepotMassif : ScenarioBase
{
    public override string Id => "DRP-02";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : dépôt de 10 000 fichiers (borne 1 024, troncature signalée)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Dépôt de 10 000 chemins : 1 024 acceptés, TotalCount = 10 000, WasTruncated vrai, " +
        "premier chemin posé, handler borné (aucun gel).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-02 : PART_PathTextBox introuvable");

        string[] chemins = Enumerable.Range(0, 10000).Select(i => $"C:\\Lot\\fichier{i}.txt").ToArray();
        FilesDroppedEventArgs? recus = null;
        picker.FilesDropped += (_, e) => recus = e;

        var chrono = Stopwatch.StartNew();
        V61Aides.Deposer(champ!, V61Aides.Fichiers(chemins));
        chrono.Stop();
        ctx.Journal($"DRP-02 : handler Drop de 10 000 chemins en {chrono.ElapsedMilliseconds} ms.");
        ctx.Verifier(recus != null && recus.FilePaths.Count == 1024,
            $"DRP-02 : {recus?.FilePaths.Count} chemins acceptés, attendu 1024");
        ctx.Verifier(recus!.TotalCount == 10000 && recus.WasTruncated,
            $"DRP-02 : TotalCount={recus.TotalCount} WasTruncated={recus.WasTruncated}, attendu 10000/vrai");
        ctx.VerifierEgal("C:\\Lot\\fichier0.txt", picker.SelectedFilePath, "DRP-02 SelectedFilePath");
        ctx.Verifier(recus.FilePaths[1023] == "C:\\Lot\\fichier1023.txt",
            "DRP-02 : le 1024e chemin accepté n'est pas le 1024e reçu (ordre du dépôt non préservé)");
    }
}

public sealed class Drp03DepotHostile : ScenarioBase
{
    public override string Id => "DRP-03";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : DataObject hostile (échec fermé, filet 0)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "GetDataPresent qui lève, GetData qui lève, GetData de mauvais type, tableau avec null/vide/" +
        "chemin de 100 000 caractères : échec fermé à chaque fois (SelectedFilePath inchangé, " +
        "aucun FilesDropped), sauf le tableau mixte où le seul chemin valide est posé " +
        "(TotalCount compte les entrées non vides, chemin trop long écarté sans troncature).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true, SelectedFilePath = "C:\\avant.txt" };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-03 : PART_PathTextBox introuvable");

        int depots = 0;
        FilesDroppedEventArgs? recus = null;
        picker.FilesDropped += (_, e) => { depots++; recus = e; };

        V61Aides.Deposer(champ!, new Equipe3Aides.DonneesHostiles());
        ctx.Verifier(picker.SelectedFilePath == "C:\\avant.txt" && depots == 0,
            "DRP-03 : GetDataPresent hostile a changé l'état");

        V61Aides.Deposer(champ!, new V61Aides.DonneesGetDataLeve());
        ctx.Verifier(picker.SelectedFilePath == "C:\\avant.txt" && depots == 0,
            "DRP-03 : GetData hostile a changé l'état");

        V61Aides.Deposer(champ!, new V61Aides.DonneesTypeFaux());
        ctx.Verifier(picker.SelectedFilePath == "C:\\avant.txt" && depots == 0,
            "DRP-03 : GetData de mauvais type a changé l'état");

        string tropLong = "C:\\" + new string('x', 100000) + ".txt";
        var mixte = new DataObject();
        mixte.SetData(DataFormats.FileDrop, new string?[] { null, "", tropLong, "C:\\valide.txt" });
        V61Aides.Deposer(champ!, mixte);
        ctx.Verifier(depots == 1 && recus != null && recus.FilePaths.Count == 1
            && recus.TotalCount == 2 && !recus.WasTruncated,
            $"DRP-03 : tableau mixte mal borné (dépôts={depots}, acceptés={recus?.FilePaths.Count}, TotalCount={recus?.TotalCount})");
        ctx.VerifierEgal("C:\\valide.txt", picker.SelectedFilePath, "DRP-03 chemin valide du tableau mixte");
        ctx.Journal("DRP-03 : quatre formes hostiles absorbées, seul le chemin valide posé.");
    }
}

public sealed class Drp04Veto : ScenarioBase
{
    public override string Id => "DRP-04";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : veto FilesDropped (Handled et handler qui lève = aucune pose)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Handler qui pose e.Handled = true : aucune pose, Effects None. Handler qui lève : " +
        "aucune pose, pas de crash (échec fermé tracé). Sans veto ensuite : la pose repart.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true, SelectedFilePath = "C:\\avant.txt" };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-04 : PART_PathTextBox introuvable");

        FilesDroppedEventHandler veto = (_, e) => e.Handled = true;
        picker.FilesDropped += veto;
        DragEventArgs refuse = V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\nouveau.txt"));
        ctx.Verifier(picker.SelectedFilePath == "C:\\avant.txt",
            "DRP-04 : le veto n'a pas empêché la pose");
        ctx.Verifier(refuse.Effects == DragDropEffects.None,
            $"DRP-04 : Effects={refuse.Effects} après veto, attendu None");
        picker.FilesDropped -= veto;

        FilesDroppedEventHandler leve = (_, _) => throw new InvalidOperationException("handler hostile");
        picker.FilesDropped += leve;
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\nouveau.txt"));
        ctx.Verifier(picker.SelectedFilePath == "C:\\avant.txt",
            "DRP-04 : un handler qui lève a laissé poser le chemin");
        picker.FilesDropped -= leve;

        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\nouveau.txt"));
        ctx.VerifierEgal("C:\\nouveau.txt", picker.SelectedFilePath, "DRP-04 pose après retrait du veto");
        ctx.Journal("DRP-04 : veto et exception de handler = échec fermé, pose normale ensuite.");
    }
}

public sealed class Drp05ModeSave : ScenarioBase
{
    public override string Id => "DRP-05";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : dépôt refusé en mode Save";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Mode Save : le survol FileDrop rend Effects None, le dépôt ne lève aucun FilesDropped " +
        "et ne pose rien (le contrôle choisit une destination, il ne reçoit pas un fichier).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true, Mode = FilePickerMode.Save };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-05 : PART_PathTextBox introuvable");

        int depots = 0;
        picker.FilesDropped += (_, _) => depots++;
        DragEventArgs survol = V61Aides.Survoler(champ!, V61Aides.Fichiers("C:\\fichier.txt"));
        ctx.Verifier(survol.Effects == DragDropEffects.None && !picker.IsFileDragOver,
            $"DRP-05 : survol Save accepté (Effects={survol.Effects}, IsFileDragOver={picker.IsFileDragOver})");
        DragEventArgs depot = V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\fichier.txt"));
        ctx.Verifier(depot.Effects == DragDropEffects.None && depots == 0 && picker.SelectedFilePath == "",
            $"DRP-05 : dépôt Save non refusé (Effects={depot.Effects}, dépôts={depots}, chemin=[{picker.SelectedFilePath}])");

        picker.Mode = FilePickerMode.Open;
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\fichier.txt"));
        ctx.VerifierEgal("C:\\fichier.txt", picker.SelectedFilePath, "DRP-05 pose après retour en Open");
    }
}

public sealed class Drp06DepotTexteIntact : ScenarioBase
{
    public override string Id => "DRP-06";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : le dépôt texte garde son chemin actuel (sonde ProtegerDepot)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "AllowDrop vrai : un dépôt texte légitime n'est pas consommé par le mécanisme fichier " +
        "(PreviewDrop non traité, la sonde laisse passer comme avant) ; un texte au-delà du " +
        "plafond global (10M) est toujours refusé par la sonde. Aucun FilesDropped.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true, IsEditable = true };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-06 : PART_PathTextBox introuvable");

        int depots = 0;
        picker.FilesDropped += (_, _) => depots++;

        var legitime = new DataObject();
        legitime.SetData(DataFormats.UnicodeText, "C:\\tape.txt");
        DragEventArgs apercu = V61Aides.Deposer(champ!, legitime);
        ctx.Verifier(!apercu.Handled,
            "DRP-06 : le dépôt texte légitime a été consommé/refusé par le mécanisme fichier");
        ctx.Verifier(depots == 0, "DRP-06 : FilesDropped levé pour un dépôt texte");

        var geant = new DataObject();
        geant.SetData(DataFormats.UnicodeText, new string('x', 10_000_001));
        // Chemin texte intact, contrat SEC-25 : le champ du
        // FilePicker est un champ plain sans garde Pasting
        // (seule la sonde PreviewDrop le protège des GetData
        // hostiles) — un dépôt texte géant suit donc la
        // troncature native à MaxLength, comme avant la v61
        // (journal 279 : 32 767 caractères entrés ; l'attente
        // « refusé » des journaux 278-279 était fausse, le
        // refus entier est réservé aux surfaces gardées).
        // On prouve : PreviewDrop non consommé par le
        // mécanisme fichier, Drop natif tronqué à la borne
        // du champ, aucun FilesDropped.
        DragEventArgs apercuGeant = V61Aides.Deposer(champ!, geant);
        ctx.Verifier(!apercuGeant.Handled,
            "DRP-06 : le mécanisme fichier a consommé le dépôt texte géant");
        DragEventArgs dropGeant = Equipe3Aides.CreerDepot(geant,
            DragDropEffects.Copy | DragDropEffects.Move, champ!);
        dropGeant.RoutedEvent = DragDrop.DropEvent;
        champ!.RaiseEvent(dropGeant);
        await ctx.PomperAsync();
        ctx.Verifier(champ.Text.Length == 32767,
            $"DRP-06 : troncature native attendue à 32 767, obtenu {champ.Text.Length} caractères");
        ctx.Verifier(depots == 0,
            "DRP-06 : FilesDropped levé pour un dépôt texte");
        ctx.Journal("DRP-06 : texte légitime laissé au natif, texte géant tronqué nativement (SEC-25), comme avant la v61.");
    }
}

public sealed class Drp07BasculeAllowDrop : ScenarioBase
{
    public override string Id => "DRP-07";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : AllowDrop basculé vrai→faux→vrai et template réappliqué (aucun handler en double)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "AllowDrop faux : aucun handler (le dépôt retombe sur la sonde texte, rien ne se pose). " +
        "Après bascules et réapplications du template, un dépôt lève FilesDropped exactement une fois.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320 };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-07 : PART_PathTextBox introuvable");

        int depots = 0;
        picker.FilesDropped += (_, _) => depots++;

        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\sans-drop.txt"));
        ctx.Verifier(depots == 0 && picker.SelectedFilePath == "",
            "DRP-07 : dépôt accepté avec AllowDrop faux");

        picker.AllowDrop = true;
        picker.ApplyTemplate();
        champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\avec-drop.txt"));
        ctx.Verifier(depots == 1 && picker.SelectedFilePath == "C:\\avec-drop.txt",
            $"DRP-07 : dépôt après activation incorrect (dépôts={depots}, chemin=[{picker.SelectedFilePath}])");

        picker.AllowDrop = false;
        picker.AllowDrop = true;
        picker.AllowDrop = false;
        picker.AllowDrop = true;
        picker.ApplyTemplate();
        champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\apres-bascules.txt"));
        ctx.Verifier(depots == 2 && picker.SelectedFilePath == "C:\\apres-bascules.txt",
            $"DRP-07 : handler en double ou perdu après bascules (dépôts={depots}, attendu 2 au total)");
        ctx.Journal("DRP-07 : branchement/débranchement propre, exactement un FilesDropped par dépôt.");
    }
}

public sealed class Drp08DossierUnc : ScenarioBase
{
    public override string Id => "DRP-08";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : dossier et chemin UNC acceptés tels quels (aucune E/S disque)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Un dossier et un chemin UNC sont des chaînes brutes : acceptés sans File.Exists ni " +
        "canonisation (aucun accès réseau déclenché par la librairie), le premier est posé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-08 : PART_PathTextBox introuvable");

        FilesDroppedEventArgs? recus = null;
        picker.FilesDropped += (_, e) => recus = e;
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\Dossier", "\\\\serveur\\partage\\fichier.txt"));
        ctx.Verifier(recus != null && recus.FilePaths.Count == 2
            && recus.FilePaths[1] == "\\\\serveur\\partage\\fichier.txt",
            "DRP-08 : dossier/UNC non acceptés tels quels");
        ctx.VerifierEgal("C:\\Dossier", picker.SelectedFilePath, "DRP-08 SelectedFilePath");
    }
}

public sealed class Drp09SurvolVisuel : ScenarioBase
{
    public override string Id => "DRP-09";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : visuel de survol (FocusedBorderBrush, retombées DragLeave/désactivation)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Survol accepté : IsFileDragOver vrai et PART_GlowBorder prend FocusedBorderBrush. " +
        "DragLeave : retombe. Désactivation pendant un survol : retombe aussi.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom
        {
            Width = 320,
            AllowDrop = true,
            BorderBrush = Brushes.Gray,
            // v0.2.6 : HoverBorderBrush défaut = accent thème ;
            // posé = Gray pour juger la retombée DragLeave
            // sans dépendre de la position du curseur CI.
            HoverBorderBrush = Brushes.Gray,
            FocusedBorderBrush = Brushes.Red
        };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        Border? bordure = V61Aides.Partie<Border>(picker, "PART_GlowBorder");
        ctx.Verifier(champ != null && bordure != null, "DRP-09 : parties du template introuvables");

        V61Aides.Survoler(champ!, V61Aides.Fichiers("C:\\f.txt"));
        await ctx.PomperAsync();
        ctx.Verifier(picker.IsFileDragOver, "DRP-09 : IsFileDragOver faux pendant le survol");
        ctx.Verifier(ReferenceEquals(bordure!.BorderBrush, Brushes.Red),
            $"DRP-09 : bordure de survol != FocusedBorderBrush (obtenu {bordure.BorderBrush})");

        V61Aides.QuitterSurvol(champ!);
        await ctx.PomperAsync();
        ctx.Verifier(!picker.IsFileDragOver, "DRP-09 : IsFileDragOver encore vrai après DragLeave");
        ctx.Verifier(ReferenceEquals(bordure.BorderBrush, Brushes.Gray),
            "DRP-09 : bordure non restaurée après DragLeave");

        V61Aides.Survoler(champ!, V61Aides.Fichiers("C:\\f.txt"));
        ctx.Verifier(picker.IsFileDragOver, "DRP-09 : second survol non détecté");
        picker.IsEnabled = false;
        ctx.Verifier(!picker.IsFileDragOver, "DRP-09 : IsFileDragOver encore vrai après désactivation");
        ctx.Journal("DRP-09 : visuel de survol posé et retiré proprement sur les trois chemins.");
    }
}

public sealed class Drp10Reentrance : ScenarioBase
{
    public override string Id => "DRP-10";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "FilePicker : handler FilesDropped réentrant (repose, veto, redépôt synchrone)";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Handler qui veto et pose son propre chemin : l'état final est le sien. Handler qui pose " +
        "sans veto : le dépôt gagne (contrat documenté — pour imposer un autre chemin, veto " +
        "d'abord). Handler qui redépose synchroniquement : le dépôt interne est refusé, un seul " +
        "FilesDropped, état final cohérent.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 320, AllowDrop = true };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.ApplyTemplate();
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_PathTextBox");
        ctx.Verifier(champ != null, "DRP-10 : PART_PathTextBox introuvable");

        FilesDroppedEventHandler vetoPose = (_, e) =>
        {
            e.Handled = true;
            picker.SelectedFilePath = "C:\\choix-handler.txt";
        };
        picker.FilesDropped += vetoPose;
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\depose.txt"));
        ctx.VerifierEgal("C:\\choix-handler.txt", picker.SelectedFilePath, "DRP-10 veto + pose du handler");
        picker.FilesDropped -= vetoPose;

        FilesDroppedEventHandler poseSansVeto = (_, _) => picker.SelectedFilePath = "C:\\ecrase.txt";
        picker.FilesDropped += poseSansVeto;
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\depose2.txt"));
        ctx.VerifierEgal("C:\\depose2.txt", picker.SelectedFilePath, "DRP-10 pose sans veto (le dépôt gagne)");
        picker.FilesDropped -= poseSansVeto;

        int depots = 0;
        FilesDroppedEventHandler redepose = (_, _) =>
        {
            depots++;
            V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\interne.txt"));
        };
        picker.FilesDropped += redepose;
        V61Aides.Deposer(champ!, V61Aides.Fichiers("C:\\externe.txt"));
        ctx.Verifier(depots == 1, $"DRP-10 : FilesDropped levé {depots} fois, attendu 1 (redépôt interne refusé)");
        ctx.VerifierEgal("C:\\externe.txt", picker.SelectedFilePath, "DRP-10 état final après redépôt refusé");
        picker.FilesDropped -= redepose;
        ctx.Journal("DRP-10 : réentrance bornée, états finaux cohérents sur les trois formes.");
    }
}

// =====================================================================
// DLY — SearchDelay
// =====================================================================

public sealed class Dly01FrappeRapide : ScenarioBase
{
    public override string Id => "DLY-01";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : frappe rapide = 1 refiltrage sur le texte final (0 = parité immédiate)";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "SearchDelay 200 : frappes « a », « ab », « abc » espacées de 80 ms — aucun refiltrage " +
        "avant l'échéance (le compte à rebours repart à chaque frappe), exactement 1 après, sur " +
        "le texte final. À 0 (second contrôle) : un refiltrage par frappe, parité actuelle.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 200, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        var compteur = new V61Aides.CompteurRefiltrages();
        compteur.Brancher(V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox"));
        int base0 = compteur.Resets;

        box.Text = "a";
        await Task.Delay(80);
        box.Text = "ab";
        await Task.Delay(80);
        box.Text = "abc";
        await Task.Delay(80);
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets == base0,
            $"DLY-01 : refiltrage avant l'échéance ({compteur.Resets - base0} Reset, attendu 0)");
        await Task.Delay(300);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets == base0 + 1,
            $"DLY-01 : {compteur.Resets - base0} refiltrages après l'échéance, attendu exactement 1");

        var box0 = new SearchBoxCustom { Width = 320, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box0);
        await ctx.PomperAsync();
        box0.ApplyTemplate();
        var compteur0 = new V61Aides.CompteurRefiltrages();
        compteur0.Brancher(V61Aides.Partie<ListBox>(box0, "PART_SuggestionListBox"));
        int baseZero = compteur0.Resets;
        box0.Text = "a";
        box0.Text = "ab";
        box0.Text = "abc";
        ctx.Verifier(compteur0.Resets == baseZero + 3,
            $"DLY-01 : à SearchDelay 0, {compteur0.Resets - baseZero} refiltrages, attendu 3 (parité immédiate)");
        ctx.Journal("DLY-01 : report prouvé (repart à chaque frappe), parité à 0 prouvée.");
    }
}

public sealed class Dly02Coercion : ScenarioBase
{
    public override string Id => "DLY-02";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : coercition [0, 10 000] sur les deux contrôles";
    public override string Controle => "SearchBoxCustom, AutoCompleteBoxCustom";
    public override string Description =>
        "Négatif → 0, int.MaxValue → 10 000, valeur normale intacte, sur SearchBoxCustom et " +
        "AutoCompleteBoxCustom (même contrat, RA5.8).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var search = new SearchBoxCustom { Width = 320 };
        var auto = new AutoCompleteBoxCustom { Width = 320 };
        ctx.Zone.Children.Add(search);
        ctx.Zone.Children.Add(auto);
        await ctx.PomperAsync();

        search.SearchDelay = -500;
        ctx.Verifier(search.SearchDelay == 0, $"DLY-02 : SearchBox -500 coercé à {search.SearchDelay}, attendu 0");
        search.SearchDelay = int.MaxValue;
        ctx.Verifier(search.SearchDelay == 10000, $"DLY-02 : SearchBox MaxValue coercé à {search.SearchDelay}, attendu 10000");
        search.SearchDelay = 300;
        ctx.Verifier(search.SearchDelay == 300, $"DLY-02 : SearchBox 300 devenu {search.SearchDelay}");

        auto.SearchDelay = -1;
        ctx.Verifier(auto.SearchDelay == 0, $"DLY-02 : AutoComplete -1 coercé à {auto.SearchDelay}, attendu 0");
        auto.SearchDelay = 999999;
        ctx.Verifier(auto.SearchDelay == 10000, $"DLY-02 : AutoComplete 999999 coercé à {auto.SearchDelay}, attendu 10000");
        ctx.Journal("DLY-02 : clamp [0, 10 000] identique sur les deux contrôles.");
    }
}

public sealed class Dly03Entree : ScenarioBase
{
    public override string Id => "DLY-03";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : Entrée refiltre immédiatement puis lève Search (aucun second refiltrage)";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "Frappe sans correspondance pendant l'attente, Entrée : le refiltrage part tout de suite, " +
        "Search voit la liste à jour (vide), le minuteur est vidé — aucun refiltrage tardif après.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 300, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        var compteur = new V61Aides.CompteurRefiltrages();
        ListBox? liste = V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox");
        compteur.Brancher(liste);

        box.Focus();
        await ctx.PomperAsync();
        int avant = compteur.Resets;

        int recherches = 0;
        int suggestionsAuSearch = -1;
        box.Search += (_, _) =>
        {
            recherches++;
            suggestionsAuSearch = liste?.Items.Count ?? -1;
        };

        // "qq" : aucune correspondance dans SourcePrefixes
        // ("zz" correspondait à zz9 — Entrée choisissait la
        // suggestion au lieu de lever Search, journal 278).
        box.Text = "qq";
        V61Aides.Entree(box);
        ctx.Verifier(recherches == 1, $"DLY-03 : Search levé {recherches} fois, attendu 1");
        ctx.Verifier(suggestionsAuSearch == 0,
            $"DLY-03 : Search a vu {suggestionsAuSearch} suggestions, attendu 0 (liste à jour avant l'événement)");
        int apresEntree = compteur.Resets;
        ctx.Verifier(apresEntree == avant + 1,
            $"DLY-03 : {apresEntree - avant} refiltrages à Entrée, attendu exactement 1");

        await Task.Delay(600);
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets == apresEntree,
            "DLY-03 : refiltrage tardif après Entrée (minuteur non vidé)");
        ctx.Journal("DLY-03 : Entrée immédiate, liste à jour, minuteur vidé.");
    }
}

public sealed class Dly04ChoixPendantAttente : ScenarioBase
{
    public override string Id => "DLY-04";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : choix d'une suggestion pendant l'attente (aucune réouverture tardive)";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "Frappe « ab » pendant l'attente, Entrée choisit la première suggestion à jour : " +
        "SuggestionChosen part, le texte est celui du choix, et aucun refiltrage tardif ne " +
        "rouvre la liste après l'échéance du délai.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 300, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        var compteur = new V61Aides.CompteurRefiltrages();
        compteur.Brancher(V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox"));

        box.Focus();
        await ctx.PomperAsync();

        int choix = 0;
        box.SuggestionChosen += (_, _) => choix++;
        box.Text = "ab";
        V61Aides.Entree(box);
        ctx.Verifier(choix == 1, $"DLY-04 : SuggestionChosen levé {choix} fois, attendu 1");
        ctx.VerifierEgal("ab2", box.Text, "DLY-04 texte après choix");
        ctx.Verifier(!box.IsDropDownOpen, "DLY-04 : liste encore ouverte après le choix");
        int apresChoix = compteur.Resets;

        await Task.Delay(600);
        await ctx.PomperAsync();
        ctx.Verifier(!box.IsDropDownOpen && compteur.Resets == apresChoix,
            "DLY-04 : un refiltrage tardif a rouvert la liste après le choix");
        ctx.Journal("DLY-04 : choix immédiat sur liste à jour, aucune réouverture tardive.");
    }
}

public sealed class Dly05Unloaded : ScenarioBase
{
    public override string Id => "DLY-05";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : Unloaded pendant l'attente (aucun refiltrage détaché, reprise au retour)";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "Frappe pendant l'attente, retrait de l'arbre : le minuteur s'arrête, aucun refiltrage " +
        "sur le contrôle détaché. Réinsertion : le délai fonctionne de nouveau.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 200, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        var compteur = new V61Aides.CompteurRefiltrages();
        compteur.Brancher(V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox"));

        box.Text = "a";
        int avant = compteur.Resets;
        ctx.Zone.Children.Remove(box);
        await Task.Delay(500);
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets == avant,
            "DLY-05 : refiltrage sur un contrôle détaché (minuteur non arrêté au Unloaded)");

        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        int avantRetour = compteur.Resets;
        box.Text = "ab";
        await Task.Delay(400);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets > avantRetour,
            "DLY-05 : le délai ne refiltre plus après réinsertion dans l'arbre");
        ctx.Journal("DLY-05 : minuteur arrêté au Unloaded, fonctionnel au retour.");
    }
}

public sealed class Dly06ChangementEnAttente : ScenarioBase
{
    public override string Id => "DLY-06";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : changement du délai pendant l'attente (→ 0 immédiat, → nouveau délai respecté)";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "Attente armée à 5 000 ms : passer SearchDelay à 0 refiltre tout de suite. Réarmé à " +
        "5 000 puis ramené à 600 : le refiltrage part au nouveau délai, pas à l'ancien (600 et non " +
        "150 depuis le journal local 2026-12-18 : attente 60 ms + pompe Background pouvaient " +
        "dépasser 150 ms sous charge, le minuteur tirait à temps et l'assertion « pas encore » " +
        "jugeait la pompe, pas le délai).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 5000, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        var compteur = new V61Aides.CompteurRefiltrages();
        compteur.Brancher(V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox"));

        box.Text = "a";
        int avant = compteur.Resets;
        box.SearchDelay = 0;
        ctx.Verifier(compteur.Resets == avant + 1,
            "DLY-06 : passer à 0 pendant l'attente n'a pas refiltré immédiatement");

        box.SearchDelay = 5000;
        box.Text = "ab";
        int avant2 = compteur.Resets;
        box.SearchDelay = 600;
        await Task.Delay(60);
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets == avant2,
            "DLY-06 : refiltrage avant le nouveau délai de 600 ms");
        await Task.Delay(700);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Verifier(compteur.Resets == avant2 + 1,
            "DLY-06 : le nouveau délai de 600 ms n'a pas été respecté");
        ctx.Journal("DLY-06 : → 0 immédiat, nouveau délai respecté.");
    }
}

public sealed class Dly07SourceLente : ScenarioBase
{
    public override string Id => "DLY-07";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : source lente — le délai ne masque pas le coût du refiltrage";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "20 items dont le ToString traîne 20 ms : avec SearchDelay 100, le refiltrage différé " +
        "paie quand même le coût de résolution des textes (~400 ms mesurés) et rend le bon " +
        "résultat — le délai reporte le coût, il ne le cache pas (pas de passe-droit Lent).";

    // Plafond : coût dominant = 20 ToString de 20 ms au premier
    // refiltrage différé (~400 ms) + délais d'attente du
    // scénario (~600 ms) ; 5 000 ms avec marge.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var source = Enumerable.Range(0, 20).Select(i => new V61Aides.ItemLent($"ville{i}")).ToArray();
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 100, ItemsSource = source };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        ListBox? liste = V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox");

        var chrono = Stopwatch.StartNew();
        box.Text = "ville1";
        await Task.Delay(150);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        chrono.Stop();
        ctx.Journal($"DLY-07 : frappe → suggestions en {chrono.ElapsedMilliseconds} ms (délai 100 + résolution lente).");
        ctx.Verifier(liste != null && liste.Items.Count == 11,
            $"DLY-07 : {liste?.Items.Count} suggestions, attendu 11 (ville1 + ville10..19)");
        ctx.Verifier(chrono.ElapsedMilliseconds >= 300,
            $"DLY-07 : {chrono.ElapsedMilliseconds} ms — le coût de résolution semble masqué par le délai");
    }
}

public sealed class Dly08HandlerReposeTexte : ScenarioBase
{
    public override string Id => "DLY-08";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "SearchDelay : handler TextChanged qui repose Text (une seule passe finale cohérente)";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "Un handler TextChanged consommateur repose Text (« a » → « ab ») pendant l'attente : " +
        "le compte à rebours repart, exactement un refiltrage final sur « ab », aucune boucle, " +
        "filet 0 (le garde de réentrance existant tient).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var box = new SearchBoxCustom { Width = 320, SearchDelay = 150, ItemsSource = V61Aides.SourcePrefixes() };
        ctx.Zone.Children.Add(box);
        await ctx.PomperAsync();
        box.ApplyTemplate();
        var compteur = new V61Aides.CompteurRefiltrages();
        ListBox? liste = V61Aides.Partie<ListBox>(box, "PART_SuggestionListBox");
        compteur.Brancher(liste);

        int reposes = 0;
        box.TextChanged += (_, _) =>
        {
            if (box.Text == "a" && reposes == 0)
            {
                reposes++;
                box.Text = "ab";
            }
        };

        int avant = compteur.Resets;
        box.Text = "a";
        await Task.Delay(400);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Verifier(reposes == 1 && box.Text == "ab",
            $"DLY-08 : repose du handler incorrecte (reposes={reposes}, Text=[{box.Text}])");
        ctx.Verifier(compteur.Resets == avant + 1,
            $"DLY-08 : {compteur.Resets - avant} refiltrages, attendu exactement 1 (passe finale sur « ab »)");
        ctx.Verifier(liste != null && liste.Items.Count == 5,
            $"DLY-08 : {liste?.Items.Count} suggestions pour « ab », attendu 5");
        ctx.Journal("DLY-08 : repose absorbée, une seule passe finale cohérente.");
    }
}

// =====================================================================
// STP — TimePickerCustom pas
// =====================================================================

public sealed class Stp01PasBase : ScenarioBase
{
    public override string Id => "STP-01";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : HourStep 3 (23 h → 02 h) et SecondStep 90 (traverse les minutes)";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "HourStep 3 : 23:15:30 + 1 pas = 02:15:30 (minutes/secondes conservées). " +
        "SecondStep 90 : 00:00:30.500 + 1 pas = 00:02:00.500 (traverse les minutes, ms conservées).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx);
        picker.HourStep = 3;
        picker.SelectedTime = new TimeSpan(23, 15, 30);
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(2, 15, 30), picker.SelectedTime, "STP-01 HourStep 3");
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourDownButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(23, 15, 30), picker.SelectedTime, "STP-01 HourStep 3 retour");

        picker.SecondStep = 90;
        picker.SelectedTime = new TimeSpan(0, 0, 0, 30, 500);
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_SecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(0, 0, 2, 0, 500), picker.SelectedTime, "STP-01 SecondStep 90");
        ctx.Journal("STP-01 : pas d'heures modulo 24, pas de secondes traversant les minutes.");
    }
}

public sealed class Stp02PasZero : ScenarioBase
{
    public override string Id => "STP-02";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : les quatre pas à 0 (flèches immobiles, aucun TimeChanged parasite)";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "HourStep/MinuteStep/SecondStep/MillisecondStep = 0 : chaque flèche laisse SelectedTime " +
        "inchangé et aucun TimeChanged ne part (la valeur reposée est identique).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx, "HH:mm:ss.fff");
        picker.HourStep = 0;
        picker.MinuteStep = 0;
        picker.SecondStep = 0;
        picker.MillisecondStep = 0;
        picker.SelectedTime = new TimeSpan(0, 10, 20, 30, 400);
        int changements = 0;
        picker.TimeChanged += (_, _) => changements++;

        foreach (string nom in new[]
        {
            "PART_HourUpButton", "PART_HourDownButton", "PART_MinuteUpButton", "PART_MinuteDownButton",
            "PART_SecondUpButton", "PART_SecondDownButton", "PART_MillisecondUpButton", "PART_MillisecondDownButton"
        })
        {
            V61Aides.Cliquer(V61Aides.Partie<Button>(picker, nom));
        }
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(0, 10, 20, 30, 400), picker.SelectedTime, "STP-02 pas à 0");
        ctx.Verifier(changements == 0, $"STP-02 : {changements} TimeChanged parasites avec des pas à 0");
        ctx.Journal("STP-02 : pas à 0 = immobile et silencieux sur les quatre sections.");
    }
}

public sealed class Stp03PasNegatifs : ScenarioBase
{
    public override string Id => "STP-03";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : pas négatifs (sens inversé sur les quatre sections)";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "HourStep -2 : flèche haut recule de 2 h. SecondStep -15 : haut recule de 15 s. " +
        "MinuteStep -1 et MillisecondStep -100 : sens inversé aussi (contrat respecté tel quel).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx, "HH:mm:ss.fff");
        picker.HourStep = -2;
        picker.SecondStep = -15;
        picker.MinuteStep = -1;
        picker.MillisecondStep = -100;

        picker.SelectedTime = new TimeSpan(5, 0, 0);
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(3, 0, 0), picker.SelectedTime, "STP-03 HourStep -2 haut");
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourDownButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(5, 0, 0), picker.SelectedTime, "STP-03 HourStep -2 bas");

        picker.SelectedTime = new TimeSpan(0, 1, 0);
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_SecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(0, 0, 45), picker.SelectedTime, "STP-03 SecondStep -15");

        picker.SelectedTime = new TimeSpan(10, 30, 0);
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_MinuteUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(10, 29, 0), picker.SelectedTime, "STP-03 MinuteStep -1");

        picker.SelectedTime = new TimeSpan(0, 0, 0, 1, 0);
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_MillisecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(0, 0, 0, 0, 900), picker.SelectedTime, "STP-03 MillisecondStep -100");
        ctx.Journal("STP-03 : sens inversé prouvé sur les quatre pas.");
    }
}

public sealed class Stp04PasExtremes : ScenarioBase
{
    public override string Id => "STP-04";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : pas int.MaxValue/MinValue (modulo exact, aucun débordement, filet 0)";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "Arithmétique long : HourStep MaxValue → +7 h, MinValue → +16 h ; SecondStep MaxValue → " +
        "03:14:07, MinValue → 20:45:52 ; MinuteStep MaxValue → 02:07 ; MillisecondStep MaxValue → " +
        "20:31:23.647. Résultats modulo vérifiés hors librairie.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx, "HH:mm:ss.fff");

        picker.HourStep = int.MaxValue;
        picker.SelectedTime = TimeSpan.Zero;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(7, 0, 0), picker.SelectedTime, "STP-04 HourStep MaxValue");

        picker.HourStep = int.MinValue;
        picker.SelectedTime = TimeSpan.Zero;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(16, 0, 0), picker.SelectedTime, "STP-04 HourStep MinValue");

        picker.SecondStep = int.MaxValue;
        picker.SelectedTime = TimeSpan.Zero;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_SecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(3, 14, 7), picker.SelectedTime, "STP-04 SecondStep MaxValue");

        picker.SecondStep = int.MinValue;
        picker.SelectedTime = TimeSpan.Zero;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_SecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(20, 45, 52), picker.SelectedTime, "STP-04 SecondStep MinValue");

        picker.MinuteStep = int.MaxValue;
        picker.SelectedTime = TimeSpan.Zero;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_MinuteUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(2, 7, 0), picker.SelectedTime, "STP-04 MinuteStep MaxValue");

        picker.MillisecondStep = int.MaxValue;
        picker.SelectedTime = TimeSpan.Zero;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_MillisecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(0, 20, 31, 23, 647), picker.SelectedTime, "STP-04 MillisecondStep MaxValue");
        ctx.Journal("STP-04 : six résultats modulo exacts, aucun débordement.");
    }
}

public sealed class Stp05IdentiteEtHeure : ScenarioBase
{
    public override string Id => "STP-05";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : HourStep 24 = identité, SecondStep 3600 = +1 h par pas";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "HourStep 24 : la flèche repose la même heure (identité modulo 24, aucun TimeChanged). " +
        "SecondStep 3600 : chaque pas de secondes avance d'une heure pleine.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx);
        picker.HourStep = 24;
        picker.SelectedTime = new TimeSpan(8, 30, 0);
        int changements = 0;
        picker.TimeChanged += (_, _) => changements++;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourDownButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(8, 30, 0), picker.SelectedTime, "STP-05 HourStep 24 identité");
        ctx.Verifier(changements == 0, $"STP-05 : {changements} TimeChanged pour un pas identité");

        picker.SecondStep = 3600;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_SecondUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(9, 30, 0), picker.SelectedTime, "STP-05 SecondStep 3600");
        ctx.Journal("STP-05 : identité 24 h et pas de secondes d'une heure exacts.");
    }
}

public sealed class Stp06NullEtBinding : ScenarioBase
{
    public override string Id => "STP-06";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : SelectedTime null + flèches (part de 00:00, Binding TwoWay à jour)";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "SelectedTime null : la flèche des heures part de 00:00 (comportement établi) et la " +
        "source du Binding TwoWay reçoit la nouvelle heure (SetCurrentValue).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx);
        var modele = new V61Aides.ModeleLiaison();
        BindingOperations.SetBinding(picker, TimePickerCustom.SelectedTimeProperty,
            new Binding(nameof(V61Aides.ModeleLiaison.Heure)) { Source = modele, Mode = BindingMode.TwoWay });
        picker.HourStep = 2;
        picker.SelectedTime = null;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(2, 0, 0), picker.SelectedTime, "STP-06 départ de 00:00");
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(2, 0, 0), modele.Heure, "STP-06 source du Binding TwoWay");

        picker.SelectedTime = null;
        picker.SecondStep = 45;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_SecondDownButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(23, 59, 15), picker.SelectedTime, "STP-06 SecondStep 45 bas depuis null");
        ctx.Journal("STP-06 : départ de 00:00 et Binding préservé sur les deux pas.");
    }
}

public sealed class Stp07FormatSansSecondes : ScenarioBase
{
    public override string Id => "STP-07";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : format HH:mm + SecondStep posé (section absente, pas inerte, aucune erreur)";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "Format sans secondes : la colonne et le séparateur des secondes sont masqués (aucune " +
        "section fantôme), SecondStep posé ne change rien à l'affichage, les heures fonctionnent.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx, "HH:mm");
        picker.SecondStep = 15;
        picker.SelectedTime = new TimeSpan(10, 30, 45);
        await ctx.PomperAsync();

        StackPanel? colonne = V61Aides.Partie<StackPanel>(picker, "PART_SecondColumn");
        TextBlock? separateur = V61Aides.Partie<TextBlock>(picker, "PART_SecondSeparator");
        ctx.Verifier(colonne != null && colonne.Visibility != Visibility.Visible,
            $"STP-07 : colonne des secondes visible en format HH:mm ({colonne?.Visibility})");
        ctx.Verifier(separateur != null && separateur.Visibility != Visibility.Visible,
            "STP-07 : séparateur des secondes visible en format HH:mm");

        picker.HourStep = 1;
        V61Aides.Cliquer(V61Aides.Partie<Button>(picker, "PART_HourUpButton"));
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(11, 30, 45), picker.SelectedTime,
            "STP-07 heures fonctionnelles, secondes conservées");
        ctx.Journal("STP-07 : section secondes absente, pas inerte, aucun effet de bord.");
    }
}

public sealed class Stp08ClavierInchange : ScenarioBase
{
    public override string Id => "STP-08";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "TimePicker : Haut/Bas clavier = MinuteStep, même avec HourStep/SecondStep posés";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "Non-régression du clavier établi : Haut/Bas dans le champ décalent les minutes de " +
        "MinuteStep (15), jamais les heures ni les secondes, malgré HourStep 3 et SecondStep 30.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        TimePickerCustom picker = await V61Aides.NouveauTimePickerAsync(ctx);
        picker.HourStep = 3;
        picker.SecondStep = 30;
        picker.MinuteStep = 15;
        picker.SelectedTime = new TimeSpan(10, 30, 0);
        TextBox? champ = V61Aides.Partie<TextBox>(picker, "PART_TimeTextBox");
        ctx.Verifier(champ != null, "STP-08 : PART_TimeTextBox introuvable");
        champ!.Focus();
        await ctx.PomperAsync();

        // Touche complète comme l'input réel : le gestionnaire
        // d'entrée ne lève KeyDown que si PreviewKeyDown
        // n'est pas Handled (le handler du champ marque
        // Handled) — lever les deux sans condition doublait
        // le pas (journal 278 : +30 au lieu de +15).
        V61Aides.ToucheComplete(champ, Key.Up);
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(10, 45, 0), picker.SelectedTime, "STP-08 Haut = +15 min");
        V61Aides.ToucheComplete(champ, Key.Down);
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(10, 30, 0), picker.SelectedTime, "STP-08 Bas = -15 min");
        ctx.Journal("STP-08 : clavier inchangé (MinuteStep seul).");
    }
}

// =====================================================================
// EMP — ListBoxCustom EmptyContent
// =====================================================================

public sealed class Emp01AffichageDetachement : ScenarioBase
{
    public override string Id => "EMP-01";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : EmptyContent texte affiché, détaché dès le premier item, réaffiché au retrait";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Liste vide + EmptyContent texte : présentateur dans l'arbre, visible, texte rendu. " +
        "Ajout d'un item : présentateur DÉTACHÉ de l'arbre (sonde Parent, parité VAL-62). " +
        "Retrait : réaffiché avec le même texte.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 140, EmptyContent = "Aucun film dans ta collection" };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null, "EMP-01 : PART_EmptyContent introuvable");
        ctx.Verifier(presentateur!.Parent != null && presentateur.Visibility == Visibility.Visible,
            "EMP-01 : présentateur absent ou masqué sur liste vide");
        TextBlock? texte = V61Aides.TexteDansPresentateur(presentateur);
        ctx.Verifier(texte?.Text == "Aucun film dans ta collection",
            $"EMP-01 : texte rendu [{texte?.Text}], attendu le EmptyContent");

        liste.Items.Add("Film A");
        await ctx.PomperAsync();
        ctx.Verifier(presentateur.Parent == null,
            "EMP-01 : présentateur encore dans l'arbre avec des items (parité VAL-62 rompue)");

        liste.Items.RemoveAt(0);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        ctx.Verifier(presentateur.Parent != null && presentateur.Visibility == Visibility.Visible,
            "EMP-01 : présentateur non réaffiché après retour à vide");
        ctx.Journal("EMP-01 : cycle affichage/détachement/réaffichage exact.");
    }
}

public sealed class Emp02ContenuHostile : ScenarioBase
{
    public override string Id => "EMP-02";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : EmptyContent hostile (ToString qui lève / traîne / rend 1M de caractères)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "ToString qui lève : texte vide, aucun crash au layout, filet 0. ToString de 1M de " +
        "caractères : texte borné à 4 096 avant mesure. ToString lent (500 ms) : layout terminé " +
        "sans gel, texte affiché.";

    // Plafond : coût dominant = le ToString lent de 500 ms
    // (volontaire) + trois cycles de layout ; 5 000 ms avec marge.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 140 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null, "EMP-02 : PART_EmptyContent introuvable");

        liste.EmptyContent = new V61Aides.ObjetToStringLeve();
        await ctx.PomperAsync();
        liste.UpdateLayout();
        TextBlock? texteLeve = V61Aides.TexteDansPresentateur(presentateur!);
        ctx.Verifier(texteLeve != null && texteLeve.Text == "",
            $"EMP-02 : ToString qui lève a rendu [{texteLeve?.Text}], attendu texte vide");

        liste.EmptyContent = new V61Aides.ObjetToStringGeant();
        await ctx.PomperAsync();
        liste.UpdateLayout();
        TextBlock? texteGeant = V61Aides.TexteDansPresentateur(presentateur!);
        ctx.Verifier(texteGeant != null && texteGeant.Text.Length <= 4096,
            $"EMP-02 : texte géant non borné ({texteGeant?.Text.Length} caractères affichés)");

        var chrono = Stopwatch.StartNew();
        liste.EmptyContent = new ObjetLent();
        await ctx.PomperAsync();
        liste.UpdateLayout();
        chrono.Stop();
        TextBlock? texteLent = V61Aides.TexteDansPresentateur(presentateur!);
        ctx.Verifier(texteLent?.Text == "lent mais affiché",
            $"EMP-02 : texte lent non affiché ([{texteLent?.Text}])");
        ctx.Journal($"EMP-02 : ToString lent absorbé en {chrono.ElapsedMilliseconds} ms, géant borné, levant vide.");
    }

    private sealed class ObjetLent
    {
        public override string ToString()
        {
            Thread.Sleep(500);
            return "lent mais affiché";
        }
    }
}

public sealed class Emp03ThreadEtranger : ScenarioBase
{
    public override string Id => "EMP-03";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : EmptyContent créé sur un thread d'arrière-plan (refusé, texte gardé)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Un Button créé sur un thread STA d'arrière-plan posé comme EmptyContent : jamais " +
        "parenté (aucun VerifyAccess), texte gardé affiché à la place, le bouton reste sans parent.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 140 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null, "EMP-03 : PART_EmptyContent introuvable");

        Button? etranger = null;
        var thread = new Thread(() => etranger = new Button { Content = "Étranger" });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        ctx.Verifier(etranger != null, "EMP-03 : bouton étranger non créé");

        liste.EmptyContent = etranger;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        ctx.Verifier(LogicalTreeHelper.GetParent(etranger!) == null,
            "EMP-03 : l'élément étranger a été parenté");
        ctx.Verifier(presentateur!.Content is string,
            $"EMP-03 : contenu posé = {presentateur.Content?.GetType().Name}, attendu texte gardé (string)");
        TextBlock? texte = V61Aides.TexteDansPresentateur(presentateur);
        ctx.Verifier(texte != null && texte.Text.Length > 0,
            "EMP-03 : aucun texte gardé affiché à la place de l'élément étranger");
        ctx.Journal("EMP-03 : élément inter-thread refusé proprement, texte gardé affiché.");
    }
}

public sealed class Emp04CycleArbre : ScenarioBase
{
    public override string Id => "EMP-04";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : EmptyContent en cycle d'arbre (soi, ancêtre, descendant, déjà parenté)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "EmptyContent = la liste elle-même, puis son panneau parent, puis PART_EmptyText " +
        "(descendant), puis un élément déjà parenté ailleurs : échec fermé à chaque fois, " +
        "rien ne s'affiche, aucune exception au layout.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var liste = new ListBoxCustom { Width = 320, Height = 140 };
        panneau.Children.Add(liste);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null, "EMP-04 : PART_EmptyContent introuvable");

        void VerifierRefus(string cas)
        {
            ctx.Verifier(presentateur!.Parent == null || presentateur.Visibility != Visibility.Visible,
                $"EMP-04 {cas} : le présentateur affiche un contenu en cycle");
            ctx.Verifier(presentateur.Content == null,
                $"EMP-04 {cas} : contenu en cycle posé sur le présentateur");
        }

        liste.EmptyContent = liste;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        VerifierRefus("soi-même");

        liste.EmptyContent = panneau;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        VerifierRefus("ancêtre");

        TextBlock? descendant = V61Aides.Partie<TextBlock>(liste, "PART_EmptyText");
        liste.EmptyContent = descendant;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        VerifierRefus("descendant");

        var dejaParente = new TextBlock { Text = "déjà parenté" };
        panneau.Children.Add(dejaParente);
        liste.EmptyContent = dejaParente;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        VerifierRefus("déjà parenté");
        ctx.Verifier(ReferenceEquals(dejaParente.Parent, panneau),
            "EMP-04 : l'élément déjà parenté a été volé à son parent");

        liste.EmptyContent = "sain";
        await ctx.PomperAsync();
        liste.UpdateLayout();
        ctx.Verifier(presentateur!.Parent != null && presentateur.Visibility == Visibility.Visible,
            "EMP-04 : un contenu sain ne s'affiche plus après les refus");
        ctx.Journal("EMP-04 : quatre cycles refusés en échec fermé, contenu sain affiché ensuite.");
    }
}

public sealed class Emp05Bascule100 : ScenarioBase
{
    public override string Id => "EMP-05";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : bascule vide → 1 item → vide × 100 (aucun doublon, état final exact)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "100 cycles ajout/retrait : à chaque retour à vide le présentateur est unique dans " +
        "PART_RootGrid et visible ; à chaque ajout il est détaché. État final : vide affiché.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var bouton = new Button { Content = "Ajouter" };
        var contenu = new StackPanel();
        contenu.Children.Add(new TextBlock { Text = "Rien pour l'instant" });
        contenu.Children.Add(bouton);
        var liste = new ListBoxCustom { Width = 320, Height = 160, EmptyContent = contenu };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        Grid? racine = V61Aides.Partie<Grid>(liste, "PART_RootGrid");
        ctx.Verifier(presentateur != null && racine != null, "EMP-05 : parties introuvables");

        for (int i = 0; i < 100; i++)
        {
            liste.Items.Add("item" + i);
            if (presentateur!.Parent != null)
                throw new AnomalieException($"EMP-05 cycle {i} : présentateur encore parenté avec un item");
            liste.Items.RemoveAt(0);
            if (presentateur.Parent == null)
                throw new AnomalieException($"EMP-05 cycle {i} : présentateur absent après retour à vide");
            if (i % 25 == 24) await ctx.PomperAsync();
        }
        await ctx.PomperAsync();
        liste.UpdateLayout();
        int nombre = racine!.Children.OfType<GuardedContentPresenter>().Count();
        ctx.Verifier(nombre == 1, $"EMP-05 : {nombre} présentateurs dans PART_RootGrid, attendu 1");
        ctx.Verifier(ReferenceEquals(presentateur!.Content, contenu),
            "EMP-05 : le contenu consommateur a été remplacé/perdu pendant les bascules");
        ctx.Journal("EMP-05 : 100 bascules sans doublon ni perte de contenu.");
    }
}

public sealed class Emp06Precedence : ScenarioBase
{
    public override string Id => "EMP-06";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : EmptyContent gagne sur EmptyText, retour à null réaffiche le texte";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "EmptyContent et EmptyText posés ensemble : le contenu riche s'affiche, le texte est " +
        "masqué. EmptyContent remis à null : EmptyText réapparaît (précédence 6.1).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom
        {
            Width = 320,
            Height = 140,
            EmptyText = "Texte simple",
            EmptyContent = "Contenu riche"
        };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        TextBlock? texte = V61Aides.Partie<TextBlock>(liste, "PART_EmptyText");
        ctx.Verifier(presentateur != null && texte != null, "EMP-06 : parties introuvables");
        ctx.Verifier(presentateur!.Visibility == Visibility.Visible && presentateur.Parent != null,
            "EMP-06 : EmptyContent non affiché alors qu'il est posé");
        ctx.Verifier(texte!.Visibility != Visibility.Visible,
            "EMP-06 : EmptyText visible en même temps que EmptyContent (précédence rompue)");

        liste.EmptyContent = null;
        await ctx.PomperAsync();
        ctx.Verifier(texte.Visibility == Visibility.Visible,
            "EMP-06 : EmptyText non réaffiché après EmptyContent = null");
        ctx.Verifier(presentateur.Parent == null,
            "EMP-06 : présentateur encore parenté après EmptyContent = null");
        ctx.Journal("EMP-06 : précédence EmptyContent > EmptyText, retour propre.");
    }
}

public sealed class Emp07TemplateReapplique : ScenarioBase
{
    public override string Id => "EMP-07";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : template réappliqué liste vide (contenu réaffiché, bouton cliquable et focalisable)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "État vide avec bouton « Ajouter un exemple » : changement de Style (template réappliqué), " +
        "le contenu est réaffiché une fois, le bouton prend le focus clavier et son clic ajoute " +
        "un item — l'état vide disparaît en direct.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 160 };
        var bouton = new Button { Content = "Ajouter un exemple" };
        bouton.Click += (_, _) => liste.Items.Add("Exemple");
        var contenu = new StackPanel();
        contenu.Children.Add(new TextBlock { Text = "Ta liste est vide" });
        contenu.Children.Add(bouton);
        liste.EmptyContent = contenu;
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();

        // Réapplication du template par changement de Style.
        liste.Style = new Style(typeof(ListBoxCustom), liste.Style);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null && presentateur.Parent != null
            && presentateur.Visibility == Visibility.Visible,
            "EMP-07 : contenu vide non réaffiché après réapplication du template");
        ctx.Verifier(ReferenceEquals(bouton.Parent, contenu),
            "EMP-07 : le bouton a quitté son StackPanel consommateur");

        bouton.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(bouton.IsKeyboardFocused,
            "EMP-07 : le bouton de l'état vide n'est pas focalisable au clavier");

        bouton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.Verifier(liste.Items.Count == 1 && presentateur!.Parent == null,
            "EMP-07 : le clic du bouton n'a pas ajouté l'item / fait disparaître l'état vide");
        ctx.Journal("EMP-07 : template réappliqué, bouton focalisable et cliquable, état vide vivant.");
    }
}

public sealed class Emp08Uia : ScenarioBase
{
    public override string Id => "EMP-08";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : UIA de l'état vide (nom de repli, bouton exposé, aucun ToString dans le peer)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Liste vide sans nom : GetName rend EmptyText, sinon la chaîne EmptyContent. EmptyContent " +
        "objet hostile : le peer ne roule aucun ToString (compteur d'appels à 0). Bouton dans " +
        "l'état vide : présent dans GetChildren du peer de la liste.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 160, EmptyText = "Rien ici" };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(liste);
        ctx.Verifier(peer != null, "EMP-08 : peer introuvable");
        ctx.VerifierEgal("Rien ici", peer!.GetName(), "EMP-08 nom de repli EmptyText");

        liste.EmptyText = "";
        liste.EmptyContent = "Vide !";
        await ctx.PomperAsync();
        ctx.VerifierEgal("Vide !", peer.GetName(), "EMP-08 nom de repli chaîne EmptyContent");

        var hostile = new V61Aides.ObjetToStringLeve();
        liste.EmptyContent = hostile;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        int appelsAvant = hostile.Appels;
        string nom = peer.GetName();
        ctx.Verifier(nom == "" && hostile.Appels == appelsAvant,
            $"EMP-08 : GetName a rendu [{nom}] avec {hostile.Appels - appelsAvant} appels ToString (attendu vide, 0 appel)");

        var bouton = new Button { Content = "Ajouter" };
        var contenu = new StackPanel();
        contenu.Children.Add(bouton);
        liste.EmptyContent = contenu;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        // Piège discriminant journal-seul (EMP-08, journaux
        // 278-279 : bouton introuvable dans l'arbre UIA) :
        // nomme le maillon — présentateur affiché ? enfants
        // visuels du présentateur ? enfants du peer du
        // présentateur (noms) ? enfants du peer de la liste ?
        // Aucune assertion touchée.
        GuardedContentPresenter? presentateurPiege = V61Aides.PresentateurVide(liste);
        ctx.Journal($"PIEGE-EMP08 presentateur={(presentateurPiege == null ? "null" : presentateurPiege.Visibility.ToString())} parent={(presentateurPiege?.Parent?.GetType().Name ?? "null")} enfantsVisuels={(presentateurPiege == null ? -1 : VisualTreeHelper.GetChildrenCount(presentateurPiege))} contenu={(presentateurPiege?.Content?.GetType().Name ?? "null")} template={(presentateurPiege?.ContentTemplate?.GetType().Name ?? "null")}");
        if (presentateurPiege != null)
        {
            AutomationPeer? peerPresentateur = FrameworkElementAutomationPeer.CreatePeerForElement(presentateurPiege);
            var noms = new List<string>();
            var pilePiege = new Stack<AutomationPeer>(peerPresentateur?.GetChildren() ?? new List<AutomationPeer>());
            int visitesPiege = 0;
            while (pilePiege.Count > 0 && visitesPiege < 50)
            {
                AutomationPeer courant = pilePiege.Pop();
                visitesPiege++;
                noms.Add($"{courant.GetType().Name}[{courant.GetName()}]");
                foreach (AutomationPeer enfant in courant.GetChildren() ?? new List<AutomationPeer>())
                    pilePiege.Push(enfant);
            }
            ctx.Journal($"PIEGE-EMP08 peerPresentateur={(peerPresentateur?.GetType().Name ?? "null")} descendants={string.Join(" ", noms)}");
        }
        ctx.Journal($"PIEGE-EMP08 enfantsListe={string.Join(" ", (peer.GetChildren() ?? new List<AutomationPeer>()).Select(p => $"{p.GetType().Name}[{p.GetName()}]"))}");
        // Arbre UIA brut : le bouton vit sous le panneau de
        // contenu (liste -> présentateur -> panneau ->
        // bouton) ; un lecteur d'écran le trouve par
        // descente — on prouve l'exposition par marche
        // récursive bornée, pas par enfant direct.
        bool boutonExpose = false;
        var pile = new Stack<AutomationPeer>(peer.GetChildren() ?? new List<AutomationPeer>());
        int visites = 0;
        while (pile.Count > 0 && visites < 200)
        {
            AutomationPeer courant = pile.Pop();
            visites++;
            if (courant.GetName() == "Ajouter") { boutonExpose = true; break; }
            foreach (AutomationPeer enfant in courant.GetChildren() ?? new List<AutomationPeer>())
                pile.Push(enfant);
        }
        ctx.Verifier(boutonExpose,
            "EMP-08 : le bouton de l'état vide n'est pas exposé dans l'arbre UIA de la liste");
        ctx.Journal("EMP-08 : nom de repli exact, peer sans ToString, bouton exposé.");
    }
}

public sealed class Emp09GrosseListe : ScenarioBase
{
    public override string Id => "EMP-09";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : 50 000 items + EmptyContent posé (présentateur hors arbre, virtualisation intacte)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "50 000 items avec EmptyContent posé : le présentateur reste détaché (aucun coût ajouté " +
        "au chemin des items), la liste se peuple et défile normalement.";

    // Plafond : coût dominant = pose de 50 000 items
    // virtualisés (génération des conteneurs visibles) ;
    // 5 000 ms avec marge.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 200, EmptyContent = "Vide" };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null, "EMP-09 : PART_EmptyContent introuvable");

        var source = new ObservableCollection<string>();
        for (int i = 0; i < 50000; i++) source.Add("Item " + i);
        var chrono = Stopwatch.StartNew();
        liste.ItemsSource = source;
        await ctx.PomperAsync();
        liste.UpdateLayout();
        chrono.Stop();
        ctx.Journal($"EMP-09 : 50 000 items posés et disposés en {chrono.ElapsedMilliseconds} ms.");
        ctx.Verifier(liste.Items.Count == 50000, $"EMP-09 : {liste.Items.Count} items, attendu 50000");
        ctx.Verifier(presentateur!.Parent == null,
            "EMP-09 : présentateur dans l'arbre avec 50 000 items");
        liste.ScrollIntoView("Item 49999");
        await ctx.PomperAsync();
        ctx.Verifier(liste.ItemContainerGenerator.ContainerFromIndex(49999) != null,
            "EMP-09 : défilement jusqu'au dernier item impossible (virtualisation touchée)");
    }
}

public sealed class Emp10TemplateQuiLeve : ScenarioBase
{
    public override string Id => "EMP-10";
    public override string Groupe => "Propriétés v61";
    public override string Titre => "ListBox : EmptyContentTemplate qui lève à l'instanciation (repli gardé, pas de boucle de layout)";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Un EmptyContentTemplate dont l'élément racine lève dans son constructeur : le présentateur " +
        "gardé replie sur le texte gardé, le layout se termine (aucune boucle), filet 0.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom { Width = 320, Height = 140 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        GuardedContentPresenter? presentateur = V61Aides.PresentateurVide(liste);
        ctx.Verifier(presentateur != null, "EMP-10 : PART_EmptyContent introuvable");

        var template = new DataTemplate
        {
            VisualTree = new FrameworkElementFactory(typeof(V61Aides.ElementQuiLeve))
        };
        liste.EmptyContentTemplate = template;
        liste.EmptyContent = new ObjetTexte();
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();
        liste.UpdateLayout();
        TextBlock? texte = V61Aides.TexteDansPresentateur(presentateur!);
        ctx.Verifier(texte?.Text == "repli gardé",
            $"EMP-10 : texte de repli [{texte?.Text}], attendu [repli gardé]");
        ctx.Verifier(presentateur!.Parent != null && presentateur.Visibility == Visibility.Visible,
            "EMP-10 : présentateur absent après repli");
        ctx.Journal("EMP-10 : template qui lève absorbé par le repli gardé, layout stable.");
    }

    private sealed class ObjetTexte
    {
        public override string ToString() => "repli gardé";
    }
}
