using System.IO;
using System.Text;

namespace StressTest;

/// <summary>
/// Journal durable du harnais : chaque ligne est écrite et flushée
/// immédiatement dans un fichier, pour que le journal survive à un
/// plantage du processus (crash dur, gel tué, fermeture forcée).
/// Le journal à l'écran reste le miroir visuel ; ce fichier est la
/// preuve qui reste quand tout le reste meurt. Un crash inattrapable
/// (stack overflow, AccessViolation) ne peut pas être journalisé
/// après coup : seules les lignes déjà écrites survivent — d'où
/// l'écriture ligne par ligne, sans buffer retenu.
/// </summary>
internal static class JournalFichier
{
    private static readonly object Verrou = new();
    private static StreamWriter? _ecrivain;

    /// <summary>Chemin du fichier journal courant (null si aucun fichier n'a pu être créé).</summary>
    public static string? Chemin { get; private set; }

    /// <summary>
    /// Scénario en cours (« VAL-xx — titre »), posé par le runner avant
    /// l'exécution et retiré après. Lu par les filets globaux pour
    /// attribuer un crash, y compris depuis un autre thread.
    /// </summary>
    public static string? ScenarioEnCours { get; set; }

    /// <summary>
    /// Crée le fichier journal et l'ouvre en écriture immédiate
    /// (AutoFlush : chaque ligne part sur disque dès qu'elle est
    /// journalisée). Sans chemin demandé : journaux/journal-*.txt à
    /// côté de l'exécutable ; replis successifs si un dossier n'est
    /// pas inscriptible. Retourne le chemin, ou null si aucun fichier
    /// n'a pu être créé (le harnais continue avec le seul journal à
    /// l'écran).
    /// </summary>
    public static string? Initialiser(string? cheminDemande)
    {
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
                Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] Journal fichier : {chemin}");
                Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] Chaque ligne est écrite immédiatement : ce fichier survit aux plantages du harnais.");
                return chemin;
            }
        }
        return null;
    }

    private static string NomHorodate() => $"journal-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt";

    private static string? EssayerOuvrir(string? cheminDemande)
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
    /// Écrit une ligne complète et la flush immédiatement. Sûr depuis
    /// n'importe quel thread ; ne lève jamais (le journal ne doit pas
    /// devenir une source de crash).
    /// </summary>
    public static void Ecrire(string ligne)
    {
        lock (Verrou)
        {
            try { _ecrivain?.WriteLine(ligne); }
            catch { /* disque plein, fichier verrouillé… : le journal écran reste */ }
        }
    }
}
