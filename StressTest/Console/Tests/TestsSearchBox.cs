using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// SearchBoxCustom : résolution du texte de suggestion (v57, C18).
/// Avant la v57, GetSuggestionText faisait un GetProperty direct
/// sans garde : chemin pointé non résolu, et un getter qui lève
/// plantait le filtrage. La v57 passe par la même résolution que
/// ComboBoxCustom (GetPathValue : chemins pointés, indexeurs,
/// dictionnaires, getters gardés).
/// </summary>
public static class TestsSearchBox
{
    private sealed class Genre
    {
        public string Nom { get; set; } = "";
    }

    private sealed class Film
    {
        public string Titre { get; set; } = "";
        public Genre Genre { get; set; } = new();
        public string Explose => throw new InvalidOperationException("getter piégé");
        public Dictionary<string, string> Notes { get; set; } = new();
        public override string ToString() => Titre;
    }

    public static void Test_SearchBox_CheminPointe()
    {
        var film = new Film { Titre = "Dune", Genre = new Genre { Nom = "Rock" } };
        Cadre.VerifierEgal("Rock", SearchBoxExtrait.GetSuggestionText(film, "Genre.Nom"),
            "DisplayMemberPath « Genre.Nom » résolu (chemin pointé)");
        Cadre.Verifier(SearchBoxExtrait.MatchesSuggestionFilter(film, "roc",
                AutoCompleteFilterMode.Contains, "Genre.Nom"),
            "Filtre « roc » matche le genre résolu « Rock »");
        Cadre.Verifier(!SearchBoxExtrait.MatchesSuggestionFilter(film, "jazz",
                AutoCompleteFilterMode.Contains, "Genre.Nom"),
            "Filtre « jazz » ne matche pas « Rock »");
        Cadre.Verifier(SearchBoxExtrait.MatchesSuggestionFilter(film, "ro",
                AutoCompleteFilterMode.StartsWith, "Genre.Nom"),
            "Mode StartsWith : « ro » matche « Rock »");
        Cadre.Verifier(!SearchBoxExtrait.MatchesSuggestionFilter(film, "ock",
                AutoCompleteFilterMode.StartsWith, "Genre.Nom"),
            "Mode StartsWith : « ock » ne matche pas « Rock »");
    }

    public static void Test_SearchBox_GetterQuiLeve()
    {
        var piege = new Film { Titre = "Piégé" };
        var sain = new Film { Titre = "Sain", Genre = new Genre { Nom = "Rock" } };
        // Aucun crash, texte vide pour l'item piégé.
        Cadre.VerifierEgal("", SearchBoxExtrait.GetSuggestionText(piege, "Explose"),
            "Getter qui lève : texte vide, pas de crash");
        Cadre.Verifier(!SearchBoxExtrait.MatchesSuggestionFilter(piege, "roc",
                AutoCompleteFilterMode.Contains, "Explose"),
            "Item piégé : aucun match, pas de crash");
        Cadre.Verifier(SearchBoxExtrait.MatchesSuggestionFilter(sain, "roc",
                AutoCompleteFilterMode.Contains, "Genre.Nom"),
            "L'item sain suivant filtre toujours (le filtrage n'est pas cassé)");
        Cadre.VerifierEgal("", SearchBoxExtrait.GetSuggestionText(null, "Genre.Nom"),
            "Item null : texte vide");
        Cadre.VerifierEgal("Sain", SearchBoxExtrait.GetSuggestionText(sain, null),
            "Sans DisplayMemberPath : ToString de l'item");
        Cadre.VerifierEgal("", SearchBoxExtrait.GetSuggestionText(sain, "Chemin.Inexistant"),
            "Chemin inexistant : texte vide, pas de crash");
    }

    public static void Test_SearchBox_IndexeurEtDictionnaire()
    {
        var film = new Film
        {
            Titre = "Dune",
            Notes = new Dictionary<string, string> { ["public"] = "chef-d'oeuvre" },
        };
        Cadre.VerifierEgal("chef-d'oeuvre", SearchBoxExtrait.GetSuggestionText(film, "Notes[public]"),
            "Indexeur dictionnaire « Notes[public] » résolu");
        Cadre.VerifierEgal("", SearchBoxExtrait.GetSuggestionText(film, "Notes[absent]"),
            "Clé absente : texte vide");
        var liste = new List<string> { "alpha", "beta" };
        Cadre.VerifierEgal("beta", SearchBoxExtrait.GetSuggestionText(liste, "[1]"),
            "Indexeur de liste « [1] » résolu");
        Cadre.VerifierEgal("", SearchBoxExtrait.GetSuggestionText(liste, "[99]"),
            "Index hors limites : texte vide, pas de crash");
    }

    public static void Test_SearchBox_MemeResolutionQueCombo()
    {
        // RA5.8 : SearchBox, AutoComplete et ComboBox résolvent les
        // chemins de la même façon (GetPathValue partagé).
        var film = new Film { Titre = "Dune", Genre = new Genre { Nom = "Rock" } };
        foreach (string chemin in new[] { "Genre.Nom", "Titre", "Explose", "Genre.Absent", "" })
        {
            string search = SearchBoxExtrait.GetSuggestionText(film, chemin);
            string auto = AutoCompleteExtrait.GetDisplayText(film, chemin);
            string combo = ComboSyncSim.GetDisplayText(film, chemin);
            Cadre.Verifier(search == auto && auto == combo,
                $"Chemin « {chemin} » : SearchBox=[{search}] AutoComplete=[{auto}] ComboBox=[{combo}] (attendu identiques)");
        }
    }
}
