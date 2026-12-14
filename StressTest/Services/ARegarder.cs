using System.Globalization;
using System.IO;
using System.Text;

namespace StressTest.Services;

/// <summary>
/// Section « À regarder » du StressTest (préparation 2026-12-13) :
/// logique pure, sans WPF, testée par StressConsole. Elle compose le
/// sous-ensemble essentiel à relancer après un lot, à partir de trois
/// sources unionnées et dédoublonnées, dans l'ordre du registre :
/// (a) pas-OK du dernier historique local (Crash/Gel/Lent/Anomalie,
/// Lent OK documentés inclus, raison affichée — défaut) ;
/// (b) zones touchées déclarées par le lot (voir ZonesTouchees) ;
/// (c) signes : OK au dernier historique mais durée à 80 % ou plus
/// du plafond Lent (marge faible, signe précurseur de Lent).
/// Aucun nouveau chemin d'exécution : le ViewModel filtre la vue sur
/// ces IDs et « Tout lancer » exécute la vue filtrée, comme avant.
/// En mode automatique (CI/shards), l'historique n'est ni lu ni
/// écrit et le dénominateur du registre est inchangé.
/// </summary>
internal static class ARegarder
{
    /// <summary>Nom du pseudo-groupe dans le sélecteur de groupes.</summary>
    internal const string NomGroupe = "À regarder";

    /// <summary>Seuil « signe » : fraction du plafond Lent atteinte par un OK.</summary>
    internal const double FractionSigne = 0.80;

    /// <summary>
    /// Lent OK documentés (LENTS-JUSTIFIES.md) : gardés dans les
    /// pas-OK tant que leur dernier verdict est Lent, avec la raison
    /// affichée (défaut, décision à confirmer par Samuel).
    /// </summary>
    internal static readonly IReadOnlySet<string> LentOkDocumentes =
        new HashSet<string> { "VAL-57", "STY-15" };

    /// <summary>
    /// Miroir par nom de StatutScenario (Models) : la logique pure ne
    /// référence pas le harnais WPF, la conversion se fait par nom et
    /// tout nom inconnu est compté et ignoré, jamais fatal.
    /// </summary>
    internal enum Verdict { NonExecute, EnCours, OK, Crash, Gel, Lent, Anomalie, Ignore }

    /// <summary>Verdict jugé : un run terminé a tranché (OK ou constat).</summary>
    internal static bool EstJuge(Verdict v) =>
        v is Verdict.OK or Verdict.Crash or Verdict.Gel or Verdict.Lent or Verdict.Anomalie;

    /// <summary>Pas-OK : verdict jugé autre que OK (Lent inclus).</summary>
    internal static bool EstPasOk(Verdict v) => EstJuge(v) && v != Verdict.OK;

    internal static Verdict DepuisNom(string? nom) =>
        Enum.TryParse(nom, ignoreCase: true, out Verdict v) ? v : Verdict.NonExecute;

    /// <summary>Vue minimale d'un scénario du registre, sans WPF.</summary>
    internal sealed record InfoScenario(
        string Id, string Groupe, string Controle, bool Dangereux, long SeuilLentMs);

    /// <summary>Une ligne d'historique : dernier verdict connu d'un scénario.</summary>
    internal sealed record EntreeHistorique(
        string Id, Verdict Statut, long DureeMs, int Push, string Date);

    /// <summary>Résultat tolérant du parse d'historique (rien ne lève).</summary>
    internal sealed record ParseHistorique(
        IReadOnlyDictionary<string, EntreeHistorique> Entrees,
        int LignesIgnorees, int Doublons, int IdsInconnus, int StatutsInconnus,
        string EnTete);

    /// <summary>Zone touchée déclarée : famille:SEC, controle:X, groupe:Y, id:VAL-57.</summary>
    internal sealed record Zone(string Type, string Valeur, string Brut);

    /// <summary>Un scénario « à regarder » et ses raisons dédoublonnées.</summary>
    internal sealed record Entree(
        InfoScenario Info, IReadOnlyList<string> Raisons,
        bool PasOk, bool Zone, bool Signe);

    // ----- Historique : parse tolérant -----

    /// <summary>
    /// Parse l'historique texte. Tolérance totale : commentaires #,
    /// lignes vides, colonnes manquantes, durée/push illisibles,
    /// statut inconnu, ID inconnu (si idsConnus fourni) et doublons
    /// (le dernier gagne) sont comptés et ignorés — jamais de crash.
    /// Format de ligne : ID TAB Statut TAB DureeMs TAB push TAB date.
    /// </summary>
    internal static ParseHistorique ParserHistorique(
        IEnumerable<string> lignes, IReadOnlySet<string>? idsConnus)
    {
        var entrees = new Dictionary<string, EntreeHistorique>(StringComparer.Ordinal);
        int ignorees = 0, doublons = 0, inconnus = 0, statutsInconnus = 0;
        string enTete = "";
        foreach (string brute in lignes)
        {
            string ligne = brute.TrimEnd('\r', '\n');
            if (ligne.Trim().Length == 0) continue;
            if (ligne.TrimStart().StartsWith('#'))
            {
                if (ligne.Contains("push=")) enTete = ligne.TrimStart('#', ' ');
                continue;
            }
            string[] c = ligne.Split('\t');
            if (c.Length < 2 || c[0].Trim().Length == 0) { ignorees++; continue; }
            string id = c[0].Trim();
            if (!Enum.TryParse(c[1].Trim(), ignoreCase: true, out Verdict statut))
            { statutsInconnus++; ignorees++; continue; }
            long duree = 0;
            if (c.Length > 2 && c[2].Trim().Length > 0
                && !long.TryParse(c[2].Trim(), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out duree))
            { ignorees++; continue; }
            int push = 0;
            if (c.Length > 3)
                int.TryParse(c[3].Trim(), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out push);
            string date = c.Length > 4 ? c[4].Trim() : "";
            if (idsConnus != null && !idsConnus.Contains(id)) { inconnus++; continue; }
            if (entrees.ContainsKey(id)) doublons++;
            entrees[id] = new EntreeHistorique(id, statut, Math.Max(0, duree), push, date);
        }
        return new ParseHistorique(entrees, ignorees, doublons, inconnus, statutsInconnus, enTete);
    }

    /// <summary>Sérialise l'historique (en-tête # push/date/mode/registre).</summary>
    internal static string SerialiserHistorique(
        IReadOnlyDictionary<string, EntreeHistorique> entrees,
        IReadOnlyList<string> ordreRegistre, int push, string dateIso,
        string mode, int nbRegistre)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Derniers verdicts StressTest — section « À regarder »");
        sb.AppendLine($"# push={push} date={dateIso} mode={mode} registre={nbRegistre}");
        sb.AppendLine("# ID\tStatut\tDureeMs\tpush\tdate");
        var vus = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in ordreRegistre)
            if (entrees.TryGetValue(id, out var e)) { Ecrire(sb, e); vus.Add(id); }
        foreach (var e in entrees.Values.OrderBy(e => e.Id, StringComparer.Ordinal))
            if (!vus.Contains(e.Id)) Ecrire(sb, e);
        return sb.ToString();

        static void Ecrire(StringBuilder sb, EntreeHistorique e) =>
            sb.AppendLine($"{e.Id}\t{e.Statut}\t{e.DureeMs}\t{e.Push}\t{e.Date}");
    }

    /// <summary>
    /// Fusion après un run interactif (partiel ou complet, arrêt
    /// inclus) : les verdicts jugés exécutés mettent à jour, les
    /// non-exécutés gardent l'ancien, et Ignore/NonExecute/EnCours
    /// n'écrasent jamais un verdict jugé (ils ne sont pas stockés).
    /// </summary>
    internal static Dictionary<string, EntreeHistorique> Fusionner(
        IReadOnlyDictionary<string, EntreeHistorique> ancien,
        IEnumerable<EntreeHistorique> resultatsRun)
    {
        var fusion = new Dictionary<string, EntreeHistorique>(ancien, StringComparer.Ordinal);
        foreach (var r in resultatsRun)
            if (EstJuge(r.Statut))
                fusion[r.Id] = r;
        return fusion;
    }

    // ----- Historique : fichier (jamais fatal) -----

    /// <summary>Chemin principal : %LocalAppData%\CustomObjectWPF\StressTest\.</summary>
    internal static string CheminPrincipal()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, "CustomObjectWPF", "StressTest", "derniers-verdicts.txt");
    }

    /// <summary>Repli : à côté de l'exécutable.</summary>
    internal static string CheminRepli() =>
        Path.Combine(AppContext.BaseDirectory, "derniers-verdicts.txt");

    /// <summary>
    /// Charge l'historique (principal, sinon repli, sinon absent =
    /// historique vide, pas une erreur). Ne lève jamais.
    /// </summary>
    internal static (ParseHistorique Parse, string Chemin, string? Erreur) Charger(
        IReadOnlySet<string> idsConnus)
    {
        string principal = CheminPrincipal(), repli = CheminRepli();
        string? chemin = File.Exists(principal) ? principal
            : File.Exists(repli) ? repli : null;
        if (chemin == null)
            return (ParserHistorique(Array.Empty<string>(), idsConnus), principal, null);
        try
        {
            return (ParserHistorique(File.ReadAllLines(chemin), idsConnus), chemin, null);
        }
        catch (Exception ex)
        {
            return (ParserHistorique(Array.Empty<string>(), idsConnus), chemin,
                $"{ex.GetType().Name} : {ex.Message}");
        }
    }

    /// <summary>
    /// Écriture atomique (temp dans le même dossier + File.Move avec
    /// écrasement), repli à côté de l'exécutable si le principal
    /// échoue. Ne lève jamais ; retourne le chemin écrit ou l'erreur.
    /// </summary>
    internal static (string? Chemin, string? Erreur) Sauvegarder(string contenu)
    {
        string? derniereErreur = null;
        foreach (string chemin in new[] { CheminPrincipal(), CheminRepli() })
        {
            try
            {
                string dossier = Path.GetDirectoryName(chemin)!;
                Directory.CreateDirectory(dossier);
                string temp = Path.Combine(dossier,
                    "derniers-verdicts." + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(temp, contenu, new UTF8Encoding(false));
                File.Move(temp, chemin, overwrite: true);
                return (chemin, null);
            }
            catch (Exception ex)
            {
                derniereErreur = $"{chemin} : {ex.GetType().Name} : {ex.Message}";
            }
        }
        return (null, derniereErreur);
    }

    // ----- Zones : grammaire -----

    /// <summary>
    /// Parse les déclarations de zones. Formes : famille:SEC (préfixe
    /// exact avant -NN, VAL ne capture pas VALSTATE),
    /// controle:ComboBoxCustom (token exact de Controle, insensible à
    /// la casse ; « Tous (31 types…) » matche toute déclaration
    /// contrôle), groupe:Accessibilité, id:VAL-57. Toute déclaration
    /// illisible est comptée dans invalides, jamais fatale.
    /// </summary>
    internal static (IReadOnlyList<Zone> Zones, IReadOnlyList<string> Invalides)
        ParserZones(IEnumerable<string> declarations)
    {
        var zones = new List<Zone>();
        var invalides = new List<string>();
        foreach (string brute in declarations)
        {
            string d = brute.Trim();
            int sep = d.IndexOf(':');
            if (sep <= 0 || sep == d.Length - 1) { invalides.Add(brute); continue; }
            string type = d[..sep].Trim().ToLowerInvariant();
            string valeur = d[(sep + 1)..].Trim();
            if (type is not ("famille" or "controle" or "groupe" or "id") || valeur.Length == 0)
            { invalides.Add(brute); continue; }
            zones.Add(new Zone(type, valeur, d));
        }
        return (zones, invalides);
    }

    internal static bool Correspond(Zone zone, InfoScenario info)
    {
        switch (zone.Type)
        {
            case "id":
                return string.Equals(info.Id, zone.Valeur, StringComparison.OrdinalIgnoreCase);
            case "famille":
                int tiret = info.Id.LastIndexOf('-');
                string prefixe = tiret > 0 ? info.Id[..tiret] : info.Id;
                return string.Equals(prefixe, zone.Valeur, StringComparison.OrdinalIgnoreCase);
            case "groupe":
                return string.Equals(info.Groupe, zone.Valeur, StringComparison.OrdinalIgnoreCase);
            case "controle":
                foreach (string token in info.Controle.Split(',', '+'))
                {
                    string t = token.Trim();
                    // « Tous (31 types…) » couvre tous les contrôles :
                    // il matche donc toute déclaration controle:.
                    if (t.StartsWith("Tous", StringComparison.OrdinalIgnoreCase)) return true;
                    if (string.Equals(t, zone.Valeur, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            default:
                return false;
        }
    }

    // ----- Composition de la section -----

    /// <summary>
    /// Union pas-OK + zones + signes, dédoublonnée, ordre du
    /// registre, raisons dédoublonnées par scénario.
    /// </summary>
    internal static IReadOnlyList<Entree> Composer(
        IReadOnlyList<InfoScenario> registre,
        IReadOnlyDictionary<string, EntreeHistorique> historique,
        IReadOnlyList<Zone> zones)
    {
        var entrees = new List<Entree>();
        foreach (var info in registre)
        {
            var raisons = new List<string>();
            bool pasOk = false, zoneTouchee = false, signe = false;
            if (historique.TryGetValue(info.Id, out var h))
            {
                if (EstPasOk(h.Statut))
                {
                    pasOk = true;
                    string raison = $"pas-OK : {h.Statut} (push {h.Push}"
                        + (h.Date.Length > 0 ? $", {h.Date}" : "") + ")";
                    if (h.Statut == Verdict.Lent && LentOkDocumentes.Contains(info.Id))
                        raison += " — Lent OK documenté, gardé par défaut";
                    raisons.Add(raison);
                }
                else if (h.Statut == Verdict.OK && info.SeuilLentMs > 0
                    && h.DureeMs >= FractionSigne * info.SeuilLentMs)
                {
                    signe = true;
                    raisons.Add($"signe : OK mais {h.DureeMs} ms ≥ 80 % du plafond Lent {info.SeuilLentMs} ms");
                }
            }
            foreach (var zone in zones)
            {
                if (!Correspond(zone, info)) continue;
                zoneTouchee = true;
                string raison = $"zone {zone.Brut}";
                if (!raisons.Contains(raison)) raisons.Add(raison);
            }
            if (raisons.Count > 0)
                entrees.Add(new Entree(info, raisons, pasOk, zoneTouchee, signe));
        }
        return entrees;
    }

    /// <summary>Ligne d'en-tête journal explicite de la section.</summary>
    internal static string LigneEnTete(IReadOnlyList<Entree> entrees, int totalRegistre)
    {
        string Ids(Func<Entree, bool> filtre) =>
            string.Join(", ", entrees.Where(filtre).Select(e => e.Info.Id));
        int x = entrees.Count(e => e.PasOk);
        int y = entrees.Count(e => e.Zone);
        int z = entrees.Count(e => e.Signe);
        return $"{NomGroupe} : {entrees.Count}/{totalRegistre} "
            + $"(pas-OK : {x} [{Ids(e => e.PasOk)}] · zones : {y} [{Ids(e => e.Zone)}] "
            + $"· signes : {z} [{Ids(e => e.Signe)}])";
    }

    // ----- Verdict de fin de run partiel -----

    internal enum EtatEssentiels { Ok, PasPret, Incomplet }

    internal sealed record VerdictEssentiels(
        EtatEssentiels Etat, string Message,
        IReadOnlyList<string> Echecs, IReadOnlyList<string> Incomplets);

    /// <summary>
    /// Verdict sur la liste figée au départ du run « À regarder ».
    /// Tous OK → prêt pour le run complet (jamais lancé
    /// automatiquement) ; échecs (Lent inclus) listés → pas prêt ;
    /// Ignore/NonExecute/EnCours → Incomplet, jamais OK. Un
    /// « essentiels OK » partiel ne ferme aucun item positionnel :
    /// le libellé le dit.
    /// </summary>
    internal static VerdictEssentiels JugerEssentiels(
        IReadOnlyList<(InfoScenario Info, Verdict Statut)> listeFigee)
    {
        var incomplets = listeFigee.Where(x => !EstJuge(x.Statut)).ToList();
        var echecs = listeFigee.Where(x => EstPasOk(x.Statut)).ToList();
        string ListeEchecs() => string.Join(", ",
            echecs.Select(x => $"{x.Info.Id} ({x.Statut})"));
        if (listeFigee.Count == 0 || incomplets.Count > 0)
        {
            var dangereux = incomplets.Where(x => x.Info.Dangereux)
                .Select(x => x.Info.Id).ToList();
            string detail = dangereux.Count > 0
                ? $"dangereux non inclus : {string.Join(", ", dangereux)}"
                : $"non exécutés/ignorés : {string.Join(", ", incomplets.Select(x => x.Info.Id))}";
            string aussi = echecs.Count > 0 ? $" ; échecs : {ListeEchecs()}" : "";
            return new VerdictEssentiels(EtatEssentiels.Incomplet,
                $"Essentiels incomplet ({incomplets.Count}/{listeFigee.Count} sans verdict jugé ; "
                + $"{detail}{aussi}) — jamais OK en partiel, lancer le run complet seulement "
                + "quand la section est complète et verte (partiel : ne ferme aucun item positionnel)",
                echecs.Select(x => x.Info.Id).ToList(),
                incomplets.Select(x => x.Info.Id).ToList());
        }
        if (echecs.Count > 0)
            return new VerdictEssentiels(EtatEssentiels.PasPret,
                $"Essentiels pas prêt : {echecs.Count} échec(s) [{ListeEchecs()}] "
                + "→ corriger avant le run complet (partiel : ne ferme aucun item positionnel)",
                echecs.Select(x => x.Info.Id).ToList(), Array.Empty<string>());
        return new VerdictEssentiels(EtatEssentiels.Ok,
            $"Essentiels OK ({listeFigee.Count}/{listeFigee.Count}) → lancer le run complet "
            + "(partiel : ne ferme aucun item positionnel)",
            Array.Empty<string>(), Array.Empty<string>());
    }
}
