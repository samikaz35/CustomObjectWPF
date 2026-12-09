using System.IO;
using System.Text;

namespace StressTest.Services;

/// <summary>
/// Journal durable du harnais : chaque ligne est écrite et flushée
/// immédiatement dans un fichier, pour que le journal survive à un
/// plantage du processus (crash dur, gel tué, fermeture forcée).
/// Le journal à l'écran reste le miroir visuel (événement
/// LigneAjoutee, consommé par le ViewModel) ; ce fichier est la
/// preuve qui reste quand tout le reste meurt. Un crash inattrapable
/// (stack overflow, AccessViolation) ne peut pas être journalisé
/// après coup : seules les lignes déjà écrites survivent — d'où
/// l'écriture ligne par ligne, sans buffer retenu.
/// </summary>
public sealed class JournalService
{
    private readonly object _verrou = new();
    private readonly StringBuilder _texte = new();
    private StreamWriter? _ecrivain;

    /// <summary>Chemin du fichier journal courant (null si aucun fichier n'a pu être créé).</summary>
    public string? Chemin { get; private set; }

    /// <summary>
    /// Scénario en cours (« VAL-xx — titre »), posé par le runner avant
    /// l'exécution et retiré après. Lu par les filets globaux pour
    /// attribuer un crash, y compris depuis un autre thread.
    /// </summary>
    public string? ScenarioEnCours { get; set; }

    /// <summary>Texte complet du journal (miroir écran ; commence par le marqueur de push, sans les lignes d'en-tête fichier).</summary>
    public string TexteComplet
    {
        get { lock (_verrou) return _texte.ToString(); }
    }

    /// <summary>Levé à chaque ligne journalisée (après écriture disque), depuis le thread appelant.</summary>
    public event Action<string>? LigneAjoutee;

    /// <summary>
    /// Crée le fichier journal et l'ouvre en écriture immédiate
    /// (AutoFlush : chaque ligne part sur disque dès qu'elle est
    /// journalisée). Sans chemin demandé : journaux/journal-*.txt à
    /// côté de l'exécutable ; replis successifs si un dossier n'est
    /// pas inscriptible. Retourne le chemin, ou null si aucun fichier
    /// n'a pu être créé (le harnais continue avec le seul journal à
    /// l'écran).
    /// </summary>
    public string? Initialiser(string? cheminDemande)
    {
        // Marqueur de push aussi dans le miroir écran : si aucun
        // fichier incrémental ne peut être créé, l'écriture de
        // repli (TexteComplet) commence quand même par le marqueur.
        lock (_verrou) { if (_texte.Length == 0) _texte.AppendLine(MarqueurPush.Ligne); }
        var candidats = new List<string?>();
        if (!string.IsNullOrWhiteSpace(cheminDemande))
            candidats.Add(cheminDemande);
        candidats.Add(Path.Combine(AppContext.BaseDirectory, "journaux", NomHorodate()));
        candidats.Add(Path.Combine(Path.GetTempPath(), "StressTest-journaux", NomHorodate()));

        foreach (string? candidat in candidats)
        {
            string? chemin = EssayerOuvrir(candidat);
            if (chemin != null)
            {
                // Marqueur de push en première ligne du fichier :
                // le journal dit directement de quel push il vient
                // (constante unique MarqueurPush.PushCourant,
                // incrémentée à chaque push).
                Ecrire(MarqueurPush.Ligne);
                Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] Journal fichier : {chemin}");
                Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] Chaque ligne est écrite immédiatement : ce fichier survit aux plantages du harnais.");
                return chemin;
            }
        }
        return null;
    }

    private static string NomHorodate() => $"journal-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt";

    private string? EssayerOuvrir(string? cheminDemande)
    {
        try
        {
            string chemin = Path.GetFullPath(cheminDemande!);
            Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
            _ecrivain = new StreamWriter(chemin, append: false, Encoding.UTF8) { AutoFlush = true };
            Chemin = chemin;
            return chemin;
        }
        catch
        {
            _ecrivain = null;
            Chemin = null;
            return null;
        }
    }

    /// <summary>
    /// Écrit une ligne complète dans le fichier et la flush
    /// immédiatement, sans toucher au miroir écran. Sûr depuis
    /// n'importe quel thread ; ne lève jamais (le journal ne doit pas
    /// devenir une source de crash).
    /// </summary>
    public void Ecrire(string ligne)
    {
        lock (_verrou)
        {
            try { _ecrivain?.WriteLine(ligne); }
            catch { /* disque plein, fichier verrouillé… : le journal écran reste */ }
        }
    }

    /// <summary>
    /// Flush explicite du fichier journal avant une sortie
    /// dure (Environment.Exit, run CI 3) : AutoFlush écrit
    /// déjà chaque ligne, ce flush rend la garantie
    /// explicite au point de sortie. Ne lève jamais.
    /// </summary>
    public void Flush()
    {
        lock (_verrou)
        {
            try { _ecrivain?.Flush(); }
            catch { /* Au mieux : AutoFlush a déjà écrit les lignes. */ }
        }
    }

    /// <summary>
    /// Journalise un message : horodaté, écrit sur disque d'abord
    /// (flush immédiat), puis ajouté au miroir écran via
    /// LigneAjoutee. Même si l'affichage ou le processus meurt juste
    /// après, la ligne est déjà sauvée.
    /// </summary>
    public void Journaliser(string message)
    {
        string ligne = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        Ecrire(ligne);
        lock (_verrou) _texte.AppendLine(ligne);
        LigneAjoutee?.Invoke(ligne);
    }

    /// <summary>
    /// Efface le miroir écran seulement : le fichier journal conserve
    /// l'historique complet.
    /// </summary>
    public void EffacerTexte()
    {
        lock (_verrou) _texte.Clear();
    }

    /// <summary>
    /// Exception la plus interne d'une chaîne (la cause racine) :
    /// suit InnerException jusqu'au bout, bornée à 20 niveaux
    /// (une chaîne fabriquée en cycle ne boucle jamais). Pour une
    /// AggregateException, suit aussi la première exception
    /// interne quand InnerException est absent.
    /// </summary>
    public static Exception ExceptionLaPlusInterne(Exception exception)
    {
        Exception courante = exception;
        for (int niveau = 0; niveau < 20; niveau++)
        {
            Exception? suivante = courante.InnerException
                ?? (courante as AggregateException)?.InnerExceptions.FirstOrDefault();
            if (suivante == null || ReferenceEquals(suivante, courante)) break;
            courante = suivante;
        }
        return courante;
    }

    /// <summary>
    /// Chaîne d'exceptions complète, niveau par niveau (type,
    /// message, pile) : le journal du crash de démarrage du
    /// 2026-12-06 ne montrait que l'exception externe
    /// (XamlParseException « invocation du constructeur ») sans
    /// la cause interne — indiagnosticable. Chaque niveau est
    /// écrit, y compris les informations XamlParseException
    /// (LineNumber/LinePosition/BaseUri quand présentes).
    /// Ne lève jamais : un formatage qui casse rend le
    /// ToString() de l'exception externe.
    /// </summary>
    public static string FormaterChaineException(Exception exception)
    {
        try
        {
            var texte = new StringBuilder();
            Exception? courante = exception;
            for (int niveau = 0; niveau < 20 && courante != null; niveau++)
            {
                texte.Append("— Niveau ").Append(niveau).Append(" : ")
                    .Append(courante.GetType().FullName).Append(" — ")
                    .Append(courante.Message).AppendLine();
                if (courante is System.Windows.Markup.XamlParseException xaml)
                {
                    texte.Append("    XAML : ligne ").Append(xaml.LineNumber)
                        .Append(", position ").Append(xaml.LinePosition)
                        .Append(", base ").Append(xaml.BaseUri?.ToString() ?? "(aucune)")
                        .AppendLine();
                }
                texte.AppendLine(courante.StackTrace ?? "    (pas de pile)");
                Exception? suivante = courante.InnerException
                    ?? (courante as AggregateException)?.InnerExceptions.FirstOrDefault();
                if (suivante != null && ReferenceEquals(suivante, courante)) break;
                courante = suivante;
            }
            return texte.ToString();
        }
        catch
        {
            return exception.ToString();
        }
    }
}
