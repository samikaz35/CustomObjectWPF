using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot 3C v59 : valeurs posées sur le dialogue Windows du
/// FilePickerCustom (FilePickerDialogue, extraction
/// FilePicker.g.cs depuis FilePickerCustom.cs). Bornes et
/// assainissements avant pose : filtre, titre, extension
/// DefaultExt, nom proposé, dossiers de départ. Le chemin
/// SelectedFilePath lui-même n'est jamais modifié (chaîne brute
/// documentée, validation à l'app hôte) ; le dialogue natif
/// n'est jamais ouvert ici — les poses réelles sont couvertes
/// par le scénario TPL-08 du harnais (structure) et par la
/// validation Windows de Samuel (dialogue).
/// </summary>
public static class TestsFilePicker
{
    private const string Repli = "All files|*.*";

    public static void Test_Filtre_Bornes()
    {
        Cadre.VerifierEgal("Images|*.png", FilePickerDialogue.FiltreAPoser("Images|*.png", Repli), "filtre légitime");
        Cadre.VerifierEgal(Repli, FilePickerDialogue.FiltreAPoser(null, Repli), "filtre null -> repli (v56)");
        // Vide : passe ici, retombe au setter du dialogue (catch v57 W12).
        Cadre.VerifierEgal("", FilePickerDialogue.FiltreAPoser("", Repli), "filtre vide -> posé (repli au setter)");
        string borne = new string('a', FilePickerDialogue.MaxLongueurFiltre);
        Cadre.VerifierEgal(borne, FilePickerDialogue.FiltreAPoser(borne, Repli), "filtre à la borne");
        Cadre.VerifierEgal(Repli, FilePickerDialogue.FiltreAPoser(borne + "a", Repli), "filtre au-delà -> repli");
        Cadre.VerifierEgal(Repli, FilePickerDialogue.FiltreAPoser(new string('a', 1_000_000), Repli), "filtre géant -> repli");
    }

    public static void Test_Titre_Bornes()
    {
        Cadre.VerifierEgal("Choisir un fichier", FilePickerDialogue.TitreAPoser("Choisir un fichier"), "titre légitime");
        // Vide explicite = dialogue sans titre (sémantique établie) : posé.
        Cadre.VerifierEgal("", FilePickerDialogue.TitreAPoser(""), "titre vide -> posé");
        string borne = new string('t', FilePickerDialogue.MaxLongueurTitre);
        Cadre.VerifierEgal(borne, FilePickerDialogue.TitreAPoser(borne), "titre à la borne");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.TitreAPoser(borne + "t"), "titre au-delà -> non posé");
    }

    public static void Test_Extension_Assainie()
    {
        Cadre.VerifierEgal("json", FilePickerDialogue.ExtensionSure("json"), "extension simple");
        Cadre.VerifierEgal("json", FilePickerDialogue.ExtensionSure(".json"), "point de tête retiré");
        Cadre.VerifierEgal("json", FilePickerDialogue.ExtensionSure("..json"), "points de tête retirés");
        Cadre.VerifierEgal("json", FilePickerDialogue.ExtensionSure(" json "), "espaces de bord retirés");
        Cadre.VerifierEgal("tar.gz", FilePickerDialogue.ExtensionSure("tar.gz"), "point intérieur simple permis");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure(null), "null -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure(""), "vide -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("."), "point seul -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("gz."), "point final -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("tar..gz"), "point doublé -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("j son"), "espace intérieur -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("a:b"), "deux-points -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("a/b"), "séparateur -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("a\\b"), "antislash -> non posée");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure("a|b"), "pipe -> non posée");
        string borne = new string('e', FilePickerDialogue.MaxLongueurExtension);
        Cadre.VerifierEgal(borne, FilePickerDialogue.ExtensionSure(borne), "extension à la borne");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.ExtensionSure(borne + "e"), "extension au-delà -> non posée");
    }

    public static void Test_NomFichierPropose()
    {
        Cadre.VerifierEgal("fichier.txt", FilePickerDialogue.NomFichierPropose(@"C:\dossier\fichier.txt"), "chemin Windows");
        Cadre.VerifierEgal("fichier.txt", FilePickerDialogue.NomFichierPropose("C:/dossier/fichier.txt"), "séparateurs /");
        Cadre.VerifierEgal("fichier.txt", FilePickerDialogue.NomFichierPropose("fichier.txt"), "nom seul");
        Cadre.VerifierEgal("fichier avec espaces et émoji 🎉.txt",
            FilePickerDialogue.NomFichierPropose(@"C:\dossier\fichier avec espaces et émoji 🎉.txt"), "espaces et unicode");
        // Nom réservé : proposé, le dialogue Windows refuse à la confirmation.
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\CON"), "nom réservé CON -> non proposé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\con.txt"), "nom réservé CON.txt (casse) -> non proposé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\COM1"), "nom réservé COM1 -> non proposé (audit v59)");
        Cadre.VerifierEgal("CONSOLE.txt", FilePickerDialogue.NomFichierPropose(@"C:\dossier\CONSOLE.txt"), "CONSOLE.txt n'est pas réservé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\fichier.txt."), "point final -> non proposé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\fichier.txt "), "espace final -> non proposé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\..."), "points seuls -> non proposé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(null), "null -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(""), "vide -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\"), "dossier seul -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\."), "point -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\.."), "double point -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\dossier\fichier.txt:hidden"), "flux NTFS -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose("a|b\"c?d*e.txt"), "caractères interdits -> non proposé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose("chemin<interdit>.txt"), "chevrons -> non proposé");
        string borne = new string('n', FilePickerDialogue.MaxLongueurNomFichier);
        Cadre.VerifierEgal(borne, FilePickerDialogue.NomFichierPropose(@"C:\" + borne), "nom à la borne NTFS");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.NomFichierPropose(@"C:\" + borne + "n"), "nom au-delà -> non proposé");
        // Nom depuis un UNC : proposer le nom ne touche pas le réseau.
        Cadre.VerifierEgal("f.txt", FilePickerDialogue.NomFichierPropose(@"\\serveur\partage\f.txt"), "nom depuis UNC");
    }

    public static void Test_DossierDerive()
    {
        Cadre.VerifierEgal(@"C:\dossier", FilePickerDialogue.DossierDerive(@"C:\dossier\fichier.txt"), "dossier Windows");
        Cadre.VerifierEgal(@"C:\", FilePickerDialogue.DossierDerive(@"C:\fichier.txt"), "racine lecteur");
        Cadre.VerifierEgal("C:/dossier", FilePickerDialogue.DossierDerive("C:/dossier/fichier.txt"), "séparateurs /");
        Cadre.VerifierEgal(@"C:\dossier", FilePickerDialogue.DossierDerive(@"C:\dossier\"), "dossier avec séparateur final");
        Cadre.VerifierEgal(@"C:dossier", FilePickerDialogue.DossierDerive(@"C:dossier\fichier.txt"), "relatif lecteur");
        Cadre.VerifierEgal(@"\", FilePickerDialogue.DossierDerive(@"\fichier.txt"), "racine relative");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive("fichier.txt"), "nom seul -> Windows choisit");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(null), "null -> Windows choisit");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(""), "vide -> Windows choisit");
        // Réseau dérivé des données : jamais posé (aucune connexion SMB initiée).
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(@"\\serveur\partage\f.txt"), "UNC -> non posé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive("//serveur/partage/f.txt"), "UNC / -> non posé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(@"\\?\C:\dossier\f.txt"), @"préfixe \\?\ -> non posé (prudence)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(@"\/serveur\partage\f.txt"), @"UNC séparateurs mixtes \/ -> non posé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(@"/\serveur/partage/f.txt"), @"UNC séparateurs mixtes /\ -> non posé (audit v59)");
        Cadre.VerifierEgal(@"C:\", FilePickerDialogue.DossierDerive(@"C:\\fichier.txt"), "séparateurs doublés à la racine -> C:\\ (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierDerive(@"C:\dossier<interdit>\f.txt"), "dossier à caractères interdits -> non posé (audit v59)");
        Cadre.VerifierEgal<string?>(null,
            FilePickerDialogue.DossierDerive(@"C:\" + new string('a', FilePickerDialogue.MaxLongueurChemin) + @"\f.txt"),
            "chemin géant -> non posé");
    }

    public static void Test_DossierExplicite()
    {
        Cadre.VerifierEgal(@"C:\dossier", FilePickerDialogue.DossierExpliciteAPoser(@"C:\dossier"), "explicite local");
        // Réseau explicite : honoré (choix de l'app hôte, décision lot 2).
        Cadre.VerifierEgal(@"\\serveur\partage", FilePickerDialogue.DossierExpliciteAPoser(@"\\serveur\partage"), "explicite UNC honoré");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierExpliciteAPoser(@"C:\dossier<interdit>"), "explicite à caractères interdits -> non posé (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierExpliciteAPoser("C:\\dossier\u0007"), "explicite à contrôle -> non posé (audit v59)");
        Cadre.VerifierEgal(@"\\?\C:\dossier", FilePickerDialogue.DossierExpliciteAPoser(@"\\?\C:\dossier"), @"préfixe \\?\ explicite honoré (audit v59)");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierExpliciteAPoser(null), "null -> non posé");
        Cadre.VerifierEgal<string?>(null, FilePickerDialogue.DossierExpliciteAPoser("   "), "blanc -> non posé (dérivation ensuite)");
        Cadre.VerifierEgal<string?>(null,
            FilePickerDialogue.DossierExpliciteAPoser(new string('a', FilePickerDialogue.MaxLongueurChemin + 1)),
            "géant -> non posé");
    }

    public static void Test_Fuzz_Invariants()
    {
        // Entrées hostiles aléatoires seedées : aucune fonction ne
        // lève, et chaque sortie respecte son invariant de pose.
        var resultat = Cadre.ExecuterAvecTimeout(() =>
        {
            foreach (string s in Cadre.FuzzChaines(5903, 3000, 400, "abC:\\/.|?*<>\" \t\né🎉"))
            {
                string filtre = FilePickerDialogue.FiltreAPoser(s, Repli);
                Cadre.Verifier(filtre == Repli || filtre.Length <= FilePickerDialogue.MaxLongueurFiltre,
                    $"filtre hors borne : [{s}]");

                string? titre = FilePickerDialogue.TitreAPoser(s);
                Cadre.Verifier(titre == null || titre.Length <= FilePickerDialogue.MaxLongueurTitre,
                    $"titre hors borne : [{s}]");

                string? ext = FilePickerDialogue.ExtensionSure(s);
                Cadre.Verifier(ext == null
                    || (ext.Length >= 1 && ext.Length <= FilePickerDialogue.MaxLongueurExtension
                        && !ext.Any(c => c < 32 || "<>:\"/\\|?*".Contains(c) || char.IsWhiteSpace(c))),
                    $"extension non assainie : [{s}] -> [{ext}]");

                string? nom = FilePickerDialogue.NomFichierPropose(s);
                Cadre.Verifier(nom == null
                    || (nom.Length >= 1 && nom.Length <= FilePickerDialogue.MaxLongueurNomFichier
                        && nom != "." && nom != ".."
                        && !nom.Any(c => c < 32 || "<>:\"/\\|?*".Contains(c))),
                    $"nom non assaini : [{s}] -> [{nom}]");

                string? dossier = FilePickerDialogue.DossierDerive(s);
                Cadre.Verifier(dossier == null || !BornesExtrait.EstCheminReseau(dossier),
                    $"dossier réseau dérivé posé : [{s}] -> [{dossier}]");
            }
            return null;
        }, 10_000);
        Cadre.Verifier(resultat.Termine, "fuzz FilePickerDialogue : gel (timeout 10 s)");
        Cadre.Verifier(resultat.Erreur == null, $"fuzz FilePickerDialogue : {resultat.Erreur}");
    }
}
