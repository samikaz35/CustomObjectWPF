using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using StressTest.Models;
using StressTest.Services;

namespace StressTest.ViewModels;

/// <summary>
/// ViewModel du harnais de stress : registre de scénarios groupés et
/// filtrés, exécution un par un ou en rafale (via ScenarioRunner),
/// journal horodaté (JournalService, miroir écran ici), statut et
/// progression, mode automatique CI. La vue ne fait que binder ces
/// propriétés et commandes ; le code-behind ne garde que ce qui est
/// propre à l'affichage (zone de test, défilements).
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly JournalService _journal;
    private readonly DialogueService _dialogue;
    private readonly ScenarioRunner _runner;
    private readonly CollectionViewSource _vue = new();
    private readonly Dispatcher _dispatcher;

    private string _groupeSelectionne = "Tous les groupes";
    private string _texteRecherche = "";
    private ScenarioBase? _scenarioSelectionne;
    private string _texteScenarioActuel = "Zone de test — choisis un scénario puis « Lancer le sélectionné »";
    private string _texteStatut = "Prêt.";
    private string _titreFenetre = "StressTest — CustomObjectWPF poussé à bout";
    private readonly DispatcherTimer _minuterieTitre = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly Stopwatch _chronoScenario = new();
    private readonly Stopwatch _chronoRun = new();
    private string _progressionScenario = "";
    private int _faitsRun;
    private int _totalRun;
    private double _progressionValeur;
    private double _progressionMaximum = 100;
    private bool _inclureDangereux;
    private bool _executionEnCours;
    private string _journalTexte = "";
    private bool _rafraichissementVuePlanifie;

    // Section « À regarder » (ARegarder/ZonesTouchees) : historique
    // local des derniers verdicts + composition pas-OK/zones/signes.
    // En mode automatique, l'historique n'est ni lu ni écrit.
    private IReadOnlyDictionary<string, ARegarder.EntreeHistorique> _historique =
        new Dictionary<string, ARegarder.EntreeHistorique>();
    private IReadOnlyList<ARegarder.Entree> _aRegarder = Array.Empty<ARegarder.Entree>();
    private HashSet<string> _idsARegarder = new();

    public MainViewModel(JournalService journal, DialogueService dialogue)
    {
        _journal = journal;
        _dialogue = dialogue;
        _dispatcher = Application.Current.Dispatcher;
        _runner = new ScenarioRunner(journal);

        LancerUnCommand = new AsyncRelayCommand(LancerUnAsync, () => !ExecutionEnCours);
        ToutLancerCommand = new AsyncRelayCommand(ToutLancerAsync, () => !ExecutionEnCours);
        ArreterCommand = new RelayCommand(() => _runner.Arreter(), () => ExecutionEnCours);
        CopierJournalCommand = new RelayCommand(CopierJournal);
        EnregistrerJournalCommand = new RelayCommand(EnregistrerJournal);
        EffacerJournalCommand = new RelayCommand(EffacerJournal);
        OuvrirDossierJournalCommand = new RelayCommand(OuvrirDossierJournal, () => JournalFichierDisponible);

        _vue.Source = RegistreScenarios.Tous;
        _vue.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ScenarioBase.Groupe)));
        _vue.Filter += FiltrerScenario;

        // Pseudo-groupe « À regarder » en 2e position : cas spécial
        // du filtre, aucun nouveau chemin d'exécution, XAML inchangé.
        var groupes = new List<string> { "Tous les groupes", ARegarder.NomGroupe };
        groupes.AddRange(RegistreScenarios.Tous.Select(s => s.Groupe).Distinct().OrderBy(g => g));
        Groupes = groupes;

        foreach (var s in RegistreScenarios.Tous)
            s.EtatChange += PlanifierRafraichissementVue;

        _runner.ScenarioDemarre += SurScenarioDemarre;
        _runner.Progression += SurProgression;
        _runner.ProgressionScenario += SurProgressionScenario;
        _runner.ExecutionTerminee += bilan =>
        {
            TexteStatut = $"Terminé — {bilan}";
            _minuterieTitre.Stop();
            TitreFenetre = $"StressTest — terminé ({_chronoRun.Elapsed:mm\\:ss}) — {bilan}";
        };
        _minuterieTitre.Tick += (_, _) => RafraichirTitre();

        _journal.LigneAjoutee += SurLigneJournal;

        // Les filets globaux (Dispatcher, AppDomain, tâches) sont branchés
        // dans App, avant la création de la fenêtre ; ici on affiche
        // seulement où vit le fichier journal durable.
        TexteCheminJournal = _journal.Chemin != null
            ? $"Fichier journal : {_journal.Chemin}"
            : "Fichier journal : indisponible (écriture impossible) — journal à l'écran seulement.";
        CheminJournal = _journal.Chemin;
        JournalFichierDisponible = _journal.Chemin != null;

        _journal.Journaliser($"StressTest prêt : {RegistreScenarios.Tous.Count} scénario(s) au registre.");
        // Rejets du registre (type refusé par le chargeur,
        // constructeur cassé) : journalisés et comptés ici, et
        // matérialisés en scénarios REG-xx classés Anomalie au
        // run — le harnais démarre malgré le trou (2026-12-06).
        foreach (string rejet in RegistreScenarios.RejetsChargement)
            _journal.Journaliser($"⚠ Registre : {rejet}");
        if (RegistreScenarios.RejetsChargement.Count > 0)
            _journal.Journaliser($"⚠ Registre : {RegistreScenarios.RejetsChargement.Count} type(s) rejeté(s) au chargement — voir les scénarios REG-xx (Anomalie au run).");
        _journal.Journaliser(_journal.Chemin != null
            ? $"Journal fichier : {_journal.Chemin} — écrit ligne par ligne, il survit aux plantages."
            : "Journal fichier indisponible : seul le journal à l'écran est conservé.");
        _journal.Journaliser("Les scénarios « dangereux » peuvent geler l'interface quelques secondes (c'est le constat cherché).");
        ChargerHistoriqueEtComposer();
    }

    // ----- Registre et filtre -----

    /// <summary>Vue groupée et filtrée des scénarios (source de la liste).</summary>
    public ICollectionView VueScenarios => _vue.View;

    /// <summary>Groupes offerts par le filtre (« Tous les groupes » + groupes du registre).</summary>
    public IReadOnlyList<string> Groupes { get; }

    public string GroupeSelectionne
    {
        get => _groupeSelectionne;
        set
        {
            if (SetProperty(ref _groupeSelectionne, value))
                _vue.View.Refresh();
        }
    }

    public string TexteRecherche
    {
        get => _texteRecherche;
        set
        {
            if (SetProperty(ref _texteRecherche, value))
                _vue.View.Refresh();
        }
    }

    public ScenarioBase? ScenarioSelectionne
    {
        get => _scenarioSelectionne;
        set
        {
            if (SetProperty(ref _scenarioSelectionne, value) && value != null)
            {
                TexteScenarioActuel = $"{value.Id} — {value.Titre}  [{value.Controle}]"
                    + (value.Dangereux ? "  ⚠ DANGEREUX" : "")
                    + (value.Description.Length > 0 ? $"\n{value.Description}" : "");
            }
        }
    }

    private void FiltrerScenario(object sender, FilterEventArgs e)
    {
        if (e.Item is not ScenarioBase s) { e.Accepted = false; return; }
        if (_groupeSelectionne == ARegarder.NomGroupe)
        {
            if (!_idsARegarder.Contains(s.Id)) { e.Accepted = false; return; }
        }
        else if (_groupeSelectionne != "Tous les groupes" && s.Groupe != _groupeSelectionne) { e.Accepted = false; return; }
        string texte = _texteRecherche.Trim();
        if (texte.Length == 0) { e.Accepted = true; return; }
        e.Accepted = s.Id.Contains(texte, StringComparison.OrdinalIgnoreCase)
            || s.Titre.Contains(texte, StringComparison.OrdinalIgnoreCase)
            || s.Controle.Contains(texte, StringComparison.OrdinalIgnoreCase);
    }

    // ----- État d'affichage -----

    public string TexteScenarioActuel
    {
        get => _texteScenarioActuel;
        private set => SetProperty(ref _texteScenarioActuel, value);
    }

    public string TexteStatut
    {
        get => _texteStatut;
        private set => SetProperty(ref _texteStatut, value);
    }

    /// <summary>
    /// Titre de la fenêtre : pendant un run, il montre l'avancement
    /// (faits/total, scénario en cours, temps écoulé, progression du
    /// scénario) pour qu'un long scénario ne ressemble pas à un gel
    /// (demande de Samuel, 2026-12-04).
    /// </summary>
    public string TitreFenetre
    {
        get => _titreFenetre;
        private set => SetProperty(ref _titreFenetre, value);
    }

    public double ProgressionValeur
    {
        get => _progressionValeur;
        private set => SetProperty(ref _progressionValeur, value);
    }

    public double ProgressionMaximum
    {
        get => _progressionMaximum;
        private set => SetProperty(ref _progressionMaximum, value);
    }

    public bool InclureDangereux
    {
        get => _inclureDangereux;
        set => SetProperty(ref _inclureDangereux, value);
    }

    public bool ExecutionEnCours
    {
        get => _executionEnCours;
        private set
        {
            if (SetProperty(ref _executionEnCours, value))
            {
                LancerUnCommand.LeverCanExecuteChange();
                ToutLancerCommand.LeverCanExecuteChange();
                ArreterCommand.LeverCanExecuteChange();
            }
        }
    }

    /// <summary>Texte du journal à l'écran (miroir du JournalService).</summary>
    public string JournalTexte
    {
        get => _journalTexte;
        private set => SetProperty(ref _journalTexte, value);
    }

    /// <summary>Ligne « Fichier journal : … » sous les boutons du journal.</summary>
    public string TexteCheminJournal { get; }

    /// <summary>Chemin du fichier journal (infobulle ; null si indisponible).</summary>
    public string? CheminJournal { get; }

    /// <summary>Vrai si le fichier journal existe (bouton « Ouvrir le dossier »).</summary>
    public bool JournalFichierDisponible { get; }

    /// <summary>La vue défile la liste jusqu'au scénario demandé (affichage seulement).</summary>
    public event Action<ScenarioBase>? DemandeDefilementScenario;

    /// <summary>
    /// Reçoit la zone visuelle des scénarios (la vue l'appelle une
    /// fois, après InitializeComponent) et la transmet au runner.
    /// </summary>
    private System.Windows.Controls.Grid? _zoneTest;

    public void AttacherZone(System.Windows.Controls.Grid zone)
    {
        _zoneTest = zone;
        _runner.AttacherZone(zone);
    }

    // Étalonnage machine au démarrage (demande de Samuel,
    // 2026-12-06) : mesuré une fois à l'ouverture, le
    // facteur échelonne seuils Lent et timeouts de coût
    // de toute la session (relances individuelles
    // comprises). Affiché dans le titre et le statut.
    public async Task LancerEtalonnageAsync()
    {
        if (_zoneTest == null) return;
        TexteStatut = "Étalonnage machine en cours…";
        await EtalonnageMachine.MesurerAsync(_zoneTest, _journal.Journaliser);
        TexteStatut = $"Facteur machine : {EtalonnageMachine.Facteur:0.00}× (diagnostic) — plafonds Lent absolus pour la session.";
        TitreFenetre = $"StressTest — facteur machine {EtalonnageMachine.Facteur:0.00}×";
    }

    // ----- Commandes -----

    public AsyncRelayCommand LancerUnCommand { get; }
    public AsyncRelayCommand ToutLancerCommand { get; }
    public RelayCommand ArreterCommand { get; }
    public RelayCommand CopierJournalCommand { get; }
    public RelayCommand EnregistrerJournalCommand { get; }
    public RelayCommand EffacerJournalCommand { get; }
    public RelayCommand OuvrirDossierJournalCommand { get; }

    private async Task LancerUnAsync()
    {
        if (ExecutionEnCours) return;
        if (ScenarioSelectionne is not ScenarioBase s)
        {
            _journal.Journaliser("Aucun scénario sélectionné.");
            return;
        }
        if (s.Dangereux && !_dialogue.ConfirmerDangereux(new[] { s })) return;
        await ExecuterListeAsync(new[] { s }, mode: "partiel");
    }

    private async Task ToutLancerAsync()
    {
        if (ExecutionEnCours) return;
        var liste = _vue.View.Cast<ScenarioBase>().ToList();
        // Mode capturé au départ, liste figée : le verdict
        // essentiels juge cette liste même si la section se
        // recompose après la fusion de fin de run.
        bool aRegarder = _groupeSelectionne == ARegarder.NomGroupe;
        var listeFigee = aRegarder ? liste.ToList() : null;
        string mode = !aRegarder && liste.Count == RegistreScenarios.Tous.Count
            ? "complet" : "partiel";
        var dangereux = liste.Where(s => s.Dangereux).ToList();
        if (!InclureDangereux)
        {
            foreach (var d in dangereux)
            {
                d.Statut = StatutScenario.Ignore;
                d.Detail = "Dangereux non inclus (case décochée)";
                d.Notifier();
            }
            liste = liste.Where(s => !s.Dangereux).ToList();
        }
        else if (dangereux.Count > 0 && !_dialogue.ConfirmerDangereux(dangereux))
        {
            return;
        }
        await ExecuterListeAsync(liste, mode, listeFigee);
    }

    private async Task ExecuterListeAsync(
        IReadOnlyList<ScenarioBase> liste, string mode = "partiel",
        IReadOnlyList<ScenarioBase>? listeFigeeEssentiels = null,
        bool interactif = true)
    {
        _runner.ModeARegarder = listeFigeeEssentiels != null;
        if (listeFigeeEssentiels != null)
        {
            _journal.Journaliser(ARegarder.LigneEnTete(_aRegarder, RegistreScenarios.Tous.Count));
            foreach (var entree in _aRegarder)
                _journal.Journaliser($"    {entree.Info.Id} : {string.Join(" · ", entree.Raisons)}");
        }
        // Statuts remis à NonExecute avant le run : un scénario non
        // atteint (arrêt) ne doit pas fusionner un verdict périmé
        // d'un run précédent de la même session.
        foreach (var s in liste)
        {
            s.Statut = StatutScenario.NonExecute;
            s.Detail = "";
            s.DureeMs = 0;
            s.Notifier();
        }
        ExecutionEnCours = true;
        ProgressionMaximum = Math.Max(1, liste.Count);
        ProgressionValeur = 0;
        _faitsRun = 0;
        _totalRun = liste.Count;
        _progressionScenario = "";
        _chronoRun.Restart();
        _minuterieTitre.Start();
        RafraichirTitre();
        try
        {
            await _runner.ExecuterListeAsync(liste);
        }
        finally
        {
            ExecutionEnCours = false;
            _runner.ModeARegarder = false;
            if (interactif)
                FusionnerEtSauvegarder(liste, mode);
            if (listeFigeeEssentiels != null)
            {
                var verdict = ARegarder.JugerEssentiels(listeFigeeEssentiels
                    .Select(s => (InfoDe(s), ARegarder.DepuisNom(s.Statut.ToString())))
                    .ToList());
                _journal.Journaliser($"=== {verdict.Message} ===");
                TexteStatut = verdict.Message;
            }
        }
    }

    // ----- Section « À regarder » : historique et composition -----

    private static ARegarder.InfoScenario InfoDe(ScenarioBase s) =>
        new(s.Id, s.Groupe, s.Controle, s.Dangereux, s.SeuilLentMs);

    private void RecomposerARegarder()
    {
        var (zones, invalides) = ARegarder.ParserZones(ZonesTouchees.Declarations);
        foreach (string invalide in invalides)
            _journal.Journaliser($"⚠ Zones touchées : déclaration invalide ignorée « {invalide} ».");
        _aRegarder = ARegarder.Composer(
            RegistreScenarios.Tous.Select(InfoDe).ToList(), _historique, zones);
        _idsARegarder = _aRegarder.Select(e => e.Info.Id).ToHashSet();
    }

    private void ChargerHistoriqueEtComposer()
    {
        if (App.ModeAuto)
        {
            // CI/shards : historique ni lu ni écrit, dénominateur
            // du registre inchangé ; la section n'est pas utilisée.
            RecomposerARegarder();
            _journal.Journaliser("Mode automatique : historique « À regarder » ni lu ni écrit.");
            return;
        }
        var ids = RegistreScenarios.Tous.Select(s => s.Id).ToHashSet();
        var (parse, chemin, erreur) = ARegarder.Charger(ids);
        _historique = parse.Entrees;
        _journal.Journaliser(erreur != null
            ? $"⚠ Historique « À regarder » illisible ({chemin}) : {erreur} — section composée sans historique."
            : $"Historique « À regarder » : {chemin} ({parse.Entrees.Count} verdict(s)"
                + (parse.EnTete.Length > 0 ? $", {parse.EnTete}" : "") + ").");
        int ignores = parse.LignesIgnorees + parse.IdsInconnus;
        if (ignores > 0 || parse.Doublons > 0)
            _journal.Journaliser($"⚠ Historique toléré : {parse.LignesIgnorees} ligne(s) ignorée(s) "
                + $"(dont {parse.StatutsInconnus} statut(s) inconnu(s)), {parse.IdsInconnus} ID inconnu(s), "
                + $"{parse.Doublons} doublon(s) (dernier gagne).");
        if (ZonesTouchees.EstPerimee(MarqueurPush.PushCourant))
            _journal.Journaliser($"⚠ Zones touchées périmées : déclaration pour le push "
                + $"{ZonesTouchees.PushVise}, push courant {MarqueurPush.PushCourant} — "
                + "section composée telle quelle, mettre ZonesTouchees à jour au prochain lot.");
        RecomposerARegarder();
        _journal.Journaliser(ARegarder.LigneEnTete(_aRegarder, RegistreScenarios.Tous.Count));
        _vue.View.Refresh();
    }

    // Fusion + sauvegarde après chaque run interactif (partiel ou
    // complet, arrêt inclus) ; jamais en mode automatique.
    private void FusionnerEtSauvegarder(IReadOnlyList<ScenarioBase> liste, string mode)
    {
        string date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture);
        _historique = ARegarder.Fusionner(_historique, liste.Select(s =>
            new ARegarder.EntreeHistorique(s.Id,
                ARegarder.DepuisNom(s.Statut.ToString()), s.DureeMs,
                MarqueurPush.PushCourant, date)));
        string contenu = ARegarder.SerialiserHistorique(_historique,
            RegistreScenarios.Tous.Select(s => s.Id).ToList(),
            MarqueurPush.PushCourant, date, mode, RegistreScenarios.Tous.Count);
        var (chemin, erreur) = ARegarder.Sauvegarder(contenu);
        _journal.Journaliser(chemin != null
            ? $"Historique « À regarder » sauvegardé (mode={mode}) : {chemin} ({_historique.Count} verdict(s))."
            : $"⚠ Historique « À regarder » non sauvegardé : {erreur}");
        RecomposerARegarder();
        _journal.Journaliser(ARegarder.LigneEnTete(_aRegarder, RegistreScenarios.Tous.Count));
        _vue.View.Refresh();
    }

    private void SurScenarioDemarre(ScenarioBase s)
    {
        ScenarioSelectionne = s;
        TexteScenarioActuel = $"{s.Id} — {s.Titre}  [{s.Controle}]";
        _progressionScenario = "";
        _chronoScenario.Restart();
        RafraichirTitre();
        DemandeDefilementScenario?.Invoke(s);
    }

    private void SurProgression(int faits, int total, ScenarioBase s)
    {
        RafraichirJournalEcran();
        ProgressionValeur = faits;
        _faitsRun = faits;
        _totalRun = total;
        TexteStatut = $"{faits}/{total} — {s.Id} : {s.StatutTexte}";
        RafraichirTitre();
    }

    private void SurProgressionScenario(ScenarioBase s, string message)
    {
        _progressionScenario = message;
        TexteStatut = $"{_faitsRun}/{_totalRun} — {s.Id} : {message}";
        RafraichirTitre();
    }

    // Titre vivant : faits/total · scénario · temps du scénario ·
    // progression signalée par le scénario. Rafraîchi par la
    // minuterie (500 ms) et à chaque événement du runner ; le
    // temps qui avance prouve que le harnais vit même quand le
    // scénario ne signale rien.
    private void RafraichirTitre()
    {
        if (!ExecutionEnCours) return;
        string id = ScenarioSelectionne?.Id ?? "…";
        string prog = _progressionScenario.Length > 0 ? $" · {_progressionScenario}" : "";
        TitreFenetre = $"StressTest — {_faitsRun}/{_totalRun} · {id} · {_chronoScenario.Elapsed:mm\\:ss}{prog} · ×{EtalonnageMachine.Facteur:0.00}";
    }

    // Rafraîchissement de la vue coalescé : une tempête
    // d'exceptions Dispatcher (gel L5F-04) levait EtatChange à
    // chaque exception et empilait des centaines de Refresh
    // (reconstruction de la vue groupée + layout de la liste)
    // qui nourrissaient la boucle de layout. Un seul Refresh
    // en file à la fois suffit : il relit l'état courant.
    private void PlanifierRafraichissementVue()
    {
        if (_rafraichissementVuePlanifie) return;
        _rafraichissementVuePlanifie = true;
        _dispatcher.BeginInvoke(() =>
        {
            _rafraichissementVuePlanifie = false;
            _vue.View.Refresh();
        });
    }

    // ----- Mode automatique -----

    /// <summary>
    /// Mode automatique (CI Windows, porte pré-push) : lance tout sans
    /// confirmation, écrit le journal dans le fichier demandé, puis
    /// ferme l'application avec un code de sortie : 0 si aucun constat
    /// (Crash/Gel/Anomalie), 1 sinon. Les « Lent » sont journalisés
    /// mais ne font pas échouer la porte (avertissement performance).
    /// </summary>
    public async Task LancerModeAutoSiDemandeAsync()
    {
        if (!App.ModeAuto || ExecutionEnCours) return;

        var liste = RegistreScenarios.Tous.ToList();

        // Exclusions explicites (décision Samuel 2026-12-07 :
        // HORM-11 mis de côté pendant l'itération shardée) :
        // --exclusions-fichier=chemin retire les IDs du run
        // et journalise chacun « MIS DE CÔTÉ » — jamais un
        // retrait silencieux. Le scénario reste au registre ;
        // le mode complet (porte finale) ne passe pas
        // l'argument et roule les 304. Un ID inconnu ou un
        // fichier illisible arrête le run en échec visible.
        var exclusions = new List<string>();
        // Exclusions par défaut en mode shardé (run 16) : le
        // workflow ne passait pas --exclusions-fichier, la
        // ligne MIS DE CÔTÉ n'était imprimée nulle part et la
        // fusion comptait 0 exclusion. En mode shardé sans
        // argument explicite, exclusions.txt à côté du
        // dossier des shards est lu s'il existe. Le mode
        // complet (sans --scenarios-fichier, porte finale)
        // ne lit aucun défaut : les 304 roulent.
        string? cheminExclusions = App.CheminExclusions;
        if (cheminExclusions == null && App.CheminScenarios != null)
        {
            string? dossierShards = Path.GetDirectoryName(App.CheminScenarios);
            string? dossierParent = dossierShards != null ? Path.GetDirectoryName(dossierShards) : null;
            if (dossierParent != null)
            {
                string candidat = Path.Combine(dossierParent, "exclusions.txt");
                if (File.Exists(candidat))
                {
                    cheminExclusions = candidat;
                    _journal.Journaliser($"Exclusions lues par défaut (mode shardé) : {candidat}.");
                }
            }
        }
        if (cheminExclusions != null)
        {
            try
            {
                exclusions = File.ReadAllLines(cheminExclusions)
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 0 && !l.StartsWith('#'))
                    .ToList();
            }
            catch (Exception ex)
            {
                _journal.Journaliser($"⛔ Fichier d'exclusions illisible ({cheminExclusions}) : {ex.GetType().Name} — {ex.Message}");
                _journal.Flush();
                Environment.Exit(1);
                return;
            }
            var idsRegistreEx = RegistreScenarios.Tous.Select(s => s.Id).ToHashSet();
            var inconnuesEx = exclusions.Where(id => !idsRegistreEx.Contains(id)).Distinct().ToList();
            if (inconnuesEx.Count > 0)
            {
                _journal.Journaliser($"⛔ Exclusions invalides : IDs inconnus [{string.Join(", ", inconnuesEx)}] — run arrêté.");
                _journal.Flush();
                Environment.Exit(1);
                return;
            }
            foreach (string idExclu in exclusions)
                _journal.Journaliser($"{idExclu} : MIS DE CÔTÉ (décision Samuel 2026-12-07, réintégration avant la porte finale)");
            liste = liste.Where(s => !exclusions.Contains(s.Id)).ToList();
        }

        // Shard CI (2026-12-07) : --scenarios-fichier=chemin
        // restreint le run au sous-ensemble du fichier (un ID par
        // ligne, # = commentaire), ordre du registre préservé.
        // Garde anti-affaiblissement : un ID inconnu, en double,
        // ou un fichier vide/illisible arrête le run en échec
        // visible — un scénario ne disparaît jamais en silence.
        // La complétude globale (union des shards = registre)
        // est vérifiée par fusionner-bilans.py côté workflow.
        if (App.CheminScenarios != null)
        {
            string[] idsDemandes;
            try
            {
                idsDemandes = File.ReadAllLines(App.CheminScenarios)
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 0 && !l.StartsWith('#'))
                    .ToArray();
            }
            catch (Exception ex)
            {
                _journal.Journaliser($"⛔ Fichier de shard illisible ({App.CheminScenarios}) : {ex.GetType().Name} — {ex.Message}");
                _journal.Flush();
                Environment.Exit(1);
                return; // inatteignable, satisfait le compilateur
            }
            var idsRegistre = RegistreScenarios.Tous.Select(s => s.Id).ToHashSet();
            var inconnus = idsDemandes.Where(id => !idsRegistre.Contains(id)).Distinct().ToList();
            var doublons = idsDemandes.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (idsDemandes.Length == 0 || inconnus.Count > 0 || doublons.Count > 0)
            {
                _journal.Journaliser($"⛔ Fichier de shard invalide ({App.CheminScenarios}) : {idsDemandes.Length} ID(s), inconnus [{string.Join(", ", inconnus)}], doublons [{string.Join(", ", doublons)}] — run arrêté, aucun scénario exécuté.");
                _journal.Flush();
                Environment.Exit(1);
                return;
            }
            var ensembleShard = idsDemandes.ToHashSet();
            liste = liste.Where(s => ensembleShard.Contains(s.Id)).ToList();
            _journal.Journaliser($"Mode automatique (shard) : {liste.Count} scénario(s) sur {RegistreScenarios.Tous.Count} au registre (fichier {App.CheminScenarios}).");
        }

        if (!App.InclureDangereux)
        {
            foreach (var d in liste.Where(s => s.Dangereux))
            {
                d.Statut = StatutScenario.Ignore;
                d.Detail = "Dangereux non inclus (mode auto sans --dangereux)";
                d.Notifier();
            }
            liste = liste.Where(s => !s.Dangereux).ToList();
        }

        _journal.Journaliser($"Mode automatique : {liste.Count} scénario(s), dangereux inclus : {App.InclureDangereux}.");
        bool echecHarnais = false;
        try
        {
            await ExecuterListeAsync(liste, mode: "auto", interactif: false);
        }
        catch (Exception ex)
        {
            echecHarnais = true;
            _journal.Journaliser($"💥 Échec du harnais en mode automatique : {ex.GetType().FullName} — {ex.Message}");
            _journal.Journaliser(ex.StackTrace ?? "(pas de pile)");
        }

        int constats = liste.Count(s => s.Statut is StatutScenario.Crash
            or StatutScenario.Gel or StatutScenario.Anomalie);
        int lents = liste.Count(s => s.Statut == StatutScenario.Lent);
        _journal.Journaliser($"Mode automatique terminé : {constats} constat(s) (Crash/Gel/Anomalie), {lents} lent(s).");
        if (exclusions.Count > 0)
            _journal.Journaliser($"Exécutés : {liste.Count}/{RegistreScenarios.Tous.Count} (mis de côté : {string.Join(", ", exclusions)})");

        if (_journal.Chemin != null)
        {
            _journal.Journaliser($"Journal automatique : {_journal.Chemin} — écrit ligne par ligne, déjà complet sur disque.");
        }
        else
        {
            // Repli : le fichier incrémental n'a pas pu être créé, on
            // tente l'ancienne écriture finale pour ne pas tout perdre.
            _journal.Journaliser("Journal automatique : fichier incrémental indisponible, écriture finale tentée.");
            string chemin = App.CheminJournal
                ?? Path.Combine(AppContext.BaseDirectory, "stress-journal-auto.txt");
            try { File.WriteAllText(chemin, _journal.TexteComplet, Encoding.UTF8); }
            catch { /* rien de plus à faire : le journal écran part avec le processus */ }
        }

        // Sortie dure après bilan (Phase 1) : Shutdown
        // peut ne pas terminer le processus quand un
        // scénario a laissé un thread STA foreground
        // vivant (leçon Push A) — le bilan est écrit et
        // le journal flushé ligne par ligne, la sortie
        // dure garantit que le processus sort seul.
        _journal.Flush();
        Environment.Exit(echecHarnais || constats > 0 ? 1 : 0);
    }

    // ----- Filets globaux (appelés par App) -----

    /// <summary>Marque le scénario en cours Crash (filet Dispatcher de App).</summary>
    public void MarquerScenarioCourantCrash(Exception ex) => _runner.MarquerScenarioCourantCrash(ex);

    /// <summary>Répétition d'exception Dispatcher coalescée (filet T2) : compte seul côté runner.</summary>
    public void NotifierExceptionDispatcherRepetee() => _runner.NotifierExceptionDispatcherRepetee();

    /// <summary>Arrête le run après trop d'exceptions non gérées (filet Dispatcher de App).</summary>
    public void ArreterApresTropDeCrashs() => _runner.ArreterApresTropDeCrashs();

    // ----- Journal -----

    // Round 5 : le journal ecran etait re-pose a CHAQUE ligne ; a
    // ~273 Ko, chaque pompe des scenarios tardifs reformattait le
    // paragraphe entier (facteur x1,36 mesure round 4). Rafraichissement
    // borne a 2 s pendant le run + force a chaque fin de scenario
    // (SurProgression) : le journal fichier reste, lui, temps reel.
    private DateTime _dernierRafraichissementJournal = DateTime.MinValue;

    private void RafraichirJournalEcran()
    {
        _dernierRafraichissementJournal = DateTime.UtcNow;
        JournalTexte = _journal.TexteComplet;
    }

    private void SurLigneJournal(string ligne)
    {
        if (DateTime.UtcNow - _dernierRafraichissementJournal < TimeSpan.FromSeconds(2))
            return;
        if (_dispatcher.CheckAccess())
        {
            RafraichirJournalEcran();
        }
        else if (!_dispatcher.HasShutdownStarted)
        {
            _dispatcher.BeginInvoke(RafraichirJournalEcran);
        }
    }

    private void CopierJournal()
    {
        Clipboard.SetText(_journal.TexteComplet);
        TexteStatut = "Journal copié dans le presse-papiers.";
    }

    private void EnregistrerJournal()
    {
        // Le journal vit déjà dans un fichier écrit en continu : ce
        // bouton en fait une copie horodatée (photo du moment, à
        // envoyer sans fermer le harnais).
        string copie = Path.Combine(Path.GetTempPath(), $"stress-journal-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
        try
        {
            if (_journal.Chemin != null && File.Exists(_journal.Chemin))
            {
                File.Copy(_journal.Chemin, copie, overwrite: true);
            }
            else
            {
                File.WriteAllText(copie, _journal.TexteComplet, Encoding.UTF8);
            }
            _journal.Journaliser($"Journal enregistré (copie) : {copie}");
        }
        catch (Exception ex)
        {
            _journal.Journaliser($"💥 Enregistrement du journal impossible : {ex.Message}");
        }
    }

    private void OuvrirDossierJournal()
    {
        string? chemin = _journal.Chemin;
        if (chemin == null) return;
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{chemin}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _journal.Journaliser($"💥 Ouverture du dossier du journal impossible : {ex.Message}");
        }
    }

    private void EffacerJournal()
    {
        _journal.EffacerTexte();
        JournalTexte = "";
        _journal.Journaliser("Journal à l'écran effacé ; le fichier journal conserve l'historique complet.");
    }
}
