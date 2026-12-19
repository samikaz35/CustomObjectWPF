using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// ThemeManager — registre, bascules et événement (re-vérification
/// adverse HORM-08 + thèmes, 2026-12-06). Extraction verbatim des
/// méthodes Core + Apply (voir extraire.py, section 27) : pinceaux
/// remplacés par des chaînes, branche sans Application (la console
/// n'a pas de Dispatcher). Le dictionnaire fusionné, le transfert
/// inter-thread et l'indépendance des pinceaux non gelés sont
/// prouvés sous Windows (THM-01, HORM-08, THM-02).
///
/// État statique partagé entre tests : chaque test nettoie ses
/// thèmes (noms préfixés Tst) et réapplique Light en finally.
/// Les tests Z* (réentrance) tournent en dernier : sur le code
/// d'avant correctif, ils avortent le processus (récursion
/// infinie de l'événement) — c'est la preuve du trou.
/// </summary>
public static class TestsThemeManager
{
    private static void Nettoyer(params string[] noms)
    {
        foreach (string nom in noms) ThemeManagerExtrait.UnregisterTheme(nom);
        ThemeManagerExtrait.ApplyTheme("Light");
    }

    public static void Test_Theme_InconnuNullCasseCanonique()
    {
        ThemeManagerExtrait.ApplyTheme("Light");
        Cadre.Verifier(!ThemeManagerExtrait.ApplyTheme("TstInexistant"),
            "ApplyTheme(nom inconnu) devrait rendre faux");
        Cadre.VerifierEgal("Light", ThemeManagerExtrait.CurrentName,
            "thème inconnu : CurrentName inchangé");
        Cadre.Verifier(!ThemeManagerExtrait.ApplyTheme((string)null!),
            "ApplyTheme(null) devrait rendre faux, sans exception");
        Cadre.Verifier(!ThemeManagerExtrait.ApplyTheme("   "),
            "ApplyTheme(espaces) devrait rendre faux");
        Cadre.Verifier(ThemeManagerExtrait.ApplyTheme("dArK"),
            "ApplyTheme insensible à la casse devrait réussir");
        Cadre.VerifierEgal("Dark", ThemeManagerExtrait.CurrentName,
            "CurrentName canonique (casse du registre), pas celle de l'appelant");
        Nettoyer();
    }

    public static void Test_Theme_ArgumentsNull()
    {
        bool leve = false;
        try { ThemeManagerExtrait.ApplyTheme((Theme)null!); }
        catch (ArgumentNullException) { leve = true; }
        Cadre.Verifier(leve, "ApplyTheme((Theme)null) devrait lever ArgumentNullException");
        leve = false;
        try { ThemeManagerExtrait.RegisterTheme("", new Theme()); }
        catch (ArgumentException) { leve = true; }
        Cadre.Verifier(leve, "RegisterTheme(nom vide) devrait lever ArgumentException");
        leve = false;
        try { ThemeManagerExtrait.RegisterTheme("TstNull", null!); }
        catch (ArgumentNullException) { leve = true; }
        Cadre.Verifier(leve, "RegisterTheme(thème null) devrait lever ArgumentNullException");
        Cadre.Verifier(ThemeManagerExtrait.CloneTheme("TstInexistant") == null,
            "CloneTheme(inconnu) devrait rendre null");
        Cadre.Verifier(ThemeManagerExtrait.CloneTheme(null!) == null,
            "CloneTheme(null) devrait rendre null, sans exception");
        Cadre.Verifier(!ThemeManagerExtrait.UnregisterTheme("Light"),
            "UnregisterTheme(Light) devrait refuser (thème fourni)");
        Cadre.Verifier(!ThemeManagerExtrait.UnregisterTheme("TstInexistant"),
            "UnregisterTheme(inconnu) devrait rendre faux");
        Cadre.Verifier(!ThemeManagerExtrait.UnregisterTheme(null!),
            "UnregisterTheme(null) devrait rendre faux, sans exception");
        Nettoyer();
    }

    public static void Test_Theme_CloneApresBasculeEtCollision()
    {
        ThemeManagerExtrait.ApplyTheme("Dark");
        Theme? clone = ThemeManagerExtrait.CloneTheme("dark");
        Cadre.Verifier(clone != null, "CloneTheme(\"dark\") null");
        Cadre.VerifierEgal("Dark", clone!.Name, "le clone garde le Name d'origine");
        clone.Accent = "Magenta";
        Cadre.VerifierEgal("#FF00D1FF", ThemeManagerExtrait.Dark.Accent,
            "modifier le clone ne touche pas le thème enregistré");
        // ApplyTheme du clone non enregistré : Current = clone,
        // CurrentName = son Name ; CloneTheme relit le registre.
        ThemeManagerExtrait.ApplyTheme(clone);
        Cadre.Verifier(ReferenceEquals(clone, ThemeManagerExtrait.Current),
            "ApplyTheme(clone) : Current devrait être le clone");
        Cadre.VerifierEgal("Dark", ThemeManagerExtrait.CurrentName,
            "ApplyTheme(clone non enregistré) : CurrentName = Name du thème");
        Theme? relu = ThemeManagerExtrait.CloneTheme("Dark");
        Cadre.VerifierEgal("#FF00D1FF", relu!.Accent,
            "CloneTheme après bascule relit le thème enregistré, pas le clone actif");
        // Collision de nom : enregistrer le clone sous "Dark"
        // remplace l'instance fournie (le nom reste non retirable).
        ThemeManagerExtrait.RegisterTheme("Dark", clone);
        Cadre.Verifier(ReferenceEquals(clone, ThemeManagerExtrait.Themes["Dark"]),
            "RegisterTheme(\"Dark\", clone) devrait remplacer l'instance enregistrée");
        Cadre.Verifier(!ThemeManagerExtrait.UnregisterTheme("Dark"),
            "le nom intégré Dark reste non retirable après remplacement");
        ThemeManagerExtrait.RegisterTheme("Dark", ThemeManagerExtrait.Dark);
        Nettoyer();
    }

    public static void Test_Theme_RegisterRemplaceActif()
    {
        var t1 = new Theme { Name = "TstRemplace", Accent = "Rouge" };
        var t2 = new Theme { Name = "TstRemplace", Accent = "Vert" };
        int evenements = 0;
        void Compter(object? s, ThemeChangedEventArgs e) => evenements++;
        ThemeManagerExtrait.ThemeChanged += Compter;
        try
        {
            ThemeManagerExtrait.RegisterTheme("TstRemplace", t1);
            ThemeManagerExtrait.ApplyTheme("TstRemplace");
            int avant = evenements;
            ThemeManagerExtrait.RegisterTheme("TstRemplace", t2);
            Cadre.Verifier(ReferenceEquals(t2, ThemeManagerExtrait.Current),
                "remplacer le thème actif devrait appliquer le nouveau tout de suite (W15)");
            Cadre.Verifier(evenements > avant,
                "remplacer le thème actif devrait lever ThemeChanged");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= Compter;
            Nettoyer("TstRemplace");
        }
    }

    public static void Test_Theme_UnregisterActifRetombeLight()
    {
        var t = new Theme { Name = "TstRetrait" };
        ThemeManagerExtrait.RegisterTheme("TstRetrait", t);
        ThemeManagerExtrait.ApplyTheme("TstRetrait");
        Cadre.Verifier(ThemeManagerExtrait.UnregisterTheme("TstRetrait"),
            "UnregisterTheme du thème actif devrait réussir");
        Cadre.VerifierEgal("Light", ThemeManagerExtrait.CurrentName,
            "retirer le thème actif retombe sur Light (W15)");
        Cadre.Verifier(ReferenceEquals(ThemeManagerExtrait.Light, ThemeManagerExtrait.Current),
            "retrait de l'actif : Current devrait être Light");
        Nettoyer();
    }

    public static void Test_Theme_UnregisterCloneActifReste()
    {
        var t = new Theme { Name = "TstCloneActif", Accent = "Bleu" };
        ThemeManagerExtrait.RegisterTheme("TstCloneActif", t);
        Theme clone = ThemeManagerExtrait.CloneTheme("TstCloneActif")!;
        ThemeManagerExtrait.ApplyTheme(clone);
        Cadre.Verifier(ReferenceEquals(clone, ThemeManagerExtrait.Current),
            "précondition : le clone est actif");
        Cadre.Verifier(ThemeManagerExtrait.UnregisterTheme("TstCloneActif"),
            "retirer le nom enregistré devrait réussir");
        Cadre.Verifier(ReferenceEquals(clone, ThemeManagerExtrait.Current),
            "retirer le nom ne doit pas éjecter le clone actif (instance différente du registre)");
        Nettoyer();
    }

    public static void Test_Theme_DeuxNomsMemeTheme()
    {
        var t = new Theme { Name = "TstAlias" };
        ThemeManagerExtrait.RegisterTheme("TstAliasA", t);
        ThemeManagerExtrait.RegisterTheme("TstAliasB", t);
        ThemeManagerExtrait.ApplyTheme("TstAliasA");
        int evenements = 0;
        void Compter(object? s, ThemeChangedEventArgs e) => evenements++;
        ThemeManagerExtrait.ThemeChanged += Compter;
        try
        {
            Cadre.Verifier(ThemeManagerExtrait.UnregisterTheme("TstAliasA"),
                "retrait du premier alias");
            Cadre.Verifier(ReferenceEquals(t, ThemeManagerExtrait.Current),
                "le thème reste actif sous son autre nom");
            Cadre.VerifierEgal("TstAliasB", ThemeManagerExtrait.CurrentName,
                "CurrentName prend l'autre nom d'enregistrement");
            Cadre.VerifierEgal(0, evenements,
                "aucun ThemeChanged : le thème n'a pas changé, seul son nom a bougé");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= Compter;
            Nettoyer("TstAliasA", "TstAliasB");
        }
    }

    public static void Test_Theme_ThemesInstantane()
    {
        var instantane = ThemeManagerExtrait.Themes;
        ThemeManagerExtrait.RegisterTheme("TstInstantane", new Theme { Name = "TstInstantane" });
        Cadre.Verifier(!instantane.ContainsKey("TstInstantane")
            && ThemeManagerExtrait.Themes.ContainsKey("TstInstantane"),
            "l'instantané Themes ne doit pas refléter un enregistrement ultérieur");
        Nettoyer("TstInstantane");
    }

    public static void Test_Theme_Rafale100()
    {
        int evenements = 0;
        void Compter(object? s, ThemeChangedEventArgs e) => evenements++;
        ThemeManagerExtrait.ThemeChanged += Compter;
        try
        {
            for (int i = 0; i < 100; i++)
                ThemeManagerExtrait.ApplyTheme(i % 2 == 0 ? "Dark" : "Light");
            Cadre.VerifierEgal(100, evenements, "100 bascules alternées = 100 ThemeChanged");
            Cadre.VerifierEgal("Light", ThemeManagerExtrait.CurrentName,
                "rafale 100 : thème final = dernier appliqué");
            Cadre.VerifierEgal(9, ThemeManagerExtrait.Themes.Count,
                "rafale 100 : le registre ne gonfle pas (9 thèmes fournis)");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= Compter;
            Nettoyer();
        }
    }

    public static void Test_Theme_HandlerQuiLeve()
    {
        ThemeManagerExtrait.ApplyTheme("Light");
        int secondRecu = 0;
        void Fautif(object? s, ThemeChangedEventArgs e) =>
            throw new InvalidOperationException("handler fautif (test)");
        void Second(object? s, ThemeChangedEventArgs e) => secondRecu++;
        ThemeManagerExtrait.ThemeChanged += Fautif;
        ThemeManagerExtrait.ThemeChanged += Second;
        try
        {
            bool leve = false;
            try { ThemeManagerExtrait.ApplyTheme("Dark"); }
            catch (InvalidOperationException) { leve = true; }
            Cadre.Verifier(leve, "l'exception du handler devrait remonter à l'appelant");
            Cadre.VerifierEgal(1, secondRecu,
                "le second handler devrait recevoir l'événement malgré le premier qui lève");
            Cadre.VerifierEgal("Dark", ThemeManagerExtrait.CurrentName,
                "état cohérent après handler fautif : le thème est appliqué");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= Fautif;
            ThemeManagerExtrait.ThemeChanged -= Second;
            Nettoyer();
        }
    }

    public static void Test_Z_ReentrantMemeTheme()
    {
        // Handler idempotent réaliste : « s'assurer que Dark est
        // actif ». Avant correctif : Apply repose le même thème,
        // ThemeChanged repart, récursion infinie -> StackOverflow
        // (avortement du processus). Après : la demande imbriquée
        // du thème en cours d'annonce est un no-op.
        int evenements = 0;
        void Assurer(object? s, ThemeChangedEventArgs e)
        {
            evenements++;
            ThemeManagerExtrait.ApplyTheme(e.Name ?? "Dark");
        }
        ThemeManagerExtrait.ThemeChanged += Assurer;
        try
        {
            ThemeManagerExtrait.ApplyTheme("Dark");
            Cadre.VerifierEgal(1, evenements,
                "réappliquer le thème en cours d'annonce ne doit pas relancer l'événement");
            Cadre.VerifierEgal("Dark", ThemeManagerExtrait.CurrentName,
                "réentrance même thème : état final Dark");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= Assurer;
            Nettoyer();
        }
    }

    public static void Test_Z_ReentrantAutreTheme()
    {
        // Handler qui rebascule une fois vers un autre thème : la
        // demande imbriquée est mise en file, tous les handlers
        // voient d'abord l'événement Dark (Current encore Dark),
        // puis Green est appliqué et annoncé.
        var journal = new List<string>();
        bool rebascule = false;
        void Rebasculeur(object? s, ThemeChangedEventArgs e)
        {
            journal.Add($"rebasculeur:{e.Name}");
            if (!rebascule && e.Name == "Dark")
            {
                rebascule = true;
                ThemeManagerExtrait.ApplyTheme("Green");
            }
        }
        void Observateur(object? s, ThemeChangedEventArgs e) =>
            journal.Add($"observateur:{e.Name}:Current={ThemeManagerExtrait.CurrentName}");
        ThemeManagerExtrait.ThemeChanged += Rebasculeur;
        ThemeManagerExtrait.ThemeChanged += Observateur;
        try
        {
            ThemeManagerExtrait.ApplyTheme("Dark");
            Cadre.VerifierEgal("Green", ThemeManagerExtrait.CurrentName,
                "réentrance autre thème : le thème imbriqué finit appliqué");
            Cadre.VerifierEgal("observateur:Dark:Current=Dark", journal[1],
                "l'observateur voit l'événement Dark avant l'application de Green (file, pas récursion)");
            Cadre.VerifierEgal("observateur:Green:Current=Green", journal[3],
                "Green est annoncé après Dark, Current déjà à jour");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= Rebasculeur;
            ThemeManagerExtrait.ThemeChanged -= Observateur;
            Nettoyer();
        }
    }

    public static void Test_Z_PingPongBorne()
    {
        // Handler pathologique : bascule Dark<->Light à chaque
        // événement. Avant correctif : StackOverflow. Après : la
        // file de réentrance est bornée, ApplyTheme rend la main.
        int evenements = 0;
        void PingPong(object? s, ThemeChangedEventArgs e)
        {
            evenements++;
            ThemeManagerExtrait.ApplyTheme(e.Name == "Dark" ? "Light" : "Dark");
        }
        ThemeManagerExtrait.ThemeChanged += PingPong;
        try
        {
            ThemeManagerExtrait.ApplyTheme("Dark");
            Cadre.Verifier(evenements <= 101,
                $"ping-pong : {evenements} événements, la borne de réentrance (100) devrait couper la boucle");
            Cadre.Verifier(ThemeManagerExtrait.CurrentName is "Dark" or "Light",
                "ping-pong borné : état final cohérent (Dark ou Light)");
        }
        finally
        {
            ThemeManagerExtrait.ThemeChanged -= PingPong;
            Nettoyer();
        }
    }

    public static void Test_Theme_CanalInterpoleLineaire()
    {
        // v0.2.2 (demande Samuel : calcul RGB réparti
        // équitablement) : pas égaux à ±1 d'arrondi, bornes
        // hostiles contenues. 255 -> 33 en 4 quarts : pas 55-56.
        Cadre.VerifierEgal((byte)255, ThemeManagerExtrait.CanalInterpole(255, -222, 0),
            "CanalInterpole p=0 = départ");
        Cadre.VerifierEgal((byte)200, ThemeManagerExtrait.CanalInterpole(255, -222, 0.25),
            "CanalInterpole p=0.25");
        Cadre.VerifierEgal((byte)144, ThemeManagerExtrait.CanalInterpole(255, -222, 0.5),
            "CanalInterpole p=0.5");
        Cadre.VerifierEgal((byte)88, ThemeManagerExtrait.CanalInterpole(255, -222, 0.75),
            "CanalInterpole p=0.75 (arrondi bancaire 88.5 -> 88)");
        Cadre.VerifierEgal((byte)33, ThemeManagerExtrait.CanalInterpole(255, -222, 1),
            "CanalInterpole p=1 = arrivée");
        Cadre.VerifierEgal((byte)255, ThemeManagerExtrait.CanalInterpole(255, -222, double.NaN),
            "CanalInterpole NaN = départ");
        Cadre.VerifierEgal((byte)255, ThemeManagerExtrait.CanalInterpole(255, -222, -1),
            "CanalInterpole négatif = départ");
        Cadre.VerifierEgal((byte)33, ThemeManagerExtrait.CanalInterpole(255, -222, 2),
            "CanalInterpole > 1 = arrivée");
    }
}
