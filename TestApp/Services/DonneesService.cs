using System.IO;
using System.Text.Json;
using System.Windows.Media;
using CustomObjectWPF.Model;
using MesFilms.Models;

namespace MesFilms.Services;

/// <summary>
/// Les données de l'application : la liste des films et les
/// paramètres, sauvegardés dans donnees.json à côté de l'exécutable.
/// Classe statique simple : les pages lisent et écrivent directement.
/// </summary>
public static class DonneesService
{
    /// <summary>Tous les films enregistrés.</summary>
    public static List<Film> Films { get; set; } = new();

    /// <summary>Les réglages de l'application.</summary>
    public static Parametres Parametres { get; set; } = new();

    /// <summary>Le nom de l'utilisateur connecté (posé par le login).</summary>
    public static string Utilisateur { get; set; } = "";

    // Forme du fichier donnees.json : les films + les paramètres.
    private class FichierDonnees
    {
        public List<Film> Films { get; set; } = new();
        public Parametres Parametres { get; set; } = new();
    }

    private static string CheminFichier =>
        Path.Combine(AppContext.BaseDirectory, "donnees.json");

    /// <summary>
    /// Charge donnees.json. Fichier absent ou illisible : on sème les
    /// exemples (premier lancement).
    /// </summary>
    public static void Charger()
    {
        try
        {
            if (File.Exists(CheminFichier))
            {
                string json = File.ReadAllText(CheminFichier);
                FichierDonnees? fichier = JsonSerializer.Deserialize<FichierDonnees>(json);
                if (fichier != null)
                {
                    Films = fichier.Films ?? new();
                    Parametres = fichier.Parametres ?? new();
                    return;
                }
            }
        }
        catch
        {
            // Fichier illisible : on repart des exemples ci-dessous.
        }

        SemerExemples();
    }

    /// <summary>Écrit donnees.json (films + paramètres). Échec silencieux.</summary>
    public static void Sauvegarder()
    {
        try
        {
            FichierDonnees fichier = new FichierDonnees
            {
                Films = Films,
                Parametres = Parametres
            };
            string json = JsonSerializer.Serialize(fichier, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(CheminFichier, json);
        }
        catch
        {
            // On ne bloque pas l'utilisateur pour un échec d'écriture.
        }
    }

    /// <summary>
    /// Applique le thème selon les paramètres : clair ou sombre, avec
    /// la couleur d'accent personnalisée si elle est choisie (thème
    /// « Personnalisé » : les pinceaux du thème de base, accent remplacé).
    /// </summary>
    public static void AppliquerTheme()
    {
        if (!string.IsNullOrWhiteSpace(Parametres.CouleurAccent))
        {
            try
            {
                Color accent = (Color)ColorConverter.ConvertFromString(Parametres.CouleurAccent);

                // CloneTheme (v56) : une copie du thème de base à
                // personnaliser, au lieu de recopier les 10 pinceaux.
                Theme? personnalise = ThemeManager.CloneTheme(Parametres.ThemeSombre ? "Dark" : "Light");
                if (personnalise != null)
                {
                    personnalise.Name = "Personnalisé";
                    personnalise.Accent = new SolidColorBrush(accent);

                    ThemeManager.RegisterTheme("Personnalisé", personnalise);
                    ThemeManager.ApplyTheme("Personnalisé");
                    return;
                }
            }
            catch
            {
                // Couleur illisible : on retombe sur le thème de base.
            }
        }

        ThemeManager.ApplyTheme(Parametres.ThemeSombre ? "Dark" : "Light");
    }

    /// <summary>
    /// Les genres proposés partout dans l'app (chips, ComboBox de
    /// filtres, ComboBox de la fiche) : une seule liste canonique,
    /// sinon les chips statiques et les listes en code divergent.
    /// </summary>
    // « Drame; comédie » (v57) : un genre hybride réaliste dont
    // le point-virgule exerce l'échappement DataHelper de bout
    // en bout — le chip correspondant écrit Data="genre=Drame\;
    // comédie" en XAML, et GetDataValue relit « Drame; comédie »
    // entier (avant la v57, le « ; » coupait la valeur et le
    // filtre ne trouvait rien). Voir NOTES-TEST.md, section v57.
    public static readonly List<string> GenresFixes = new()
    {
        "Fantastique", "Crime", "Comédie", "Science-fiction",
        "Romance", "Animation", "Drame", "Drame; comédie", "Thriller"
    };

    /// <summary>Les réalisateurs distincts des films, triés.</summary>
    public static List<string> Realisateurs()
    {
        return Films
            .Select(f => f.Realisateur)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .OrderBy(r => r)
            .ToList();
    }

    /// <summary>
    /// Sème les 12 films d'exemple, puis sauvegarde. Les
    /// paramètres gardent leurs valeurs (réinitialiser les données
    /// ne réinitialise pas les préférences). Appelé au premier
    /// lancement (pas de fichier) et par le bouton Réinitialiser.
    /// </summary>
    public static void SemerExemples()
    {
        Films = new List<Film>
        {
            new Film
            {
                Id = 1, Titre = "Le Seigneur des anneaux : La Communauté de l'anneau", Genre = "Fantastique", Realisateur = "Peter Jackson",
                Annee = 2001, DureeMinutes = 178, Note = 5, Vu = true, DateSortie = new DateTime(2001, 12, 19),
                Tags = new() { "Elijah Wood", "Ian McKellen" },
                Critique = @"## Un voyage inoubliable

Le début d'une **trilogie légendaire**, fidèle au livre de Tolkien.

- Paysages de Nouvelle-Zélande magnifiques
- Ian McKellen parfait en Gandalf
- Une bande-son qui reste en tête"
            },
            new Film
            {
                Id = 2, Titre = "Pulp Fiction", Genre = "Crime", Realisateur = "Quentin Tarantino",
                Annee = 1994, DureeMinutes = 154, Note = 4.5, Vu = true, DateSortie = new DateTime(1994, 10, 14),
                Tags = new() { "John Travolta", "Samuel L. Jackson" },
                Critique = @"## Le style Tarantino

Des dialogues **cultes** et une structure éclatée qui fonctionne à merveille.

- Samuel L. Jackson au sommet
- Chaque scène est un petit film
- À revoir au moins une fois par année"
            },
            new Film
            {
                Id = 3, Titre = "Amélie", Genre = "Comédie", Realisateur = "Jean-Pierre Jeunet",
                Annee = 2001, DureeMinutes = 122, Note = 4, Vu = true, DateSortie = new DateTime(2001, 4, 25),
                Tags = new() { "Audrey Tautou" },
                Critique = @"## Un conte parisien

Un film **doux et inventif**, plein de petits bonheurs du quotidien.

- Audrey Tautou charmante
- Une photographie colorée superbe
- La musique de Yann Tiersen"
            },
            new Film
            {
                Id = 4, Titre = "Inception", Genre = "Science-fiction", Realisateur = "Christopher Nolan",
                Annee = 2010, DureeMinutes = 148, Note = 4.5, Vu = true, DateSortie = new DateTime(2010, 7, 16),
                Tags = new() { "Leonardo DiCaprio" },
                Critique = @"## Des rêves dans des rêves

Un casse-tête **brillant** qui demande toute notre attention.

- Des effets visuels renversants
- La fin laisse planer le doute
- À revoir pour tout saisir"
            },
            new Film
            {
                Id = 5, Titre = "Matrix", Genre = "Science-fiction", Realisateur = "Wachowski",
                Annee = 1999, DureeMinutes = 136, Note = 5, Vu = true, DateSortie = new DateTime(1999, 3, 31),
                Tags = new() { "Keanu Reeves" },
                Critique = @"## La pilule rouge

Le film qui a **changé le cinéma d'action** pour toujours.

- Le bullet time, une révolution
- Une histoire qui fait réfléchir
- Keanu Reeves parfait en Neo"
            },
            new Film
            {
                Id = 6, Titre = "Titanic", Genre = "Romance", Realisateur = "James Cameron",
                Annee = 1997, DureeMinutes = 194, Note = 3.5, Vu = false, DateSortie = new DateTime(1997, 12, 19),
                Tags = new() { "Leonardo DiCaprio", "Kate Winslet" },
                Critique = @"## Un naufrage grandiose

Une romance **classique** portée par des effets spectaculaires.

- La reconstitution du navire est impressionnante
- Un peu long par moments
- La fin reste touchante"
            },
            new Film
            {
                Id = 7, Titre = "Le Parrain", Genre = "Crime", Realisateur = "Francis Ford Coppola",
                Annee = 1972, DureeMinutes = 175, Note = 5, Vu = true, DateSortie = new DateTime(1972, 3, 24),
                Tags = new() { "Marlon Brando", "Al Pacino" },
                Critique = @"## Le chef-d'œuvre du crime

Une saga familiale **magistrale**, sombre et élégante.

- Marlon Brando inoubliable
- Al Pacino en pleine ascension
- Chaque plan est une peinture"
            },
            new Film
            {
                Id = 8, Titre = "Toy Story", Genre = "Animation", Realisateur = "John Lasseter",
                Annee = 1995, DureeMinutes = 81, Note = 4, Vu = true, DateSortie = new DateTime(1995, 11, 22),
                Tags = new() { "Tom Hanks" },
                Critique = @"## Vers l'infini et au-delà

Le premier film **entièrement en images de synthèse**, et il tient toujours.

- Woody et Buzz, un duo parfait
- Drôle pour les enfants comme les adultes
- Une histoire simple et touchante"
            },
            new Film
            {
                Id = 9, Titre = "Parasite", Genre = "Drame", Realisateur = "Bong Joon-ho",
                Annee = 2019, DureeMinutes = 132, Note = 4.5, Vu = false, DateSortie = new DateTime(2019, 5, 30),
                Tags = new() { "Song Kang-ho" },
                Critique = @"## Une critique sociale acérée

Un film **imprévisible**, drôle puis glaçant.

- Un scénario qui surprend sans cesse
- La maison comme personnage à part entière
- Mérite toutes ses récompenses"
            },
            new Film
            {
                Id = 10, Titre = "Dune", Genre = "Science-fiction", Realisateur = "Denis Villeneuve",
                Annee = 2021, DureeMinutes = 155, Note = 4, Vu = true, DateSortie = new DateTime(2021, 10, 22),
                Tags = new() { "Timothée Chalamet" },
                Critique = @"## Le désert d'Arrakis

Une adaptation **visuellement grandiose** du roman de Frank Herbert.

- Des images à couper le souffle
- Une bande-son puissante
- On attend la suite avec impatience"
            },
            new Film
            {
                Id = 11, Titre = "Intouchables", Genre = "Drame; comédie", Realisateur = "Olivier Nakache",
                Annee = 2011, DureeMinutes = 112, Note = 4.5, Vu = true, DateSortie = new DateTime(2011, 11, 2),
                Tags = new() { "François Cluzet", "Omar Sy" },
                Critique = @"## Une amitié improbable

Un duo **attachant** et un humour qui fait du bien.

- Omar Sy rayonnant
- Des moments émouvants sans lourdeur
- Le film feel-good par excellence"
            },
            new Film
            {
                Id = 12, Titre = "Le Silence des agneaux", Genre = "Thriller", Realisateur = "Jonathan Demme",
                Annee = 1991, DureeMinutes = 118, Note = 3, Vu = false, DateSortie = new DateTime(1991, 2, 14),
                Tags = new() { "Jodie Foster", "Anthony Hopkins" },
                Critique = @"## Un thriller glaçant

Le face-à-face entre Clarice et Hannibal Lecter est **inoubliable**.

- Anthony Hopkins terrifiant
- Une tension constante
- À éviter seul le soir"
            }
        };

        Sauvegarder();
    }
}
