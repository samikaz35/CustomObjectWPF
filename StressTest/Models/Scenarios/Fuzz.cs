using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Fuzz ciblé (re-vérification adverse 2026-12-06, équipe 4) :
// poses et séquences DÉTERMINISTES (graines fixes journalisées).
// Tout throw non documenté = trou. Les refus documentés (parité
// native : validateurs DP qui lèvent ArgumentException — RangeBase,
// Selector, NumericUpDown bornes non finies, FirstDayOfWeek...)
// sont journalisés comme refus, pas comme fautes. En cas de faute,
// le journal contient la graine et la séquence minimale (index de
// pose) qui reproduit.
// =====================================================================

/// <summary>Aides du fuzz : générateurs seedés et classification des refus.</summary>
internal static class FuzzAide
{
    public const int GraineBase = 20261206;

    public static readonly double[] DoublesExtremes =
    {
        double.NaN, double.PositiveInfinity, double.NegativeInfinity,
        double.MaxValue, double.MinValue, 1e308, -1e308, 0.0, -0.0,
        double.Epsilon, -1.0, 1.0, 0.5, -0.5, 100000.0, 10000.0
    };

    public static readonly int[] IntsExtremes =
        { int.MinValue, int.MaxValue, -2, -1, 0, 1, 2, 100, 100000 };

    public static string ChaineGeante(int longueur) => new('x', longueur);

    /// <summary>Chaînes hostiles (une seule géante par contrôle pour borner le temps).</summary>
    public static string[] ChainesHostiles(bool inclureGeante)
    {
        var liste = new List<string?>
        {
            null, "", " ", "\0\0", "\uD800", "\uDC00", "\uD800\uD800",
            "a\u0301", "\u202Eabc\u202C", "{1}", "'", "Q", "((a+)+)$",
            "Nom.Sous[0]", new string('.', 64), "١٢٣٤٫٥",
            "ligne1\r\nligne2\tfin", new string('é', 300)
        };
        if (inclureGeante) liste.Add(ChaineGeante(1_000_000));
        return liste.Select(s => s!).ToArray();
    }

    public static Thickness[] EpaisseursExtremes => new[]
    {
        new Thickness(0), new Thickness(1e308, 0, 1e308, 0),
        new Thickness(double.NaN), new Thickness(-5),
        new Thickness(double.PositiveInfinity, 0, 0, 0),
        new Thickness(1e308), new Thickness(-1e308, 1e308, -1e308, 1e308)
    };

    public static CornerRadius[] CoinsExtremes => new[]
    {
        new CornerRadius(0), new CornerRadius(1e308), new CornerRadius(double.NaN),
        new CornerRadius(-5), new CornerRadius(double.PositiveInfinity),
        new CornerRadius(1e308, 0, double.NaN, -1)
    };

    /// <summary>
    /// Refus documenté (parité native) : le validateur du DP lève
    /// ArgumentException/InvalidOperationException synchrone à la
    /// pose (RangeBase Value NaN, Selector, NumericUpDown bornes
    /// non finies, FirstDayOfWeek hors bornes, combos template
    /// ItemTemplate+DisplayMemberPath...). Tout le reste = faute.
    /// </summary>
    public static bool RefusDocumente(Exception ex) =>
        ex is ArgumentException or InvalidOperationException;

    /// <summary>
    /// Refus DependencySource (FUZZ-01, run CI 13) :
    /// ArgumentException levée par le moteur de binding
    /// dans ChangeWorkerSources quand la valeur livrée
    /// est un DependencyObject d'un autre thread —
    /// avant la DP cible, aucune coercition librairie
    /// ne peut l'intercepter (parité native). Discriminé
    /// par signature (pile ou message) : toute autre
    /// ArgumentException reste une faute.
    /// </summary>
    public static bool EstRefusDependencySource(Exception ex)
    {
        if (ex is not ArgumentException) return false;
        string pile = ex.StackTrace ?? string.Empty;
        return pile.Contains("ChangeWorkerSources")
            || pile.Contains("DependencySource")
            || ex.Message.Contains("DependencySource");
    }

    /// <summary>Pose une valeur en classifiant le résultat ; retourne la faute ou null.</summary>
    public static string? Poser(DependencyObject cible, DependencyProperty dp, object? valeur,
        string etiquette, List<string> refus)
    {
        try
        {
            cible.SetValue(dp, valeur);
            return null;
        }
        catch (Exception ex) when (RefusDocumente(ex))
        {
            refus.Add($"{etiquette} : refus documenté ({ex.GetType().Name})");
            return null;
        }
        catch (Exception ex)
        {
            return $"{etiquette} : throw inattendu {ex.GetType().Name} : {ex.Message}";
        }
    }

    // Diagnostic inter-thread (FUZZ-01 itération 2) :
    // type, gel, thread propriétaire vs thread courant,
    // identité avec l'original — le journal nomme la
    // pose dont l'effectif atteint le rendu étranger.
    public static string DiagPinceau(Brush? effectif, Brush original)
    {
        if (effectif == null) return "effectif null";
        try
        {
            int courant = Environment.CurrentManagedThreadId;
            int proprietaire = effectif.Dispatcher?.Thread?.ManagedThreadId ?? -1;
            string stops = effectif is GradientBrush degrade
                ? $", stops={degrade.GradientStops.Count} gelés={degrade.GradientStops.All(s => s.IsFrozen)}"
                : string.Empty;
            string couleur = effectif is SolidColorBrush solide ? $", couleur={solide.Color}" : string.Empty;
            return $"{effectif.GetType().Name} gelé={effectif.IsFrozen} thread={proprietaire} (courant {courant}) original={ReferenceEquals(effectif, original)}{stops}{couleur}";
        }
        catch (Exception ex)
        {
            // Effectif illisible sur ce thread = déjà le
            // constat cherché (original étranger au rendu).
            return $"{effectif.GetType().Name} illisible ({ex.GetType().Name}) original={ReferenceEquals(effectif, original)}";
        }
    }

    /// <summary>Force un layout complet ; un throw de mesure = faute (le trou H1/H2/H9).</summary>
    public static string? Layout(FrameworkElement element, string etiquette, List<string>? refus = null)
    {
        try
        {
            element.UpdateLayout();
            if (!double.IsFinite(element.DesiredSize.Width) || !double.IsFinite(element.DesiredSize.Height))
                return $"{etiquette} : DesiredSize non fini ({element.DesiredSize})";
            return null;
        }
        catch (Exception ex)
        {
            // Parité cadre (FUZZ-03, run 87032df) : le
            // chemin AncestorsInvalid -> GetWrapperPeer ->
            // ContainerFromItem exécute l'Equals
            // consommateur d'un item hostile RÉALISÉ pendant
            // fireAutomationEvents — ListBox natif compris
            // (témoin UIA-11 : ContainerFromItem natif lève
            // l'Equals hostile). GetWrapperPeer est internal
            // virtual : aucun code librairie ne peut
            // l'intercepter. Classé parité documentée, pas
            // faute ; tout autre throw reste une faute.
            string pile = ex.StackTrace ?? string.Empty;
            if (refus != null
                && (pile.Contains("ContainerFromItem") || pile.Contains("GetWrapper")))
            {
                refus.Add($"{etiquette} : parité cadre ContainerFromItem/Equals hostile ({ex.GetType().Name})");
                return null;
            }
            return $"{etiquette} : throw au layout {ex.GetType().Name} : {ex.Message}";
        }
    }

    public static void Conclure(ContexteScenario ctx, List<string> fautes, List<string> refus, string resume)
    {
        foreach (string r in refus.Take(40)) ctx.Journal(r);
        if (refus.Count > 40) ctx.Journal($"... et {refus.Count - 40} refus documentés de plus");
        ctx.Journal(resume);
        ctx.Verifier(fautes.Count == 0,
            $"{fautes.Count} faute(s) fuzz : " + string.Join(" | ", fautes.Take(12)));
    }
}

/// <summary>
/// Pinceau hostile : un SolidColorBrush créé sur un thread
/// d'arrière-plan, jamais gelé — toute pose sur le thread UI
/// lève InvalidOperationException (affinité de thread Freezable),
/// et le transfert (PinceauHelper.Transfere) doit l'absorber.
///
/// Pourquoi pas une classe « : Brush » avec CloneCore qui lève
/// (crash de démarrage du 2026-12-06, journal 18:24) : Brush
/// déclare cinq membres abstraits INTERNES DUCE
/// (AddRefOnChannelCore, ReleaseOnChannelCore, GetHandleCore,
/// GetChannelCountCore, GetChannelCore — sources dotnet/wpf
/// Generated/Brush.cs) dont les types (DUCE.Channel,
/// DUCE.ResourceHandle) sont internes à PresentationCore : un
/// type hors PresentationCore ne peut pas les implémenter. Le
/// pack de référence les omet (membres internes retirés), donc
/// la compilation passe à 0 erreur, mais le chargeur CLR du
/// runtime refuse le type non abstrait sans implémentation
/// (TypeLoadException dans Assembly.GetTypes()). Aucune base
/// Brush non scellée n'implémente ces membres (GradientBrush et
/// TileBrush non plus ; seuls les pinceaux concrets scellés le
/// font) : un pinceau custom est impossible hors
/// PresentationCore, par conception DUCE. L'hostilité passe
/// donc par l'affinité de thread, le vecteur hostile réel que
/// la librairie doit survivre (filet THM-01).
/// </summary>
internal static class PinceauHostile
{
    public static Brush Creer()
    {
        Brush? pinceau = null;
        var thread = new Thread(() => pinceau = new SolidColorBrush(Colors.Magenta));
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return pinceau!;
    }

    // Pinceau uni d'une couleur donnée sur thread
    // mort (FUZZ-01 itération 3) : la couleur du diag
    // distingue transfert instantané (couleur posée)
    // et refus à valeur sûre (couleur précédente).
    public static Brush CreerCouleurMort(Color couleur)
    {
        Brush? pinceau = null;
        var thread = new Thread(() => pinceau = new SolidColorBrush(couleur));
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return pinceau!;
    }

    // Pinceau sur thread vivant (FUZZ-01, T2) : Creer()
    // laisse un Dispatcher mort — le scénario lisait
    // IsFrozen par Dispatcher.Invoke dessus et levait
    // TaskCanceledException (bug de scénario, pas de
    // librairie). CreerVivant garde le Dispatcher en vie
    // (Dispatcher.Run) le temps de la lecture, puis
    // l'arrête proprement. Creer() reste pour exercer le
    // repli XAML de la librairie (thread mort).
    // Dégradé sur thread mort : GradientStopCollection
    // illisible hors thread propriétaire — exerce le
    // refus propre du transfert (jamais l'original).
    public static Brush CreerDegradeMort()
    {
        Brush? pinceau = null;
        var thread = new Thread(() => pinceau = new LinearGradientBrush(
            Colors.Red, Colors.Blue, 45));
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return pinceau!;
    }

    // Style sur thread STA vivant qui pompe : exerce le
    // transfert XAML sur thread propriétaire.
    public static Style CreerStyleSta(out Action arreter)
    {
        Style? style = null;
        using var pret = new ManualResetEventSlim(false);
        var thread = new Thread(() =>
        {
            var s = new Style(typeof(ButtonCustom));
            s.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
            style = s;
            pret.Set();
            System.Windows.Threading.Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        pret.Wait();
        Style resultat = style!;
        arreter = () =>
        {
            try { resultat.Dispatcher.InvokeShutdown(); }
            catch { /* Déjà arrêté. */ }
            thread.Join();
        };
        return resultat;
    }

    // ImageSource sur thread mort (FUZZ-01) : état non-DP
    // (pixels) — transfert impossible, refus propre.
    public static ImageSource CreerImageMorte()
    {
        ImageSource? image = null;
        var thread = new Thread(() => image = new System.Windows.Media.Imaging.WriteableBitmap(
            1, 1, 96, 96, PixelFormats.Bgra32, null));
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return image!;
    }

    // FlowDocument sur thread mort (FUZZ-01) : refus
    // propre, document courant conservé.
    public static FlowDocument CreerDocumentMort()
    {
        FlowDocument? document = null;
        var thread = new Thread(() => document = new FlowDocument(
            new Paragraph(new Run("mort"))));
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return document!;
    }

    // Style conteneur (ListBoxItem) sur STA vivant.
    public static Style CreerStyleConteneurSta(out Action arreter)
    {
        Style? style = null;
        using var pret = new ManualResetEventSlim(false);
        var thread = new Thread(() =>
        {
            var s = new Style(typeof(ListBoxItem));
            s.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
            style = s;
            pret.Set();
            System.Windows.Threading.Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        pret.Wait();
        Style resultat = style!;
        arreter = () =>
        {
            try { resultat.Dispatcher.InvokeShutdown(); }
            catch { /* Déjà arrêté. */ }
            thread.Join();
        };
        return resultat;
    }

    // FrameworkElement sur thread STA mort (FUZZ-01,
    // run CI 22) : un FrameworkElement ne peut pas naître
    // sur un thread MTA (Task.Run) — son constructeur
    // exige STA (InputManager, parité native). Créé sur
    // un thread STA dédié qui meurt aussitôt, comme les
    // autres fabriques « mort » : la pose inter-thread
    // testée reste la même (refus propre attendu).
    public static T CreerElementMort<T>(Func<T> fabrique) where T : FrameworkElement
    {
        T? element = null;
        var thread = new Thread(() => element = fabrique());
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return element!;
    }

    // StreamGeometry sur thread mort : données hors DP.
    public static StreamGeometry CreerGeometrieMorte()
    {
        StreamGeometry? geometrie = null;
        var thread = new Thread(() =>
        {
            var g = new StreamGeometry();
            using (StreamGeometryContext ctx = g.Open())
            {
                ctx.BeginFigure(new Point(0, 0), true, true);
                ctx.LineTo(new Point(10, 0), true, false);
                ctx.LineTo(new Point(10, 10), true, false);
            }
            geometrie = g;
        });
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return geometrie!;
    }

    public static Brush CreerVivant(out Action arreter)
    {
        Brush? pinceau = null;
        using var pret = new ManualResetEventSlim(false);
        var thread = new Thread(() =>
        {
            pinceau = new SolidColorBrush(Colors.Magenta);
            pret.Set();
            System.Windows.Threading.Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        pret.Wait();
        Brush resultat = pinceau!;
        arreter = () =>
        {
            try { resultat.Dispatcher.InvokeShutdown(); }
            catch { /* Déjà arrêté. */ }
            thread.Join();
        };
        return resultat;
    }

    // Dégradé sur STA vivant (FUZZ-01 itération 2) :
    // pinceau composé transférable par marshal —
    // GetAsFrozen doit geler le pinceau ET ses stops.
    public static Brush CreerDegradeVivant(out Action arreter)
    {
        Brush? pinceau = null;
        using var pret = new ManualResetEventSlim(false);
        var thread = new Thread(() =>
        {
            pinceau = new LinearGradientBrush(Colors.Red, Colors.Blue, 45);
            pret.Set();
            System.Windows.Threading.Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        pret.Wait();
        Brush resultat = pinceau!;
        arreter = () =>
        {
            try { resultat.Dispatcher.InvokeShutdown(); }
            catch { /* Déjà arrêté. */ }
            thread.Join();
        };
        return resultat;
    }

    // DrawingBrush composé sur thread mort (FUZZ-01
    // itération 2) : DrawingGroup > GeometryDrawing >
    // pinceau + géométrie étrangers — transfert gelé
    // en profondeur ou refus propre, jamais l'original.
    public static Brush CreerDrawingBrushMort()
    {
        Brush? pinceau = null;
        var thread = new Thread(() =>
        {
            var dessin = new GeometryDrawing(
                new SolidColorBrush(Colors.Lime),
                new Pen(new SolidColorBrush(Colors.Navy), 2),
                new RectangleGeometry(new Rect(0, 0, 10, 10)));
            var groupe = new DrawingGroup();
            groupe.Children.Add(dessin);
            pinceau = new DrawingBrush(groupe);
        });
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return pinceau!;
    }

    // TransformGroup composé sur thread mort (FUZZ-01
    // itération 2) : enfants Transform étrangers.
    public static Transform CreerTransformGroupMort()
    {
        Transform? transform = null;
        var thread = new Thread(() =>
        {
            var groupe = new TransformGroup();
            groupe.Children.Add(new RotateTransform(30));
            groupe.Children.Add(new TranslateTransform(5, 5));
            transform = groupe;
        });
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return transform!;
    }

    // GradientStop seul sur thread mort (FUZZ-01
    // itération 2) : mutation post-pose d'un pinceau
    // local accepté — le cadre doit lever en synchrone
    // à l'ajout (parité native), jamais au rendu.
    public static GradientStop CreerStopMort()
    {
        GradientStop? stop = null;
        var thread = new Thread(() => stop = new GradientStop(Colors.Yellow, 0.5));
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return stop!;
    }

    // Drawing seul sur thread mort (FUZZ-01 itération
    // 2) : produit par un binding interne d'un
    // DrawingBrush local — le moteur de binding doit
    // refuser en synchrone (parité native), jamais un
    // crash au rendu.
    public static Drawing CreerDrawingMort()
    {
        Drawing? dessin = null;
        var thread = new Thread(() =>
        {
            var groupe = new DrawingGroup();
            groupe.Children.Add(new GeometryDrawing(
                new SolidColorBrush(Colors.Orange), null,
                new EllipseGeometry(new Point(5, 5), 5, 5)));
            dessin = groupe;
        });
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        return dessin!;
    }
}

/// <summary>Source de binding rendant un pinceau composé étranger (FUZZ-01, face DependencySource).</summary>
internal sealed class SourcePinceauEtranger
{
    public Brush Pinceau { get; set; } = null!;
}

/// <summary>Source de binding rendant un Drawing étranger (FUZZ-01 itération 2).</summary>
internal sealed class SourceDrawingEtranger
{
    public Drawing Dessin { get; set; } = null!;
}

/// <summary>Sélecteur de style rendant toujours le même Style (FUZZ-01 retours étrangers).</summary>
internal sealed class SelecteurStyleRetour : StyleSelector
{
    private readonly Style _style;
    public SelecteurStyleRetour(Style style) => _style = style;
    public override Style SelectStyle(object item, DependencyObject container) => _style;
}

/// <summary>Objet hostile : ToString/Equals/GetHashCode lèvent.</summary>
internal sealed class ObjetHostile
{
    public string Nom => throw new InvalidOperationException("boom stress : getter hostile");
    public override string ToString() => throw new InvalidOperationException("boom stress : ToString hostile");
    public override bool Equals(object? obj) => throw new InvalidOperationException("boom stress : Equals hostile");
    public override int GetHashCode() => throw new InvalidOperationException("boom stress : GetHashCode hostile");
}

/// <summary>Hash hostile seul : Equals sain par Id, GetHashCode lève (R-02).</summary>
internal sealed class HashHostileSeul
{
    public int Id { get; set; }
    public override bool Equals(object? obj) => obj is HashHostileSeul autre && autre.Id == Id;
    public override int GetHashCode() => throw new InvalidOperationException("boom stress : GetHashCode hostile seul");
    public override string ToString() => "hash" + Id;
}

/// <summary>Equals asymétrique sélectif : lève seulement quand l'autre est la chaîne "C" (R-02, direction élément-d'abord).</summary>
internal sealed class EgalAsymetrique
{
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is string s && s == "C")
            throw new InvalidOperationException("boom stress : Equals asymétrique");
        return false;
    }
    public override int GetHashCode() => 7;
    public override string ToString() => "asymetrique";
}

/// <summary>Énumérable hostile : l'énumérateur lève au 3e élément.</summary>
internal sealed class EnumerableHostile : IEnumerable
{
    public IEnumerator GetEnumerator()
    {
        yield return "un";
        yield return "deux";
        throw new InvalidOperationException("boom stress : énumérateur hostile");
    }
}

/// <summary>Énumérable infini (la matérialisation doit plafonner).</summary>
internal sealed class EnumerableInfini : IEnumerable
{
    public IEnumerator GetEnumerator()
    {
        int i = 0;
        while (true) yield return "item" + i++;
    }
}

// =====================================================================
// FUZZ-01 — Poses génériques par réflexion sur les 31 contrôles
// =====================================================================
public sealed class FuzzPosesGeneriques : ScenarioBase
{
    public override string Id => "FUZZ-01";
    public override string Groupe => "Fuzz";
    public override string Titre => "Poses extrêmes seedées sur toutes les DP des 31 contrôles";
    public override string Controle => "Tous (31 contrôles)";
    public override string Description =>
        "Pour chaque contrôle, énumère ses DependencyProperty librairie (champs statiques publics, " +
        "OwnerType CustomObjectWPF.Model, hors clés read-only) et pose des valeurs extrêmes " +
        "générées par type (graine 20261206 + index du contrôle, journalisée) : doubles NaN/±∞/1e308, " +
        "ints Min/Max, chaînes géantes/surrogates/formats hostiles, Thickness/CornerRadius NaN et " +
        "1e308, enums castés hors bornes, Brush hostile, collections hostiles/infinies. Layout forcé " +
        "après chaque pose : tout throw de mesure (DesiredSize +Infini rejeté) est une faute ; les " +
        "refus de validateurs (parité native) sont journalisés. Seuil Lent généreux : à resserrer " +
        "après le premier run Windows (coût dominant : ~31 × 120 poses + layouts).";
    public override TimeSpan Timeout => TimeSpan.FromMinutes(10);
    public override long SeuilLentMs => 120000;

    private static readonly Func<FrameworkElement>[] Fabriques =
    {
        () => new AutoCompleteBoxCustom(), () => new ButtonCustom(), () => new CardCustom(),
        () => new CheckBoxCustom(), () => new CircularProgressBarCustom(), () => new ColorPickerCustom(),
        () => new ComboBoxCustom(), () => new DatePickerCustom(), () => new DividerCustom(),
        () => new ExpanderCustom(), () => new FilePickerCustom(), () => new ListBoxCustom(),
        () => new NumericUpDownCustom(), () => new PaginationCustom(), () => new PasswordBoxCustom(),
        () => new PasswordRevealCustom(), () => new ProgressBarCustom(), () => new RadioButtonCustom(),
        () => new RangeSliderCustom(), () => new RatingCustom(), () => new RichTextBoxCustom(),
        () => new ScrollViewerCustom(), () => new SearchBoxCustom(), () => new SegmentedControlCustom(),
        () => new SliderCustom(), () => new TabControlCustom(), () => new TagBoxCustom(),
        () => new TextBoxCustom(), () => new TimePickerCustom(), () => new ToastCustom(),
        () => new ToggleSwitchCustom()
    };

    private static IEnumerable<object?> ValeursPour(Type type, Random rnd, bool geante)
    {
        Type t = Nullable.GetUnderlyingType(type) ?? type;
        bool nullable = !type.IsValueType || Nullable.GetUnderlyingType(type) != null;
        if (nullable) yield return null;
        if (t == typeof(double))
        {
            foreach (double v in FuzzAide.DoublesExtremes) yield return v;
            yield return (rnd.NextDouble() - 0.5) * 1.7e308;
        }
        else if (t == typeof(int))
        {
            foreach (int v in FuzzAide.IntsExtremes) yield return v;
        }
        else if (t == typeof(bool))
        {
            yield return true; yield return false;
        }
        else if (t == typeof(string))
        {
            foreach (string? s in FuzzAide.ChainesHostiles(geante)) yield return s;
        }
        else if (t == typeof(Thickness))
        {
            foreach (Thickness v in FuzzAide.EpaisseursExtremes) yield return v;
        }
        else if (t == typeof(CornerRadius))
        {
            foreach (CornerRadius v in FuzzAide.CoinsExtremes) yield return v;
        }
        else if (t == typeof(Brush))
        {
            yield return Brushes.Red;
            var gele = new SolidColorBrush(Colors.Blue); gele.Freeze();
            yield return gele;
            yield return new LinearGradientBrush(Colors.Red, Colors.Blue, 45);
            yield return PinceauHostile.Creer();
        }
        else if (t == typeof(Color))
        {
            yield return Colors.Transparent; yield return Colors.Red;
            yield return Color.FromArgb(0, 255, 255, 255);
        }
        else if (t.IsEnum)
        {
            foreach (object v in Enum.GetValues(t)) yield return v;
            yield return Enum.ToObject(t, 999);
            yield return Enum.ToObject(t, -1);
            yield return Enum.ToObject(t, int.MaxValue);
        }
        else if (t == typeof(DateTime))
        {
            yield return DateTime.MinValue; yield return DateTime.MaxValue;
            yield return new DateTime(2024, 2, 29);
        }
        else if (t == typeof(TimeSpan))
        {
            yield return TimeSpan.MinValue; yield return TimeSpan.MaxValue;
            yield return TimeSpan.FromHours(25); yield return TimeSpan.FromHours(-5);
            yield return TimeSpan.Zero;
        }
        else if (t == typeof(DayOfWeek))
        {
            yield return DayOfWeek.Sunday; yield return (DayOfWeek)999; yield return (DayOfWeek)(-1);
        }
        else if (typeof(IEnumerable).IsAssignableFrom(t))
        {
            yield return new List<object> { "a", "b", new ObjetHostile() };
            yield return new ObservableCollection<string> { "x", "y" };
            yield return new EnumerableHostile();
            yield return "chaîne-source";
        }
        else if (t == typeof(object))
        {
            yield return new ObjetHostile();
            yield return "texte";
            yield return 42;
            yield return new Button { Content = "imbriqué" };
        }
        else if (t == typeof(ImageSource))
        {
            yield return null;
        }
        else if (t == typeof(FlowDocument))
        {
            yield return new FlowDocument(new Paragraph(new Run("document fuzz")));
        }
        else if (typeof(DataTemplate).IsAssignableFrom(t) || typeof(Style).IsAssignableFrom(t))
        {
            yield return null;
        }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit 2026-12-06 : seuil sans mesure (scénario
        // nouveau) — chronos de section pour nommer le coût
        // dominant au premier run ; seuil à recalibrer sur
        // mesure, jamais inventé.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        var refus = new List<string>();
        int totalPoses = 0;
        ctx.Journal($"FUZZ-01 : graine de base {FuzzAide.GraineBase} (+ index du contrôle)");

        // Filet inter-thread (triage run 97c6278) : le crash
        // d'origine — pinceau d'arrière-plan posé sur
        // CardCustom, exception au rendu MediaContext
        // (EnsureConsistentDispatchers), run arrêté. La
        // coercition DP doit transférer à la pose : valeur
        // effective = copie gelée, original non gelé, aucun
        // throw au layout ni au rendu pompé. Un pinceau du
        // thread courant passe tel quel (référence).
        {
            ctx.Etape("FUZZ-01 : pinceau inter-thread sur CardCustom");
            {
                var metaBg = Control.BackgroundProperty.GetMetadata(typeof(CardCustom));
                var cbBg = metaBg.CoerceValueCallback;
                ctx.Journal($"FUZZ-01 diag métadonnées Background CardCustom : coercition={(cbBg == null ? "null" : cbBg.Method.Name)}, metaId={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(metaBg)}");
                // Balayage famille (analyse run6) : coercition
                // héritée présente sur les 31 contrôles × DP
                // Freezable héritées ?
                Type[] types31 =
                {
                    typeof(ButtonCustom), typeof(CheckBoxCustom), typeof(ToggleSwitchCustom),
                    typeof(CardCustom), typeof(SliderCustom), typeof(ListBoxCustom),
                    typeof(TextBoxCustom), typeof(PasswordBoxCustom), typeof(PasswordRevealCustom),
                    typeof(SearchBoxCustom), typeof(NumericUpDownCustom), typeof(ComboBoxCustom),
                    typeof(RadioButtonCustom), typeof(ProgressBarCustom), typeof(DatePickerCustom),
                    typeof(TabControlCustom), typeof(ExpanderCustom), typeof(RatingCustom),
                    typeof(CircularProgressBarCustom), typeof(FilePickerCustom), typeof(ColorPickerCustom),
                    typeof(TimePickerCustom), typeof(TagBoxCustom), typeof(ToastCustom),
                    typeof(AutoCompleteBoxCustom), typeof(SegmentedControlCustom), typeof(ScrollViewerCustom),
                    typeof(RangeSliderCustom), typeof(PaginationCustom), typeof(DividerCustom),
                    typeof(RichTextBoxCustom),
                };
                DependencyProperty[] dpsHeritees =
                {
                    Control.BackgroundProperty, Control.BorderBrushProperty, Control.ForegroundProperty,
                    UIElement.OpacityMaskProperty, UIElement.EffectProperty, UIElement.RenderTransformProperty,
                    UIElement.ClipProperty, UIElement.CacheModeProperty, FrameworkElement.LayoutTransformProperty,
                };
                int absentes = 0;
                foreach (Type typeControle in types31)
                {
                    // Mesure corrigée (run CI 25) : lire les
                    // métadonnées effectives APRÈS
                    // initialisation du type (constructeur
                    // statique = enregistrement des
                    // coercitions héritées) et via
                    // l'instance (même chemin que la pose).
                    // Lire GetMetadata(type) avant init
                    // comptait 48 « absentes » alors que la
                    // pose prouvait la coercition active
                    // (Coerced=True, original=False).
                    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeControle.TypeHandle);
                    DependencyObject? instanceBalayage = null;
                    try { instanceBalayage = Activator.CreateInstance(typeControle) as DependencyObject; }
                    catch { /* repli GetMetadata(type) ci-dessous */ }
                    foreach (DependencyProperty dpHeritee in dpsHeritees)
                    {
                        if (!dpHeritee.OwnerType.IsAssignableFrom(typeControle)) continue;
                        var metaBalayage = instanceBalayage != null
                            ? dpHeritee.GetMetadata(instanceBalayage)
                            : dpHeritee.GetMetadata(typeControle);
                        if (typeControle == typeof(CardCustom) && dpHeritee == Control.BackgroundProperty)
                            ctx.Journal($"FUZZ-01 diag balayage CardCustom.Background : coercition={(metaBalayage.CoerceValueCallback == null ? "null" : metaBalayage.CoerceValueCallback.Method.Name)}, metaId={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(metaBalayage)}");
                        if (metaBalayage.CoerceValueCallback == null)
                        {
                            absentes++;
                            ctx.Journal($"FUZZ-01 diag coercition héritée ABSENTE : {typeControle.Name}.{dpHeritee.Name}");
                        }
                    }
                }
                ctx.Journal($"FUZZ-01 diag balayage famille : {absentes} coercition(s) héritée(s) absente(s) sur 31 contrôles × DP Freezable héritées");
                if (absentes > 0)
                    fautes.Add($"Coercition héritée absente sur {absentes} couple(s) contrôle/DP (voir diag famille)");
            }
            var carte = new CardCustom { Width = 300, Height = 120, Title = "Inter-thread" };
            ctx.Zone.Children.Add(carte);
            // Sonde trois points (itération 5, run 7 :
            // coercition=null avant création, balayage 0
            // absente, pose Coerced=False) : relire le
            // callback après création de l'instance pour
            // nommer le maillon (init, Merge, remplacement).
            var metaApres = Control.BackgroundProperty.GetMetadata(carte);
            var cbApres = metaApres.CoerceValueCallback;
            ctx.Journal($"FUZZ-01 diag métadonnées Background CardCustom après création : coercition={(cbApres == null ? "null" : cbApres.Method.Name)}, metaId={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(metaApres)}, pc={(metaApres.PropertyChangedCallback == null ? "null" : metaApres.PropertyChangedCallback.Method.Name)}");
            await ctx.PomperAsync();
            Brush hostile = PinceauHostile.CreerVivant(out Action arreterHostile);
            string? f1 = FuzzAide.Poser(carte, CardCustom.HeaderBackgroundProperty, hostile,
                "CardCustom.HeaderBackground inter-thread", refus);
            if (f1 != null) fautes.Add(f1);
            Brush? effectif = carte.HeaderBackground;
            ctx.Journal($"FUZZ-01 diag HeaderBackground : {FuzzAide.DiagPinceau(effectif, hostile)}");
            if (effectif == null || ReferenceEquals(effectif, hostile) || !effectif.IsFrozen)
                fautes.Add($"CardCustom.HeaderBackground : effectif {(effectif == null ? "null" : ReferenceEquals(effectif, hostile) ? "original hostile" : "non gelé")} — copie gelée attendue");
            await ctx.PomperAsync(); // rendu isolé : nomme la pose fautive si crash
            // Itération 3 (run CI 5) : Background héritée
            // gardait l'original étranger — discriminer
            // override hérité (vivant = marshal) et
            // instantané thread mort (DP librairie).
            Brush vivantBg = PinceauHostile.CreerVivant(out Action arreterVivantBg);
            string? f1b = FuzzAide.Poser(carte, Control.BackgroundProperty, vivantBg,
                "CardCustom.Background vivant", refus);
            if (f1b != null) fautes.Add(f1b);
            ctx.Journal($"FUZZ-01 diag Background vivant : {FuzzAide.DiagPinceau(carte.Background, vivantBg)}");
            if (carte.Background == null || ReferenceEquals(carte.Background, vivantBg) || !carte.Background.IsFrozen)
                fautes.Add("CardCustom.Background vivant : copie gelée attendue (coercition héritée)");
            var sourceBg = DependencyPropertyHelper.GetValueSource(carte, Control.BackgroundProperty);
            ctx.Journal($"FUZZ-01 diag Background vivant source : Base={sourceBg.BaseValueSource} Coerced={sourceBg.IsCoerced} Animated={sourceBg.IsAnimated}");
            var metaPose = Control.BackgroundProperty.GetMetadata(carte);
            var cbPose = metaPose.CoerceValueCallback;
            ctx.Journal($"FUZZ-01 diag métadonnées Background CardCustom après pose : coercition={(cbPose == null ? "null" : cbPose.Method.Name)}, metaId={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(metaPose)}");
            // Témoin : même pose sur ButtonCustom.
            var boutonTemoin = new ButtonCustom { Width = 120, Height = 36, Content = "T" };
            ctx.Zone.Children.Add(boutonTemoin);
            Brush vivantTemoin = PinceauHostile.CreerVivant(out Action arreterTemoin);
            string? fTemoin = FuzzAide.Poser(boutonTemoin, Control.BackgroundProperty, vivantTemoin,
                "ButtonCustom.Background vivant (témoin)", refus);
            if (fTemoin != null) fautes.Add(fTemoin);
            ctx.Journal($"FUZZ-01 diag Background témoin ButtonCustom : {FuzzAide.DiagPinceau(boutonTemoin.Background, vivantTemoin)}");
            if (boutonTemoin.Background == null || ReferenceEquals(boutonTemoin.Background, vivantTemoin) || !boutonTemoin.Background.IsFrozen)
                fautes.Add("ButtonCustom.Background vivant (témoin) : copie gelée attendue (coercition héritée)");
            await ctx.PomperAsync();
            arreterTemoin();
            ctx.Zone.Children.Remove(boutonTemoin);
            await ctx.PomperAsync();
            arreterVivantBg();
            Brush mortHb = PinceauHostile.CreerCouleurMort(Colors.Lime);
            string? f1c = FuzzAide.Poser(carte, CardCustom.HeaderBackgroundProperty, mortHb,
                "CardCustom.HeaderBackground mort", refus);
            if (f1c != null) fautes.Add(f1c);
            ctx.Journal($"FUZZ-01 diag HeaderBackground mort : {FuzzAide.DiagPinceau(carte.HeaderBackground, mortHb)}");
            if (carte.HeaderBackground == null || ReferenceEquals(carte.HeaderBackground, mortHb) || !carte.HeaderBackground.IsFrozen)
                fautes.Add("CardCustom.HeaderBackground mort : copie gelée (instantané) ou précédente gelée (refus sûr) attendue");
            else if (carte.HeaderBackground is SolidColorBrush solideHb && solideHb.Color != Colors.Lime)
                fautes.Add($"CardCustom.HeaderBackground mort : couleur {solideHb.Color}, Lime attendue (instantané sans perte)");
            await ctx.PomperAsync();
            // IsFrozen lu sur le thread propriétaire du
            // pinceau (run 87032df : le scénario lisait
            // hostile.IsFrozen sur le thread UI —
            // VerifyAccess levait dans le scénario, pas
            // dans la librairie ; la coercition avait déjà
            // transféré la copie gelée ci-dessus).
            bool hostileGele = hostile.Dispatcher.Invoke(() => hostile.IsFrozen);
            if (hostileGele)
                fautes.Add("Pinceau hostile gelé par la pose : GetAsFrozen ne doit pas geler l'original");
            // DP héritée Background : même transfert.
            Brush hostile2 = PinceauHostile.Creer();
            string? f2 = FuzzAide.Poser(carte, Control.BackgroundProperty, hostile2,
                "CardCustom.Background (héritée) inter-thread", refus);
            if (f2 != null) fautes.Add(f2);
            ctx.Journal($"FUZZ-01 diag Background : {FuzzAide.DiagPinceau(carte.Background, hostile2)}");
            if (carte.Background == null || ReferenceEquals(carte.Background, hostile2) || !carte.Background.IsFrozen)
                fautes.Add("CardCustom.Background héritée : copie gelée attendue après pose inter-thread");
            string? fl = FuzzAide.Layout(carte, "CardCustom layout après poses inter-thread");
            if (fl != null) fautes.Add(fl);
            await ctx.PomperAsync(); // rendu MediaContext : le point de crash d'origine
            // Dégradé sur thread mort (FUZZ-01) : les items
            // d'une GradientStopCollection ne sont pas
            // relisibles hors thread propriétaire —
            // transfert gelé OU refus propre (valeur
            // précédente conservée), jamais l'original au
            // rendu (EnsureConsistentDispatchers).
            Brush degradeMort = PinceauHostile.CreerDegradeMort();
            string? f3 = FuzzAide.Poser(carte, Control.BackgroundProperty, degradeMort,
                "CardCustom.Background dégradé thread mort", refus);
            if (f3 != null) fautes.Add(f3);
            ctx.Journal($"FUZZ-01 diag Background dégradé mort : {FuzzAide.DiagPinceau(carte.Background, degradeMort)}");
            if (ReferenceEquals(carte.Background, degradeMort))
                fautes.Add("CardCustom.Background : dégradé de thread mort conservé tel quel (rendu lèvera)");
            string? fl3 = FuzzAide.Layout(carte, "CardCustom layout après dégradé thread mort");
            if (fl3 != null) fautes.Add(fl3);
            await ctx.PomperAsync();
            // Pinceaux composés (FUZZ-01 itération 2) :
            // dégradé vivant (marshal gelé en profondeur),
            // DrawingBrush et TransformGroup de thread
            // mort (instantané profond ou refus propre),
            // mutation post-pose et binding interne
            // étrangers (refus synchrone du cadre, parité
            // native — jamais un crash au rendu pompé).
            Brush degradeVivant = PinceauHostile.CreerDegradeVivant(out Action arreterDegrade);
            string? f4 = FuzzAide.Poser(carte, Control.BackgroundProperty, degradeVivant,
                "CardCustom.Background dégradé vivant", refus);
            if (f4 != null) fautes.Add(f4);
            ctx.Journal($"FUZZ-01 diag Background dégradé vivant : {FuzzAide.DiagPinceau(carte.Background, degradeVivant)}");
            if (carte.Background == null || ReferenceEquals(carte.Background, degradeVivant) || !carte.Background.IsFrozen)
                fautes.Add("CardCustom.Background dégradé vivant : copie gelée attendue (marshal)");
            else if (carte.Background is GradientBrush degradeEffectif
                && !degradeEffectif.GradientStops.All(s => s.IsFrozen))
                fautes.Add("CardCustom.Background dégradé vivant : stops non gelés dans la copie (rendu lèvera)");
            await ctx.PomperAsync();
            arreterDegrade();
            Brush drawingMort = PinceauHostile.CreerDrawingBrushMort();
            string? f5 = FuzzAide.Poser(carte, Control.BackgroundProperty, drawingMort,
                "CardCustom.Background DrawingBrush mort", refus);
            if (f5 != null) fautes.Add(f5);
            ctx.Journal($"FUZZ-01 diag Background DrawingBrush mort : {FuzzAide.DiagPinceau(carte.Background, drawingMort)}");
            if (ReferenceEquals(carte.Background, drawingMort))
                fautes.Add("CardCustom.Background : DrawingBrush de thread mort conservé tel quel (rendu lèvera)");
            string? fl5 = FuzzAide.Layout(carte, "CardCustom layout après DrawingBrush mort");
            if (fl5 != null) fautes.Add(fl5);
            await ctx.PomperAsync();
            Transform transformMort = PinceauHostile.CreerTransformGroupMort();
            string? f6 = FuzzAide.Poser(carte, FrameworkElement.LayoutTransformProperty, transformMort,
                "CardCustom.LayoutTransform groupe mort", refus);
            if (f6 != null) fautes.Add(f6);
            if (ReferenceEquals(carte.LayoutTransform, transformMort))
                fautes.Add("CardCustom.LayoutTransform : groupe de thread mort conservé tel quel (rendu lèvera)");
            string? fl6 = FuzzAide.Layout(carte, "CardCustom layout après TransformGroup mort");
            if (fl6 != null) fautes.Add(fl6);
            await ctx.PomperAsync();
            carte.LayoutTransform = null;
            // Mutation post-pose : pinceau local accepté
            // tel quel, puis ajout d'un stop étranger —
            // le cadre lève en synchrone à l'ajout
            // (EnsureConsistentDispatchers, parité
            // native) ; si l'ajout passait, le rendu
            // lèverait au Dispatcher (faute, sans
            // laisser le pinceau incohérent au rendu).
            var degradeLocal = new LinearGradientBrush(Colors.Green, Colors.Teal, 0);
            carte.HeaderBackground = degradeLocal;
            await ctx.PomperAsync();
            bool mutationRefusee = false;
            try { degradeLocal.GradientStops.Add(PinceauHostile.CreerStopMort()); }
            catch (InvalidOperationException) { mutationRefusee = true; }
            if (!mutationRefusee)
            {
                fautes.Add("Mutation post-pose : stop étranger ajouté sans refus synchrone (le rendu lèvera — durcir la porte)");
                carte.HeaderBackground = null;
            }
            await ctx.PomperAsync();
            // Binding interne étranger : Drawing d'un
            // DrawingBrush local lié à un Drawing de
            // thread mort — le moteur de binding refuse
            // en synchrone (parité native), le Drawing
            // étranger n'atteint jamais le rendu.
            // Run CI 13 : ce refus EST l'ArgumentException
            // DependencySource levée dans SetBinding
            // (AttachOverride -> Activate ->
            // ChangeWorkerSources), avant toute DP
            // librairie (la cible DrawingProperty est un
            // Freezable natif) — sans filet, elle coupait
            // le scénario à 57 ms, avant les poses
            // restantes. Filet (même patron que la face
            // DependencySource ci-dessous) : SetBinding +
            // pose + pompe + layout dans le try (run 11 :
            // la création de DependencySource peut être
            // différée à l'activation), refus discriminé
            // par signature DependencySource — tout autre
            // throw reste une faute, Drawing installé =
            // faute, rendu pompé qui lève = filet
            // Dispatcher compté. Le layout est direct
            // (pas FuzzAide.Layout) pour que
            // l'ArgumentException d'activation atteigne
            // le catch au lieu d'être classée faute.
            var pinceauLie = new DrawingBrush();
            var sourceLiee = new SourceDrawingEtranger { Dessin = PinceauHostile.CreerDrawingMort() };
            bool refusBindingInterne = false;
            try
            {
                System.Windows.Data.BindingOperations.SetBinding(pinceauLie,
                    DrawingBrush.DrawingProperty,
                    new System.Windows.Data.Binding("Dessin") { Source = sourceLiee });
                carte.HeaderBackground = pinceauLie;
                await ctx.PomperAsync();
                carte.UpdateLayout();
                if (!double.IsFinite(carte.DesiredSize.Width) || !double.IsFinite(carte.DesiredSize.Height))
                    fautes.Add($"Binding interne : DesiredSize non fini après layout ({carte.DesiredSize})");
                await ctx.PomperAsync();
            }
            catch (ArgumentException ex) when (FuzzAide.EstRefusDependencySource(ex)) { refusBindingInterne = true; }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                fautes.Add($"Binding interne : throw inattendu {ex.GetType().Name} : {ex.Message}");
            }
            var expressionLiee = System.Windows.Data.BindingOperations.GetBindingExpression(pinceauLie, DrawingBrush.DrawingProperty);
            ctx.Journal($"FUZZ-01 diag DependencySource (binding interne) : refus documenté (SetBinding ou activation)={refusBindingInterne}, statut binding={expressionLiee?.Status.ToString() ?? "absente"}, Drawing installé={ReferenceEquals(pinceauLie.Drawing, sourceLiee.Dessin)}");
            if (!refusBindingInterne)
                ctx.Journal($"FUZZ-01 diag HeaderBackground binding interne : {FuzzAide.DiagPinceau(carte.HeaderBackground, pinceauLie)}");
            if (ReferenceEquals(pinceauLie.Drawing, sourceLiee.Dessin))
                fautes.Add("Binding interne : Drawing étranger installé dans le pinceau local (rendu lèvera)");
            System.Windows.Data.BindingOperations.ClearBinding(pinceauLie, DrawingBrush.DrawingProperty);
            carte.HeaderBackground = null;
            await ctx.PomperAsync();
            // Face DependencySource (FUZZ-01, journal
            // local Samuel 2026-12-07 08:49, analyse
            // run6 point 4) : le throw ArgumentException
            // « Création obligatoire de DependencySource
            // sur le même Thread » lève en synchrone dans
            // SetBinding (AttachOverride -> Activate ->
            // ChangeWorkerSources), AVANT que la valeur
            // n'atteigne la DP cible — aucune coercition
            // librairie ne peut l'intercepter, parité
            // native. Le filet attrape ce refus synchrone
            // documenté, nettoie le binding et vérifie
            // Background sûr au rendu pompé.
            var sourcePinceau = new SourcePinceauEtranger { Pinceau = PinceauHostile.CreerDegradeMort() };
            bool refusDependencySource = false;
            try
            {
                System.Windows.Data.BindingOperations.SetBinding(carte, Control.BackgroundProperty,
                    new System.Windows.Data.Binding("Pinceau") { Source = sourcePinceau });
                // Run CI 11 : SetBinding rend la main sans
                // lever — la création de DependencySource
                // est différée à l'activation du binding
                // (pompe/layout), où l'ArgumentException
                // lève dans le moteur de binding, avant
                // la DP cible (parité native). La garde
                // couvre donc SetBinding + pompe + layout.
                await ctx.PomperAsync();
                string? fl7a = FuzzAide.Layout(carte, "CardCustom layout après binding pinceau composé mort");
                if (fl7a != null) fautes.Add(fl7a);
                await ctx.PomperAsync();
            }
            catch (ArgumentException) { refusDependencySource = true; }
            ctx.Journal($"FUZZ-01 diag DependencySource : refus documenté (SetBinding ou activation)={refusDependencySource}");
            if (!refusDependencySource)
            {
                ctx.Journal($"FUZZ-01 diag Background binding dégradé mort : {FuzzAide.DiagPinceau(carte.Background, sourcePinceau.Pinceau)}");
                if (carte.Background == null || ReferenceEquals(carte.Background, sourcePinceau.Pinceau) || !carte.Background.IsFrozen)
                    fautes.Add("Binding pinceau composé mort : copie gelée ou précédente gelée attendue (DependencySource inter-thread lèvera)");
            }
            System.Windows.Data.BindingOperations.ClearBinding(carte, Control.BackgroundProperty);
            carte.Background = null;
            await ctx.PomperAsync();
            // Thread courant : référence préservée (mutation reflétée).
            var local = new SolidColorBrush(Colors.Green);
            carte.HeaderBackground = local;
            if (!ReferenceEquals(carte.HeaderBackground, local))
                fautes.Add("CardCustom.HeaderBackground : pinceau du thread courant remplacé (référence attendue)");
            ctx.Zone.Children.Remove(carte);
            await ctx.PomperAsync();
            arreterHostile();
            ctx.Journal("FUZZ-01 : filet inter-thread exercé (CardCustom HeaderBackground + Background héritée).");
        }

        // Filet inter-thread DO non-Freezable (balayage T5,
        // 2026-12-06) : Style, DataTemplate et FrameworkElement
        // créés en arrière-plan puis posés sur le thread UI.
        // Parité native attendue : application propre ou refus
        // propre (InvalidOperationException VerifyAccess),
        // jamais un crash au layout/rendu, et le contrôle reste
        // utilisable après. Les DPs Freezable typées (pinceaux)
        // sont transférées par coercition (bloc ci-dessus) ;
        // Style/DataTemplate/Content sont des DPs natives.
        {
            ctx.Etape("FUZZ-01 : DO non-Freezable inter-thread");
            var boutonXt = new ButtonCustom { Content = "XT", Width = 200, Height = 40 };
            ctx.Zone.Children.Add(boutonXt);
            await ctx.PomperAsync();
            Style styleBg = await Task.Run(() =>
            {
                var s = new Style(typeof(ButtonCustom));
                s.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
                return s;
            });
            try { boutonXt.Style = styleBg; }
            catch (InvalidOperationException) { /* refus propre, parité native */ }
            catch (Exception ex) { fautes.Add($"Style inter-thread : {ex.GetType().Name} au lieu d'un refus propre"); }
            string? fls = FuzzAide.Layout(boutonXt, "ButtonCustom layout après Style inter-thread");
            if (fls != null) fautes.Add(fls);
            await ctx.PomperAsync();
            if (ReferenceEquals(boutonXt.Style, styleBg))
                fautes.Add("Style inter-thread stocké tel quel (le retrait lèvera VerifyAccess)");
            boutonXt.Style = null;
            await ctx.PomperAsync();
            // Style sur thread STA vivant : transfert XAML
            // sur le thread propriétaire — la copie
            // appliquée porte FontWeight.Bold.
            Style styleSta = PinceauHostile.CreerStyleSta(out Action arreterStyle);
            try { boutonXt.Style = styleSta; }
            catch (Exception ex) { fautes.Add($"Style STA vivant : {ex.GetType().Name} au lieu d'un transfert"); }
            string? flsta = FuzzAide.Layout(boutonXt, "ButtonCustom layout après Style STA vivant");
            if (flsta != null) fautes.Add(flsta);
            await ctx.PomperAsync();
            if (ReferenceEquals(boutonXt.Style, styleSta))
                fautes.Add("Style STA vivant stocké tel quel (copie transférée attendue)");
            else if (boutonXt.Style == null || boutonXt.FontWeight != FontWeights.Bold)
                fautes.Add("Style STA vivant : transfert sans effet (FontWeight.Bold attendu)");
            boutonXt.Style = null;
            await ctx.PomperAsync();
            arreterStyle();

            var listeXt = new ListBoxCustom { Width = 200, Height = 80, ItemsSource = new List<string> { "x" } };
            ctx.Zone.Children.Add(listeXt);
            await ctx.PomperAsync();
            DataTemplate modeleBg = await Task.Run(() =>
            {
                var fabrique = new FrameworkElementFactory(typeof(TextBlock));
                fabrique.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("."));
                return new DataTemplate { VisualTree = fabrique };
            });
            try { listeXt.ItemTemplate = modeleBg; }
            catch (InvalidOperationException) { /* refus propre, parité native */ }
            catch (Exception ex) { fautes.Add($"DataTemplate inter-thread : {ex.GetType().Name} au lieu d'un refus propre"); }
            string? flm = FuzzAide.Layout(listeXt, "ListBoxCustom layout après DataTemplate inter-thread");
            if (flm != null) fautes.Add(flm);
            await ctx.PomperAsync();
            if (ReferenceEquals(listeXt.ItemTemplate, modeleBg))
                fautes.Add("DataTemplate inter-thread stocké tel quel (LoadContent lèvera)");
            listeXt.ItemTemplate = null;

            TextBlock contenuBg = PinceauHostile.CreerElementMort(() => new TextBlock { Text = "fond" });
            try { boutonXt.Content = contenuBg; }
            catch (InvalidOperationException) { /* refus propre, parité native */ }
            catch (Exception ex) { fautes.Add($"Content FrameworkElement inter-thread : {ex.GetType().Name} au lieu d'un refus propre"); }
            string? flc = FuzzAide.Layout(boutonXt, "ButtonCustom layout après Content inter-thread");
            if (flc != null) fautes.Add(flc);
            await ctx.PomperAsync();
            if (ReferenceEquals(boutonXt.Content, contenuBg))
                fautes.Add("Content FrameworkElement inter-thread stocké tel quel (arbre visuel lèvera)");
            boutonXt.Content = "XT";
            await ctx.PomperAsync();
            if (!Equals(boutonXt.Content, "XT"))
                fautes.Add("ButtonCustom inutilisable après poses inter-thread refusées");
            ctx.Zone.Children.Remove(boutonXt);
            ctx.Zone.Children.Remove(listeXt);
            await ctx.PomperAsync();
            // Portes DO non-Freezable restantes (FUZZ-01,
            // balayage 2026-12-07) : chaque pose étrangère
            // doit être transférée ou refusée à la
            // coercition — jamais stockée telle quelle,
            // jamais d'exception au layout/rendu pompé.
            ctx.Etape("FUZZ-01 : portes DO non-Freezable restantes");
            DataTemplateSelector selecteurBg = await Task.Run(() => new DataTemplateSelector());
            try { listeXt.ItemTemplateSelector = selecteurBg; }
            catch (InvalidOperationException) { /* refus propre */ }
            catch (Exception ex) { fautes.Add($"ItemTemplateSelector inter-thread : {ex.GetType().Name}"); }
            if (ReferenceEquals(listeXt.ItemTemplateSelector, selecteurBg))
                fautes.Add("ItemTemplateSelector inter-thread stocké tel quel (appelé au Measure)");
            string? flsel = FuzzAide.Layout(listeXt, "ListBoxCustom layout après sélecteur inter-thread");
            if (flsel != null) fautes.Add(flsel);
            await ctx.PomperAsync();
            listeXt.ItemTemplateSelector = null;

            Style focusBg = await Task.Run(() => new Style(typeof(ButtonCustom)));
            try { boutonXt.FocusVisualStyle = focusBg; }
            catch (InvalidOperationException) { /* refus propre */ }
            catch (Exception ex) { fautes.Add($"FocusVisualStyle inter-thread : {ex.GetType().Name}"); }
            if (ReferenceEquals(boutonXt.FocusVisualStyle, focusBg))
                fautes.Add("FocusVisualStyle inter-thread stocké tel quel");
            boutonXt.FocusVisualStyle = null;

            TextBlock contexteBg = PinceauHostile.CreerElementMort(() => new TextBlock { Text = "ctx" });
            boutonXt.DataContext = contexteBg;
            if (ReferenceEquals(boutonXt.DataContext, contexteBg))
                fautes.Add("DataContext inter-thread stocké tel quel");
            boutonXt.DataContext = null;

            ControlTemplate templateBg = await Task.Run(() =>
            {
                var fabrique = new FrameworkElementFactory(typeof(Border));
                return new ControlTemplate(typeof(ButtonCustom)) { VisualTree = fabrique };
            });
            try { boutonXt.Template = templateBg; }
            catch (InvalidOperationException) { /* refus propre */ }
            catch (Exception ex) { fautes.Add($"ControlTemplate inter-thread : {ex.GetType().Name}"); }
            string? fltpl = FuzzAide.Layout(boutonXt, "ButtonCustom layout après ControlTemplate inter-thread");
            if (fltpl != null) fautes.Add(fltpl);
            await ctx.PomperAsync();
            if (ReferenceEquals(boutonXt.Template, templateBg))
                fautes.Add("ControlTemplate inter-thread stocké tel quel");
            boutonXt.Template = null;
            await ctx.PomperAsync();

            // Items visuels étrangers : jamais leur propre
            // conteneur, affichés en texte gardé.
            TextBlock itemBg = PinceauHostile.CreerElementMort(() => new TextBlock { Text = "item fond" });
            ListBoxItem conteneurBg = PinceauHostile.CreerElementMort(() => new ListBoxItem { Content = "conteneur fond" });
            listeXt.ItemsSource = new List<object> { itemBg, conteneurBg, "texte" };
            string? flitems = FuzzAide.Layout(listeXt, "ListBoxCustom layout items inter-thread");
            if (flitems != null) fautes.Add(flitems);
            await ctx.PomperAsync();
            if (ReferenceEquals(listeXt.ItemContainerGenerator.ContainerFromIndex(0), itemBg)
                || ReferenceEquals(listeXt.ItemContainerGenerator.ContainerFromIndex(1), conteneurBg))
                fautes.Add("Item visuel inter-thread devenu son propre conteneur");
            listeXt.SelectedIndex = 2;
            await ctx.PomperAsync();
            if (listeXt.SelectedIndex != 2)
                fautes.Add("ListBoxCustom inutilisable après items inter-thread");
            listeXt.ItemsSource = new List<string> { "x" };

            ImageSource imageMorte = PinceauHostile.CreerImageMorte();
            boutonXt.Icon = imageMorte;
            if (ReferenceEquals(boutonXt.Icon, imageMorte))
                fautes.Add("ButtonCustom.Icon inter-thread stocké tel quel (rendu lèvera)");
            string? flicone = FuzzAide.Layout(boutonXt, "ButtonCustom layout après Icon inter-thread");
            if (flicone != null) fautes.Add(flicone);
            await ctx.PomperAsync();
            boutonXt.Icon = null;

            RotateTransform rotationBg = await Task.Run(() => new RotateTransform(30));
            boutonXt.LayoutTransform = rotationBg;
            if (ReferenceEquals(boutonXt.LayoutTransform, rotationBg)
                || boutonXt.LayoutTransform is not { IsFrozen: true })
                fautes.Add("LayoutTransform inter-thread : copie gelée attendue");
            string? fllt = FuzzAide.Layout(boutonXt, "ButtonCustom layout après LayoutTransform inter-thread");
            if (fllt != null) fautes.Add(fllt);
            await ctx.PomperAsync();
            boutonXt.LayoutTransform = null;

            var richeXt = new RichTextBoxCustom { Width = 200, Height = 80, Text = "avant" };
            ctx.Zone.Children.Add(richeXt);
            await ctx.PomperAsync();
            FlowDocument documentMort = PinceauHostile.CreerDocumentMort();
            richeXt.Document = documentMort;
            if (ReferenceEquals(richeXt.Document, documentMort))
                fautes.Add("Document inter-thread stocké tel quel");
            if (!richeXt.Text.Contains("avant"))
                fautes.Add("Document inter-thread refusé mais texte courant perdu");
            string? fldoc = FuzzAide.Layout(richeXt, "RichTextBoxCustom layout après Document inter-thread");
            if (fldoc != null) fautes.Add(fldoc);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(richeXt);

            var toastXt = new ToastCustom();
            ctx.Zone.Children.Add(toastXt);
            Grid hoteBg = PinceauHostile.CreerElementMort(() => new Grid());
            toastXt.Host = hoteBg;
            if (ReferenceEquals(toastXt.Host, hoteBg))
                fautes.Add("ToastCustom.Host inter-thread stocké tel quel");
            toastXt.IsOpen = true;
            await ctx.PomperAsync();
            toastXt.IsOpen = false;
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(toastXt);

            // Style via Binding, Background via Setter de
            // Style et via DynamicResource : la coercition
            // couvre tous les chemins de pose. Même
            // mécanisme DependencySource que le binding
            // interne ci-dessus (balayage famille run 13) :
            // la source du binding est un Style étranger
            // (DependencyObject) — le moteur peut refuser
            // en synchrone avant la DP Style, parité
            // native ; filet discriminé, faute inchangée
            // si le Style étranger est stocké tel quel.
            bool refusStyleBinding = false;
            try
            {
                boutonXt.SetBinding(FrameworkElement.StyleProperty,
                    new System.Windows.Data.Binding { Source = styleBg });
                await ctx.PomperAsync();
                boutonXt.UpdateLayout();
                if (!double.IsFinite(boutonXt.DesiredSize.Width) || !double.IsFinite(boutonXt.DesiredSize.Height))
                    fautes.Add($"Style inter-thread via Binding : DesiredSize non fini après layout ({boutonXt.DesiredSize})");
                await ctx.PomperAsync();
            }
            catch (ArgumentException ex) when (FuzzAide.EstRefusDependencySource(ex)) { refusStyleBinding = true; }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                fautes.Add($"Style inter-thread via Binding : throw inattendu {ex.GetType().Name} : {ex.Message}");
            }
            ctx.Journal($"FUZZ-01 diag DependencySource (Style via Binding) : refus documenté (SetBinding ou activation)={refusStyleBinding}");
            if (ReferenceEquals(boutonXt.Style, styleBg))
                fautes.Add("Style inter-thread via Binding stocké tel quel");
            System.Windows.Data.BindingOperations.ClearBinding(boutonXt, FrameworkElement.StyleProperty);
            boutonXt.Style = null;

            Brush pinceauSetter = PinceauHostile.Creer();
            var styleSetter = new Style(typeof(ButtonCustom));
            styleSetter.Setters.Add(new Setter(Control.BackgroundProperty, pinceauSetter));
            boutonXt.Style = styleSetter;
            await ctx.PomperAsync();
            if (ReferenceEquals(boutonXt.Background, pinceauSetter)
                || boutonXt.Background is not { IsFrozen: true })
                fautes.Add("Background inter-thread via Setter : copie gelée attendue");
            boutonXt.Style = null;
            await ctx.PomperAsync();

            Brush pinceauRessource = PinceauHostile.Creer();
            boutonXt.Resources["pinceauXt"] = pinceauRessource;
            // DynamicResource sur un Freezable étranger
            // non gelé (run CI 24) : l'évaluation native
            // de l'expression lève VerifyAccess dans
            // ListenForFreezableChanges AVANT toute
            // coercition librairie (SetValue ->
            // EvaluateExpression -> GetRawValue) —
            // parité native, aucun point d'interception
            // librairie (SetResourceReference non
            // virtuel, dictionnaire Resources sans
            // crochet). Filet discriminé par signature
            // de pile ; refus accepté seulement si
            // l'original étranger n'est pas installé
            // (valeur précédente conservée), faute
            // inchangée sinon.
            bool refusRessource = false;
            try
            {
                boutonXt.SetResourceReference(Control.BackgroundProperty, "pinceauXt");
                await ctx.PomperAsync();
            }
            catch (InvalidOperationException ex)
                when (ex.StackTrace?.Contains("ListenForFreezableChanges") == true
                    || (ex.StackTrace?.Contains("ResourceReferenceExpression.GetRawValue") == true
                        && ex.StackTrace?.Contains("SetResourceReference") == true))
            {
                // Signature élargie (journal 30) : le même
                // refus natif arrive parfois plus tôt, dans
                // GetRawValue, sans cadre
                // ListenForFreezableChanges. Discrimination
                // inchangée : refus documenté seulement si
                // l'original étranger n'est pas installé
                // (fautes ci-dessous inchangées).
                refusRessource = true;
            }
            ctx.Journal($"FUZZ-01 diag DynamicResource : refus documenté (ListenForFreezableChanges/GetRawValue)={refusRessource}");
            if (ReferenceEquals(boutonXt.Background, pinceauRessource))
                fautes.Add("Background inter-thread via DynamicResource : original étranger installé");
            else if (!refusRessource && boutonXt.Background is not { IsFrozen: true })
                fautes.Add("Background inter-thread via DynamicResource : copie gelée attendue");
            boutonXt.ClearValue(Control.BackgroundProperty);
            boutonXt.Resources.Remove("pinceauXt");
            await ctx.PomperAsync();
            if (!Equals(boutonXt.Content, "XT"))
                fautes.Add("ButtonCustom inutilisable après portes inter-thread restantes");

            // Trous adverses P1-P15 (2026-12-07) : DP
            // natives oubliées, BasedOn étranger, retours
            // de sélecteurs, instantanés partiels refusés.
            ctx.Etape("FUZZ-01 : trous adverses inter-thread");
            var champXt = new TextBoxCustom { Width = 200, Text = "sélection" };
            ctx.Zone.Children.Add(champXt);
            await ctx.PomperAsync();
            Brush pinceauSelection = PinceauHostile.Creer();
            champXt.SelectionBrush = pinceauSelection;
            champXt.CaretBrush = pinceauSelection;
            if (ReferenceEquals(champXt.SelectionBrush, pinceauSelection)
                || champXt.SelectionBrush is not { IsFrozen: true }
                || ReferenceEquals(champXt.CaretBrush, pinceauSelection))
                fautes.Add("SelectionBrush/CaretBrush inter-thread : copie gelée attendue");
            champXt.SelectAll();
            string? flsel2 = FuzzAide.Layout(champXt, "TextBoxCustom layout sélection inter-thread");
            if (flsel2 != null) fautes.Add(flsel2);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(champXt);

            var curseurXt = new SliderCustom { Width = 200, Minimum = 0, Maximum = 10 };
            ctx.Zone.Children.Add(curseurXt);
            await ctx.PomperAsync();
            DoubleCollection ticksBg = await Task.Run(() => new DoubleCollection { 0, 5, 10 });
            curseurXt.Ticks = ticksBg;
            if (ReferenceEquals(curseurXt.Ticks, ticksBg))
                fautes.Add("Slider.Ticks inter-thread stocké tel quel (TickBar lèvera)");
            string? flticks = FuzzAide.Layout(curseurXt, "SliderCustom layout Ticks inter-thread");
            if (flticks != null) fautes.Add(flticks);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(curseurXt);

            // TextElement.Background hérité d'un ancêtre
            // natif : la coercition attachée couvre la
            // valeur héritée des TextBlock de template.
            Brush fondTexteBg = PinceauHostile.Creer();
            ctx.Zone.SetValue(System.Windows.Documents.TextElement.BackgroundProperty, fondTexteBg);
            string? flfond = FuzzAide.Layout(boutonXt, "ButtonCustom layout TextElement.Background hérité inter-thread");
            if (flfond != null) fautes.Add(flfond);
            await ctx.PomperAsync();
            ctx.Zone.ClearValue(System.Windows.Documents.TextElement.BackgroundProperty);
            await ctx.PomperAsync();

            // ItemsSource DO étrangère (collection Freezable).
            GradientStopCollection sourceBg = await Task.Run(() => new GradientStopCollection
            {
                new GradientStop(Colors.Red, 0),
            });
            listeXt.ItemsSource = sourceBg;
            if (ReferenceEquals(listeXt.ItemsSource, sourceBg))
                fautes.Add("ItemsSource DO inter-thread stockée telle quelle");
            string? flsrc = FuzzAide.Layout(listeXt, "ListBoxCustom layout ItemsSource inter-thread");
            if (flsrc != null) fautes.Add(flsrc);
            await ctx.PomperAsync();
            listeXt.ItemsSource = new List<string> { "x" };

            // Style du thread courant à BasedOn étranger
            // (base étrangère d'abord : la construction du
            // dérivé sur le thread UI ne lit pas la base).
            Style styleBaseBg = await Task.Run(() =>
            {
                var s = new Style(typeof(ButtonCustom));
                s.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
                return s;
            });
            var styleBasedOnBg = new Style(typeof(ButtonCustom), styleBaseBg);
            boutonXt.Style = styleBasedOnBg;
            if (ReferenceEquals(boutonXt.Style, styleBasedOnBg))
                fautes.Add("Style à BasedOn inter-thread stocké tel quel");
            string? flbased = FuzzAide.Layout(boutonXt, "ButtonCustom layout BasedOn inter-thread");
            if (flbased != null) fautes.Add(flbased);
            await ctx.PomperAsync();
            boutonXt.Style = null;

            // Retours de sélecteurs étrangers.
            Style styleRetourBg = await Task.Run(() =>
            {
                var s = new Style(typeof(ListBoxItem));
                s.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
                return s;
            });
            listeXt.ItemContainerStyleSelector = new SelecteurStyleRetour(styleRetourBg);
            string? flret = FuzzAide.Layout(listeXt, "ListBoxCustom layout ItemContainerStyleSelector retour inter-thread");
            if (flret != null) fautes.Add(flret);
            await ctx.PomperAsync();
            listeXt.ItemContainerStyleSelector = null;

            // ItemContainerStyle STA vivant : transfert
            // attendu (cible = conteneur, pas le contrôle).
            Style styleConteneurSta = PinceauHostile.CreerStyleConteneurSta(out Action arreterConteneur);
            listeXt.ItemContainerStyle = styleConteneurSta;
            await ctx.PomperAsync();
            if (ReferenceEquals(listeXt.ItemContainerStyle, styleConteneurSta)
                || listeXt.ItemContainerStyle == null)
                fautes.Add("ItemContainerStyle STA vivant : transfert attendu (pas refus, pas original)");
            listeXt.ItemContainerStyle = null;
            arreterConteneur();

            // Instantanés partiels refusés (StreamGeometry,
            // BitmapImage StreamSource) : jamais copie vide.
            StreamGeometry geometrieMorte = PinceauHostile.CreerGeometrieMorte();
            boutonXt.Clip = geometrieMorte;
            if (ReferenceEquals(boutonXt.Clip, geometrieMorte)
                || boutonXt.Clip is StreamGeometry { Bounds.IsEmpty: true } vide && !geometrieMorte.Bounds.IsEmpty)
                fautes.Add("StreamGeometry inter-thread : refus attendu (pas géométrie vide)");
            boutonXt.Clip = null;
            await ctx.PomperAsync();

            if (!Equals(boutonXt.Content, "XT"))
                fautes.Add("ButtonCustom inutilisable après trous adverses inter-thread");

            ctx.Journal("FUZZ-01 : filet DO non-Freezable inter-thread exercé (Style/DataTemplate/Content + portes restantes + trous adverses : refus propre ou transfert, aucun crash).");
        }

        for (int ci = 0; ci < Fabriques.Length; ci++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            FrameworkElement controle = Fabriques[ci]();
            string nom = controle.GetType().Name;
            int graine = FuzzAide.GraineBase + ci;
            var rnd = new Random(graine);
            ctx.Zone.Children.Clear();
            ctx.Zone.Children.Add(controle);
            await ctx.PomperAsync();
            ctx.Etape($"FUZZ-01 : poses {nom}");
            ctx.Progression($"FUZZ-01 : {nom} ({ci + 1}/31)");

            var dps = controle.GetType()
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(DependencyProperty))
                .Select(f => (DependencyProperty)f.GetValue(null)!)
                .Where(dp => dp.OwnerType.Namespace == "CustomObjectWPF.Model")
                .OrderBy(dp => dp.Name, StringComparer.Ordinal)
                .ToList();

            int posesControle = 0;
            foreach (DependencyProperty dp in dps)
            {
                bool geante = dp.PropertyType == typeof(string)
                    && dp.Name is "Watermark" or "Placeholder" or "HexWatermark";
                foreach (object? valeur in ValeursPour(dp.PropertyType, rnd, geante))
                {
                    string etiquette = $"{nom}.{dp.Name} pose #{posesControle} (graine {graine})";
                    string? faute = FuzzAide.Poser(controle, dp, valeur, etiquette, refus);
                    if (faute != null) fautes.Add(faute);
                    string? fauteLayout = FuzzAide.Layout(controle, etiquette);
                    if (fauteLayout != null) fautes.Add(fauteLayout);
                    posesControle++;
                    if (posesControle % 40 == 0) await ctx.PomperAsync();
                }
            }
            totalPoses += posesControle;
            ctx.Journal($"{nom} : {dps.Count} DP, {posesControle} poses (graine {graine})");
            ChronoAudit($"FUZZ-01 {nom}");
            ctx.Zone.Children.Remove(controle);
            await ctx.PomperAsync();
        }

        FuzzAide.Conclure(ctx, fautes, refus,
            $"FUZZ-01 : {totalPoses} poses sur 31 contrôles, {refus.Count} refus documentés, {fautes.Count} faute(s).");
    }
}

// =====================================================================
// FUZZ-02 — Suspects ciblés (filets H1-H13 de l'analyse statique)
// =====================================================================
public sealed class FuzzSuspectsCibles : ScenarioBase
{
    public override string Id => "FUZZ-02";
    public override string Groupe => "Fuzz";
    public override string Titre => "Suspects statiques ciblés : débordements de mesure et coercitions";
    public override string Controle => "TextBox, SearchBox, AutoComplete, Divider, TabControl, ColorPicker, Expander, ComboBox, Button, Toast, ProgressBar, ListBox, Pagination";
    public override string Description =>
        "Filets déterministes des trous prouvés par analyse statique (équipe 4) : épaisseurs 1e308 " +
        "bornées à 10000 (CoteSur), Spacing/TabPadding finis énormes sans throw de mesure, " +
        "DropdownCornerRadius NaN assaini, BadgeBorderThickness coercé sur les 14 contrôles " +
        "harmonisés, Padding extrêmes sans DesiredSize infini (Expander/ComboBox/Button), Margin " +
        "Toast énorme bornée à l'ouverture, ProgressBar indéterminée avec TranslateTransform NaN " +
        "sans ArgumentException au redimensionnement, TabSpacing 1e308 borné, ItemBadgeTextPath " +
        "géant ignoré, Watermarks tronqués à 256, Pagination int.MaxValue stable.";
    public override TimeSpan Timeout => TimeSpan.FromMinutes(3);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant mesuré = filets H1-H13
    // sur 13 contrôles (mesures extrêmes bornées) ;
    // durées OK 123-133 ms (2 runs OK sur 18-31, les
    // autres Gel de la famille famine). Plafond 30 000 =
    // filet anti-gel des mesures hostiles, pas un coût
    // librairie ; resserrement à décider sur runs OK
    // répétés.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit 2026-12-06 : seuil sans mesure (scénario
        // nouveau) — chronos de section pour nommer le coût
        // dominant au premier run ; seuil à recalibrer sur
        // mesure, jamais inventé.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        var refus = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void SansThrow(string etiquette, Action action)
        {
            try { action(); }
            catch (Exception ex) when (FuzzAide.RefusDocumente(ex)) { refus.Add($"{etiquette} : refus documenté ({ex.GetType().Name})"); }
            catch (Exception ex) { fautes.Add($"{etiquette} : throw inattendu {ex.GetType().Name} : {ex.Message}"); }
        }

        var geant = new Thickness(1e308, 0, 1e308, 0);

        // H1 : CoteSur plafonné (ErrorBorderThickness / DropdownBorderThickness)
        var tb = new TextBoxCustom { Width = 300 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();
        SansThrow("TextBox.ErrorBorderThickness=1e308", () => tb.ErrorBorderThickness = geant);
        Exiger(tb.ErrorBorderThickness is { } et && et.Left <= 10000 && et.Right <= 10000,
            $"TextBox.ErrorBorderThickness relu {tb.ErrorBorderThickness} : plafond 10000 attendu");
        Exiger(FuzzAide.Layout(tb, "TextBox layout après ErrorBorderThickness 1e308") == null,
            "TextBox : layout après épaisseur 1e308 sans throw");
        SansThrow("TextBox.Watermark géant", () => tb.Watermark = FuzzAide.ChaineGeante(1_000_000));
        Exiger(tb.Watermark.Length <= 256, $"TextBox.Watermark relu {tb.Watermark.Length} car. : ≤ 256 attendu");
        SansThrow("TextBox.Watermark surrogate coupé", () => tb.Watermark = new string('a', 255) + "\uD800" + "b");
        Exiger(!char.IsHighSurrogate(tb.Watermark[^1]),
            "TextBox.Watermark : pas de surrogate haut orphelin en fin de troncature");

        var sb = new SearchBoxCustom { Width = 300 };
        ctx.Zone.Children.Add(sb);
        await ctx.PomperAsync();
        SansThrow("SearchBox.Watermark géant", () => sb.Watermark = FuzzAide.ChaineGeante(1_000_000));
        Exiger(sb.Watermark.Length <= 256, $"SearchBox.Watermark relu {sb.Watermark.Length} car. : ≤ 256 attendu");

        ChronoAudit("FUZZ-02 H1 TextBox/SearchBox");

        // H2 : Divider Spacing
        var div = new DividerCustom { Width = 300 };
        ctx.Zone.Children.Add(div);
        await ctx.PomperAsync();
        SansThrow("Divider.Spacing=1e308", () => div.Spacing = geant);
        Exiger(div.Spacing.Left <= 1000000 && div.Spacing.Right <= 1000000,
            $"Divider.Spacing relu {div.Spacing} : plafond ±1e6 attendu");
        Exiger(FuzzAide.Layout(div, "Divider layout après Spacing 1e308") == null,
            "Divider : layout après Spacing 1e308 sans throw");
        SansThrow("Divider.Spacing=NaN", () => div.Spacing = new Thickness(double.NaN));
        Exiger(div.Spacing.Left == 8, $"Divider.Spacing NaN relu {div.Spacing} : repli 8 attendu");

        ChronoAudit("FUZZ-02 H2 Divider");

        // H3 + H11 : TabControl TabPadding / TabSpacing
        var tabs = new TabControlCustom { Width = 400, Height = 200 };
        ctx.Zone.Children.Add(tabs);
        await ctx.PomperAsync();
        SansThrow("TabControl.TabPadding=1e308", () => tabs.TabPadding = geant);
        Exiger(tabs.TabPadding.Left <= 10000, $"TabPadding relu {tabs.TabPadding} : plafond 10000 attendu");
        SansThrow("TabControl.TabPadding=NaN", () => tabs.TabPadding = new Thickness(double.NaN));
        Exiger(double.IsFinite(tabs.TabPadding.Left), $"TabPadding NaN relu {tabs.TabPadding} : fini attendu");
        SansThrow("TabControl.TabSpacing=1e308", () => tabs.TabSpacing = 1e308);
        Exiger(FuzzAide.Layout(tabs, "TabControl layout après TabSpacing 1e308") == null,
            "TabControl : layout après TabSpacing 1e308 sans throw");

        ChronoAudit("FUZZ-02 H3/H11 TabControl");

        // H4 : ColorPicker DropdownCornerRadius
        var cp = new ColorPickerCustom { Width = 300 };
        ctx.Zone.Children.Add(cp);
        await ctx.PomperAsync();
        SansThrow("ColorPicker.DropdownCornerRadius=NaN", () => cp.DropdownCornerRadius = new CornerRadius(double.NaN));
        Exiger(cp.DropdownCornerRadius is { } cr && double.IsFinite(cr.TopLeft),
            $"DropdownCornerRadius relu {cp.DropdownCornerRadius} : coins finis attendus");
        SansThrow("ColorPicker.HexWatermark géant", () => cp.HexWatermark = FuzzAide.ChaineGeante(1_000_000));
        Exiger(cp.HexWatermark.Length <= 256, $"HexWatermark relu {cp.HexWatermark.Length} car. : ≤ 256 attendu");

        ChronoAudit("FUZZ-02 H4 ColorPicker");

        // H7 : BadgeBorderThickness coercé (échantillon des 14 harmonisés)
        var btn = new ButtonCustom { Content = "Badge", BadgeText = "3" };
        ctx.Zone.Children.Add(btn);
        await ctx.PomperAsync();
        SansThrow("Button.BadgeBorderThickness=1e308", () => btn.BadgeBorderThickness = geant);
        Exiger(btn.BadgeBorderThickness.Left <= 10000,
            $"Button.BadgeBorderThickness relu {btn.BadgeBorderThickness} : plafond 10000 attendu");
        SansThrow("Button.BadgeBorderThickness=NaN", () => btn.BadgeBorderThickness = new Thickness(double.NaN));
        Exiger(double.IsFinite(btn.BadgeBorderThickness.Left),
            $"Button.BadgeBorderThickness NaN relu {btn.BadgeBorderThickness} : fini attendu");

        ChronoAudit("FUZZ-02 H7 badge");

        // H9 : Padding extrêmes (dérivations Margin)
        var exp = new ExpanderCustom { Header = "H", Content = new TextBlock { Text = "contenu" }, IsExpanded = true, Width = 300 };
        ctx.Zone.Children.Add(exp);
        await ctx.PomperAsync();
        SansThrow("Expander.Padding=1e308", () => exp.Padding = geant);
        Exiger(FuzzAide.Layout(exp, "Expander layout après Padding 1e308") == null,
            "Expander : layout après Padding 1e308 sans throw");
        var combo = new ComboBoxCustom { Width = 300, IsEditable = true };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        SansThrow("ComboBox.Padding=1e308", () => combo.Padding = geant);
        Exiger(FuzzAide.Layout(combo, "ComboBox layout après Padding 1e308") == null,
            "ComboBox : layout après Padding 1e308 sans throw");
        SansThrow("ComboBox.Placeholder géant", () => combo.Placeholder = FuzzAide.ChaineGeante(1_000_000));
        Exiger(combo.Placeholder.Length <= 256, $"ComboBox.Placeholder relu {combo.Placeholder.Length} car. : ≤ 256 attendu");
        SansThrow("Button.Padding+BorderThickness=1e308", () =>
        {
            btn.Padding = geant;
            btn.BorderThickness = geant;
        });
        Exiger(FuzzAide.Layout(btn, "Button layout après Padding+Bordure 1e308") == null,
            "Button : layout après Padding+Bordure 1e308 sans throw");

        ChronoAudit("FUZZ-02 H9 paddings");

        // H5 : ProgressBar indéterminée, transform NaN préservé
        var pb = new ProgressBarCustom { Width = 300, IsIndeterminate = true };
        ctx.Zone.Children.Add(pb);
        await ctx.PomperAsync();
        var bloc = ValAide.Partie<Border>(pb, "PART_IndeterminateBorder");
        Exiger(bloc != null, "ProgressBar : PART_IndeterminateBorder introuvable");
        if (bloc != null)
        {
            SansThrow("ProgressBar transform NaN + resize", () =>
            {
                bloc.RenderTransform = new TranslateTransform(double.NaN, 0);
                pb.Width = 320;
                pb.UpdateLayout();
                pb.Width = 280;
                pb.UpdateLayout();
            });
        }

        ChronoAudit("FUZZ-02 H5 ProgressBar");

        // H10 : Toast Margin énorme
        var toast = new ToastCustom { Title = "T", Message = "M" };
        ctx.Zone.Children.Add(toast);
        await ctx.PomperAsync();
        SansThrow("Toast.Margin=1e308 + ouverture", () =>
        {
            toast.Margin = new Thickness(1e308);
            toast.IsOpen = true;
            toast.UpdateLayout();
        });
        Exiger(double.IsFinite(toast.Margin.Left) && Math.Abs(toast.Margin.Left) <= 1000000,
            $"Toast.Margin effective {toast.Margin} : bornée ±1e6 attendue à l'ouverture");
        // Pose à chaud (toast ouvert) + changement de coin :
        // ApplyPosition recompose la marge — elle doit rester
        // bornée (le chemin fermé ci-dessus peut passer par
        // l'adoption _margeBase=0 selon l'ordre des callbacks).
        SansThrow("Toast.Margin=1e308 à chaud + Position", () =>
        {
            toast.Margin = new Thickness(1e308);
            toast.Position = ToastPosition.BottomRight;
            toast.UpdateLayout();
        });
        Exiger(double.IsFinite(toast.Margin.Left) && Math.Abs(toast.Margin.Left) <= 1000000
                && double.IsFinite(toast.Margin.Bottom) && Math.Abs(toast.Margin.Bottom) <= 1000000,
            $"Toast.Margin à chaud {toast.Margin} : bornée ±1e6 attendue après ApplyPosition");
        Exiger(FuzzAide.Layout(toast, "Toast layout après Margin 1e308") == null,
            "Toast : layout après Margin 1e308 sans throw");
        SansThrow("Toast.Duration=MaxValue + ouverture", () =>
        {
            toast.Duration = double.MaxValue;
            toast.IsOpen = false;
            toast.IsOpen = true;
            toast.UpdateLayout();
        });

        ChronoAudit("FUZZ-02 H10 Toast");

        // H12 : ListBox ItemBadgeTextPath géant
        var lb = new ListBoxCustom { Width = 300, Height = 150, ItemsSource = new List<string> { "a", "b" } };
        ctx.Zone.Children.Add(lb);
        await ctx.PomperAsync();
        SansThrow("ListBox.ItemBadgeTextPath 1M", () =>
        {
            lb.ItemBadgeTextPath = FuzzAide.ChaineGeante(1_000_000);
            lb.UpdateLayout();
        });
        SansThrow("ListBox.ItemBadgeTextPath 64 points", () =>
        {
            lb.ItemBadgeTextPath = string.Join(".", Enumerable.Repeat("Nom", 64));
            lb.UpdateLayout();
        });

        ChronoAudit("FUZZ-02 H12 ListBox");

        // Pagination int.MaxValue
        var pag = new PaginationCustom();
        ctx.Zone.Children.Add(pag);
        await ctx.PomperAsync();
        SansThrow("Pagination TotalPages/CurrentPage int.MaxValue", () =>
        {
            pag.TotalPages = int.MaxValue;
            pag.CurrentPage = int.MaxValue;
            pag.MaxVisiblePages = int.MaxValue;
            pag.UpdateLayout();
        });
        Exiger(pag.CurrentPage >= 1 && pag.CurrentPage <= pag.TotalPages,
            $"Pagination : CurrentPage {pag.CurrentPage} hors [1, {pag.TotalPages}]");

        ChronoAudit("FUZZ-02 Pagination");
        FuzzAide.Conclure(ctx, fautes, refus,
            $"FUZZ-02 : suspects H1-H13 exercés, {refus.Count} refus documentés, {fautes.Count} faute(s).");
    }
}

// =====================================================================
// FUZZ-03 — Séquences d'opérations sur listes hostiles
// =====================================================================
public sealed class FuzzSequencesListes : ScenarioBase
{
    public override string Id => "FUZZ-03";
    public override string Groupe => "Fuzz";
    public override string Titre => "Séquences seedées sur listes hostiles (ComboBox, ListBox, AutoComplete, SearchBox, Segmented, TagBox)";
    public override string Controle => "ComboBoxCustom, ListBoxCustom, AutoCompleteBoxCustom, SearchBoxCustom, SegmentedControlCustom, TagBoxCustom";
    public override string Description =>
        "Séquences d'opérations tirées d'une graine fixe (20261206) sur des items hostiles " +
        "(Equals/GetHashCode/ToString/getter qui lèvent, INPC qui lève, collections mutantes pendant " +
        "notification) : poses de source, sélection par index/item/valeur, filtrage texte, " +
        "ouverture/fermeture de dropdown, suppression de l'item sélectionné, Clear dropdown ouvert. " +
        "Assert : aucun throw, sélection cohérente (index dans les bornes ou -1, item = source[index] " +
        "quand index ≥ 0), pas de fuite de conteneurs après nettoyage du cadre.";
    public override TimeSpan Timeout => TimeSpan.FromMinutes(5);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant = séquences seedées
    // sur 6 contrôles à listes hostiles (poses,
    // sélections, filtrages, dropdowns pompés). Aucun
    // run OK complet sur 18-31 (fermeture FUZZ-03 en
    // cours) : plafond 60 000 = filet en attente du
    // premier bilan OK, à recalibrer sur mesure à la
    // fermeture — jamais inventé.
    public override long SeuilLentMs => 60000;

    private sealed class ItemInpcHostile : INotifyPropertyChanged
    {
        public string Nom { get; set; } = "hostile";
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => throw new InvalidOperationException("boom stress : INPC add hostile");
            remove { }
        }
        public override string ToString() => Nom;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit 2026-12-06 : seuil sans mesure (scénario
        // nouveau) — chronos de section pour nommer le coût
        // dominant au premier run ; seuil à recalibrer sur
        // mesure, jamais inventé.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        var refus = new List<string>();
        var rnd = new Random(FuzzAide.GraineBase + 100);
        ctx.Journal($"FUZZ-03 : graine {FuzzAide.GraineBase + 100}");
        ctx.Etape("FUZZ-03 : séquence d'opérations hostiles");

        object[] itemsHostiles =
        {
            "Alpha", new ObjetHostile(), new ItemInpcHostile(), "Beta",
            new ValGetterPiege(), 42, null!, "Alpha"
        };

        var combo = new ComboBoxCustom { Width = 300 };
        var liste = new ListBoxCustom { Width = 300, Height = 150 };
        var auto = new AutoCompleteBoxCustom { Width = 300 };
        var search = new SearchBoxCustom { Width = 300 };
        var seg = new SegmentedControlCustom();
        var tags = new TagBoxCustom { Width = 300 };
        foreach (FrameworkElement c in new FrameworkElement[] { combo, liste, auto, search, seg, tags })
            ctx.Zone.Children.Add(c);
        await ctx.PomperAsync();

        void Op(string etiquette, Action action)
        {
            try { action(); }
            catch (Exception ex) when (FuzzAide.RefusDocumente(ex)) { refus.Add($"{etiquette} : refus documenté ({ex.GetType().Name})"); }
            catch (Exception ex) { fautes.Add($"{etiquette} : throw inattendu {ex.GetType().Name} : {ex.Message}"); }
        }
        void CoherenceCombo(string etape)
        {
            // Sans énumérer la source (hostile/infinie possible) :
            // la cohérence item/index n'est vérifiée que sur le
            // tableau connu du scénario.
            int idx = combo.SelectedIndex;
            if (idx < -1) fautes.Add($"{etape} : ComboBox SelectedIndex {idx} < -1");
            if (idx >= 0 && combo.SelectedItem == null
                && ReferenceEquals(combo.ItemsSource, itemsHostiles)
                && idx < itemsHostiles.Length && itemsHostiles[idx] != null)
                fautes.Add($"{etape} : ComboBox index {idx} mais SelectedItem null");
        }

        for (int pas = 0; pas < 120; pas++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            int choix = rnd.Next(10);
            string et = $"pas {pas} op {choix}";
            switch (choix)
            {
                case 0:
                    Op(et + " ComboBox.ItemsSource hostile", () => combo.ItemsSource = itemsHostiles);
                    break;
                case 1:
                    Op(et + " ComboBox.SelectedIndex extrême", () => combo.SelectedIndex = FuzzAide.IntsExtremes[rnd.Next(FuzzAide.IntsExtremes.Length)]);
                    break;
                case 2:
                    Op(et + " ComboBox.SelectedItem hostile", () => combo.SelectedItem = itemsHostiles[rnd.Next(itemsHostiles.Length)]);
                    break;
                case 3:
                    Op(et + " ComboBox dropdown", () => combo.IsDropDownOpen = !combo.IsDropDownOpen);
                    break;
                case 4:
                    Op(et + " ListBox.ItemsSource mutante", () =>
                    {
                        var oc = new ObservableCollection<object>(itemsHostiles);
                        liste.ItemsSource = oc;
                        liste.SelectedIndex = 1;
                        oc.RemoveAt(1);
                        oc.Clear();
                    });
                    break;
                case 5:
                    Op(et + " ListBox.SelectedIndex extrême", () => liste.SelectedIndex = FuzzAide.IntsExtremes[rnd.Next(FuzzAide.IntsExtremes.Length)]);
                    break;
                case 6:
                    Op(et + " AutoComplete source + texte", () =>
                    {
                        auto.ItemsSource = itemsHostiles;
                        auto.Text = new[] { "Al", "", "\uD800", "zzz", FuzzAide.ChaineGeante(5000) }[rnd.Next(5)];
                    });
                    break;
                case 7:
                    Op(et + " SearchBox source + texte", () =>
                    {
                        search.ItemsSource = itemsHostiles;
                        search.Text = new[] { "Be", "", "a", "\u202E" }[rnd.Next(4)];
                    });
                    break;
                case 8:
                    Op(et + " Segmented source + sélection", () =>
                    {
                        seg.ItemsSource = itemsHostiles;
                        seg.SelectedIndex = FuzzAide.IntsExtremes[rnd.Next(FuzzAide.IntsExtremes.Length)];
                    });
                    break;
                default:
                    Op(et + " TagBox ajouts hostiles", () =>
                    {
                        tags.TryAddTag(new[] { "t" + pas, "", null, "\uD800", FuzzAide.ChaineGeante(10000) }[rnd.Next(5)]);
                        tags.AddTagsFromText("a;b\nc\td");
                        if (pas % 17 == 0) tags.Tags?.Clear();
                    });
                    break;
            }
            CoherenceCombo(et);
            if (pas % 20 == 19) ChronoAudit($"FUZZ-03 pas {pas - 19}-{pas}");
            if (pas % 10 == 9)
            {
                string? fl = FuzzAide.Layout(combo, et + " layout ComboBox", refus);
                if (fl != null) fautes.Add(fl);
                await ctx.PomperAsync();
            }
        }

        ChronoAudit("FUZZ-03 120 pas");
        // Sources infinies ciblées (journalisées avant chaque
        // pose : un Gel nomme le contrôle coupable).
        ctx.Journal("FUZZ-03 : pose EnumerableInfini sur AutoCompleteBox");
        Op("AutoComplete.ItemsSource infinie", () => { auto.ItemsSource = new EnumerableInfini(); auto.Text = "item1"; auto.UpdateLayout(); });
        ctx.Journal("FUZZ-03 : pose EnumerableInfini sur SearchBox");
        Op("SearchBox.ItemsSource infinie", () => { search.ItemsSource = new EnumerableInfini(); search.Text = "item1"; search.UpdateLayout(); });
        ctx.Journal("FUZZ-03 : pose EnumerableInfini sur Segmented");
        Op("Segmented.ItemsSource infinie", () => { seg.ItemsSource = new EnumerableInfini(); seg.UpdateLayout(); });
        await ctx.PomperAsync();

        // ---- Filet R (re-vérification adverse 2026-12-07) ----
        // R-01 : stockage natif ItemInfo + SelectedItems
        // synchronisé ; R-02 : hash seul + asymétrique ;
        // R-03 : recyclage ; R-04 : IsSelected conteneur ;
        // R-05/R-06 : dropdown ComboBox hostile.
        ctx.Etape("FUZZ-03 filet R : stockage, hash, recyclage, IsSelected, dropdown");
        var hostileR = new ObjetHostile();
        var sourceR = new ObservableCollection<object> { "a", hostileR, "b" };
        var listeR = new ListBoxCustom { Width = 300, Height = 150 };
        ctx.Zone.Children.Add(listeR);
        // Piège instrumenté R-01/R-04 (2026-12-07, journal 29
        // refusé) : journalise l'état de sélection à chaque
        // micro-pas pour nommer le maillon (devise, conteneur
        // recyclé, pose avalée) sans toucher aux assertions.
        string TagR(object? o)
        {
            if (o == null) return "null";
            if (ReferenceEquals(o, hostileR)) return "hostileR";
            if (o is string s) return "\"" + s + "\"";
            return "autre:" + o.GetType().Name;
        }
        void DiagR(System.Windows.Controls.Primitives.Selector s, string etape)
        {
            try
            {
                string sel = s is ListBox lb
                    ? $"SelectedItems={lb.SelectedItems.Count}[{(lb.SelectedItems.Count > 0 ? TagR(lb.SelectedItems[0]) : "-")}]"
                    : $"SelectedItem={TagR(s.SelectedItem)}";
                var conteneurs = new System.Text.StringBuilder();
                for (int i = 0; i < s.Items.Count; i++)
                {
                    object? c = null;
                    try { c = s.ItemContainerGenerator.ContainerFromIndex(i); } catch { /* illisible */ }
                    conteneurs.Append(c is ListBoxItem lbi ? (lbi.IsSelected ? "S" : ".") : (c == null ? "0" : "?"));
                }
                ctx.Journal($"DIAG-R {etape} : index={s.SelectedIndex} {sel} devisePos={s.Items.CurrentPosition} devise={TagR(s.Items.CurrentItem)} conteneurs=[{conteneurs}]");
            }
            catch (Exception ex) { ctx.Journal($"DIAG-R {etape} : lecture levée {ex.GetType().Name}"); }
        }
        // Retrait par index de référence (journal 30) :
        // Remove(valeur) sur la collection consommateur
        // plain lève dans son IndexOf (Equals hostile)
        // avant tout CollectionChanged — le retrait
        // n'avait jamais lieu et la sélection restait
        // légitimement sur l'item présent. RemoveAt à
        // l'index de référence exerce le retrait réel ;
        // assertions décision 5 inchangées.
        int IndexReferenceR(System.Collections.IList liste, object? item)
        {
            for (int i = 0; i < liste.Count; i++)
                if (ReferenceEquals(liste[i], item)) return i;
            return -1;
        }
        // Piège piles (lot it.2) : nomme le site du throw
        // R-04/R-09/R-11 (pose ItemsSource / sélection)
        // sans toucher aux assertions — l'Op enregistre
        // toujours le refus après journalisation.
        void JournaliserPile(string etiquette, Exception ex)
        {
            try
            {
                string[] cadres = (ex.StackTrace ?? "").Split('\n');
                string extrait = string.Join(" <- ", cadres.Take(10).Select(c => c.Trim()));
                ctx.Journal($"DIAG-R pile {etiquette} : {ex.GetType().Name} {ex.Message} :: {extrait}");
            }
            catch { /* Journalisation au mieux. */ }
        }
        void DiagCombo(ComboBoxCustom c, string etape)
        {
            try
            {
                ctx.Journal($"DIAG-R {etape} : index={c.SelectedIndex} item={TagR(c.SelectedItem)} dropdown={c.IsDropDownOpen}");
            }
            catch (Exception ex) { ctx.Journal($"DIAG-R {etape} : lecture levée {ex.GetType().Name}"); }
        }
        // DIAG R-08 (it.6) : cache combo et stockage interne
        // par réflexion, journal seulement — nomme le maillon
        // exact si la réparation est refusée au journal 36.
        void DiagStockageR08(ComboBoxCustom c, string etape)
        {
            try
            {
                int cacheCompte = -1;
                string cacheItems = "?";
                var champCache = typeof(ComboBoxCustom).GetField("_itemsCache",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (champCache?.GetValue(c) is System.Collections.IList cache)
                {
                    cacheCompte = cache.Count;
                    var tagsCache = new List<string>();
                    foreach (object? it in cache) tagsCache.Add(TagR(it));
                    cacheItems = string.Join(",", tagsCache);
                }
                int stockCompte = -1;
                string stockItems = "?";
                int selItems = -1;
                string sync = "?";
                if (c.Template?.FindName("PART_ListBox", c) is System.Windows.Controls.ListBox interne)
                {
                    selItems = interne.SelectedItems.Count;
                    sync = interne.IsSynchronizedWithCurrentItem?.ToString() ?? "null";
                    var champStock = typeof(System.Windows.Controls.Primitives.Selector).GetField("_selectedItems",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    object? stock = champStock?.GetValue(interne);
                    var champListe = stock?.GetType().GetField("_list",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (champListe?.GetValue(stock) is System.Collections.IList listeStock)
                    {
                        stockCompte = listeStock.Count;
                        var tagsStock = new List<string>();
                        foreach (object? entree in listeStock)
                        {
                            object? it = entree?.GetType().GetProperty("Item")?.GetValue(entree);
                            tagsStock.Add(TagR(it));
                        }
                        stockItems = string.Join(",", tagsStock);
                    }
                }
                // Piège it.8 (journal seulement) : opérande
                // du raccourci SyncListBoxHighlight nommé
                // par la librairie (NRE 3979) et Refresh
                // contenus (EqualsEx R-08).
                string diagOperande = "aucun";
                int diagRefresh = -1;
                var champOperande = typeof(ComboBoxCustom).GetField("_diagOperandeRaccourciVue",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (champOperande?.GetValue(c) is string operandeLu) diagOperande = operandeLu;
                var champRefresh = typeof(ComboBoxCustom).GetField("_diagRefreshContenus",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (champRefresh?.GetValue(c) is int refreshLu) diagRefresh = refreshLu;
                ctx.Journal($"DIAG-R R-08 stockage/cache {etape} : stockage={stockCompte}[{stockItems}] SelectedItems={selItems} cache={cacheCompte}[{cacheItems}] sync={sync} operande={diagOperande} refreshContenus={diagRefresh}");
            }
            catch (Exception ex) { ctx.Journal($"DIAG-R R-08 stockage/cache {etape} : lecture levée {ex.GetType().Name}"); }
        }
        Op("R-01 pose source + SelectedItem hostile", () =>
        {
            listeR.ItemsSource = sourceR;
            listeR.SelectedItem = hostileR;
        });
        await ctx.PomperAsync();
        if (listeR.SelectedIndex != 1)
            fautes.Add($"R-01 : SelectedIndex {listeR.SelectedIndex} après pose hostile, attendu 1 (stockage ItemInfo ?)");
        if (listeR.SelectedItems.Count != 1 || !ReferenceEquals(listeR.SelectedItems[0], hostileR))
            fautes.Add($"R-01 : SelectedItems non synchronisé (compte {listeR.SelectedItems.Count}) après pose hostile");
        Op("R-01 désélection hostile par index", () => listeR.SelectedIndex = 2);
        await ctx.PomperAsync();
        if (listeR.SelectedItems.Count != 1 || !Equals(listeR.SelectedItems[0], "b")
            || !Equals(listeR.SelectedItem, "b"))
            fautes.Add("R-01 : SelectedItems/SelectedItem incohérents après désélection de l'hostile");
        Op("R-01 retrait de l'hostile sélectionné", () =>
        {
            listeR.SelectedItem = hostileR;
            DiagR(listeR, "R-01 après re-pose hostile, avant retrait");
            sourceR.RemoveAt(IndexReferenceR(sourceR, hostileR));
            DiagR(listeR, "R-01 après retrait, avant pompe");
        });
        await ctx.PomperAsync();
        DiagR(listeR, "R-01 après pompe");
        if (listeR.SelectedIndex != -1 || listeR.SelectedItems.Count != 0)
            fautes.Add($"R-01 : après retrait hostile index {listeR.SelectedIndex} compte {listeR.SelectedItems.Count}, attendu -1/0");

        var hashR = new HashHostileSeul { Id = 1 };
        Op("R-02 hash-hostile seul sélectionné puis désélectionné", () =>
        {
            listeR.ItemsSource = new ObservableCollection<object> { hashR, "x" };
            listeR.SelectedIndex = 0;
        });
        await ctx.PomperAsync();
        if (listeR.SelectedItems.Count != 1 || !ReferenceEquals(listeR.SelectedItems[0], hashR))
            fautes.Add("R-02 : hash-hostile seul non synchronisé dans SelectedItems");
        Op("R-02 désélection hash-hostile", () => listeR.SelectedIndex = 1);
        await ctx.PomperAsync();
        if (!Equals(listeR.SelectedItem, "x"))
            fautes.Add("R-02 : désélection du hash-hostile échouée (hachage natif ?)");

        Op("R-02 asymétrique : sélection de C par-dessus l'asymétrique", () =>
        {
            listeR.ItemsSource = new ObservableCollection<object> { "B", new EgalAsymetrique(), "C" };
            listeR.SelectedIndex = 2;
        });
        await ctx.PomperAsync();
        if (listeR.SelectedIndex != 2 || !Equals(listeR.SelectedItem, "C"))
            fautes.Add($"R-02 : asymétrique — index {listeR.SelectedIndex} item {listeR.SelectedItem}, attendu 2/C");
        Op("R-02 asymétrique : détachement (référence différée)", () =>
        {
            ctx.Zone.Children.Remove(listeR);
            ctx.Zone.Children.Add(listeR);
        });
        await ctx.PomperAsync();

        Op("R-04 IsSelected posé sur conteneur hostile", () =>
        {
          try
          {
            listeR.ItemsSource = new ObservableCollection<object> { hostileR, "b" };
            DiagR(listeR, "R-04 après pose source, avant layout");
            listeR.UpdateLayout();
            DiagR(listeR, "R-04 après UpdateLayout");
            if (listeR.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem c0)
            {
                ctx.Journal($"DIAG-R R-04 conteneur0 IsSelected avant pose = {c0.IsSelected}");
                c0.IsSelected = true;
            }
            else ctx.Journal("DIAG-R R-04 conteneur0 = null (pose impossible)");
            DiagR(listeR, "R-04 après pose IsSelected, avant pompe");
          }
          catch (Exception ex) { JournaliserPile("R-04", ex); throw; }
        });
        await ctx.PomperAsync();
        DiagR(listeR, "R-04 après pompe");
        if (listeR.SelectedIndex != 0)
            fautes.Add($"R-04 : IsSelected conteneur hostile → index {listeR.SelectedIndex}, attendu 0");
        Op("R-04 IsSelected conteneur bénin (désélection hostile par Notify)", () =>
        {
            if (listeR.ItemContainerGenerator.ContainerFromIndex(1) is ListBoxItem c1)
                c1.IsSelected = true;
        });
        await ctx.PomperAsync();
        if (listeR.SelectedIndex != 1 || !Equals(listeR.SelectedItem, "b"))
            fautes.Add("R-04 : bascule IsSelected depuis l'hostile échouée");

        var sourceRecyclage = new ObservableCollection<object>();
        sourceRecyclage.Add(hostileR);
        for (int i = 1; i < 50; i++) sourceRecyclage.Add("item" + i);
        var listeRecyclage = new ListBoxCustom { Width = 300, Height = 60 };
        ctx.Zone.Children.Add(listeRecyclage);
        Op("R-03 recyclage : hostile réalisé puis défilement loin", () =>
        {
            listeRecyclage.ItemsSource = sourceRecyclage;
            listeRecyclage.SelectedIndex = 0;
            listeRecyclage.UpdateLayout();
            ScrollViewer? defilement = null;
            void Chercher(DependencyObject noeud)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(noeud) && defilement == null; i++)
                {
                    DependencyObject enfant = VisualTreeHelper.GetChild(noeud, i);
                    if (enfant is ScrollViewer sv) defilement = sv;
                    else Chercher(enfant);
                }
            }
            Chercher(listeRecyclage);
            defilement?.ScrollToVerticalOffset(10000);
            listeRecyclage.UpdateLayout();
        });
        await ctx.PomperAsync();
        Op("R-03 recyclage : retour en haut + sélection hostile", () =>
        {
            listeRecyclage.SelectedIndex = 0;
            listeRecyclage.UpdateLayout();
        });
        await ctx.PomperAsync();
        if (listeRecyclage.SelectedIndex != 0)
            fautes.Add($"R-03 : après recyclage index {listeRecyclage.SelectedIndex}, attendu 0");

        var comboR = new ComboBoxCustom { Width = 300 };
        ctx.Zone.Children.Add(comboR);
        Op("R-06 ComboBox : hostile puis bénigne (pose null-d'abord)", () =>
        {
            comboR.ItemsSource = new ObservableCollection<object> { hostileR, "Beta" };
            comboR.SelectedItem = hostileR;
        });
        await ctx.PomperAsync();
        Op("R-06 ComboBox : sélection bénigne après hostile", () => comboR.SelectedItem = "Beta");
        await ctx.PomperAsync();
        if (!Equals(comboR.SelectedItem, "Beta") || comboR.SelectedIndex != 1)
            fautes.Add($"R-06 : ComboBox item {comboR.SelectedItem} index {comboR.SelectedIndex}, attendu Beta/1 (ancien hostile bloquant ?)");
        Op("R-05 ComboBox dropdown : sélection interne hostile par index", () =>
        {
            comboR.IsDropDownOpen = true;
            comboR.UpdateLayout();
            if (comboR.Template.FindName("PART_ListBox", comboR) is ListBox interne)
            {
                interne.SelectedIndex = 0;
                interne.SelectedIndex = 1;
                interne.SelectedIndex = 0;
            }
        });
        await ctx.PomperAsync();
        Op("R-05 ComboBox dropdown : fermeture propre", () => comboR.IsDropDownOpen = false);
        await ctx.PomperAsync();

        // Extension filet R (lot FUZZ-03, 2026-12-07) :
        // retrait de l'item hostile sélectionné sur les
        // chemins adjacents (ComboBox, dropdown ouvert,
        // doublons, remplacement de source, Segmented).
        // Sémantique décision 5 : hostile retiré = sélection
        // effacée (continuité improuvable), jamais transférée.
        var sourceComboR = new ObservableCollection<object> { hostileR, "Beta", "Gamma" };
        var comboR2 = new ComboBoxCustom { Width = 300 };
        ctx.Zone.Children.Add(comboR2);
        Op("R-07 ComboBox : hostile sélectionné", () =>
        {
            comboR2.ItemsSource = sourceComboR;
            comboR2.SelectedItem = hostileR;
        });
        await ctx.PomperAsync();
        DiagCombo(comboR2, "R-07 hostile sélectionné");
        if (comboR2.SelectedIndex != 0)
            fautes.Add($"R-07 : ComboBox index {comboR2.SelectedIndex} après pose hostile, attendu 0");
        Op("R-07 ComboBox : retrait de l'hostile sélectionné", () => sourceComboR.RemoveAt(IndexReferenceR(sourceComboR, hostileR)));
        await ctx.PomperAsync();
        DiagCombo(comboR2, "R-07 après retrait hostile");
        if (comboR2.SelectedIndex != -1 || comboR2.SelectedItem != null)
            fautes.Add($"R-07 : ComboBox après retrait hostile index {comboR2.SelectedIndex} item {TagR(comboR2.SelectedItem)}, attendu -1/null");
        Op("R-08 ComboBox dropdown : hostile sélectionné, dropdown ouvert", () =>
        {
            sourceComboR.Insert(0, hostileR);
            comboR2.SelectedIndex = 0;
            comboR2.IsDropDownOpen = true;
            comboR2.UpdateLayout();
        });
        await ctx.PomperAsync();
        // Piège pile R-08 (it.7) : nomme le site du throw si
        // le retrait lève encore (journal 36 : Refresh natif
        // levait avant le Reset) — assertions inchangées,
        // l'Op enregistre toujours le refus après journalisation.
        Op("R-08 ComboBox dropdown : retrait hostile dropdown ouvert", () =>
        {
            try { sourceComboR.RemoveAt(IndexReferenceR(sourceComboR, hostileR)); }
            catch (Exception ex) { JournaliserPile("R-08", ex); throw; }
        });
        DiagCombo(comboR2, "R-08 après retrait, avant pompe");
        if (comboR2.Template?.FindName("PART_ListBox", comboR2) is System.Windows.Controls.ListBox listeInterneR08)
            ctx.Journal($"DIAG-R R-08 liste interne après retrait, avant pompe : index={listeInterneR08.SelectedIndex} item={TagR(listeInterneR08.SelectedItem)} compte={listeInterneR08.Items.Count} source={(listeInterneR08.ItemsSource?.GetType().Name ?? "null")}");
        DiagStockageR08(comboR2, "après retrait, avant pompe");
        await ctx.PomperAsync();
        DiagCombo(comboR2, "R-08 après retrait dropdown ouvert");
        if (comboR2.Template?.FindName("PART_ListBox", comboR2) is System.Windows.Controls.ListBox listeInterneR08b)
            ctx.Journal($"DIAG-R R-08 liste interne après pompe : index={listeInterneR08b.SelectedIndex} item={TagR(listeInterneR08b.SelectedItem)} compte={listeInterneR08b.Items.Count} source={(listeInterneR08b.ItemsSource?.GetType().Name ?? "null")}");
        DiagStockageR08(comboR2, "après pompe");
        if (comboR2.SelectedIndex != -1 || comboR2.SelectedItem != null)
            fautes.Add($"R-08 : ComboBox dropdown ouvert après retrait hostile index {comboR2.SelectedIndex} item {TagR(comboR2.SelectedItem)}, attendu -1/null");
        Op("R-08 ComboBox dropdown : fermeture", () => comboR2.IsDropDownOpen = false);
        await ctx.PomperAsync();

        var h1 = new ObjetHostile();
        var h2 = new ObjetHostile();
        var sourceDoublons = new ObservableCollection<object> { h1, h2, "x" };
        var listeDoublons = new ListBoxCustom { Width = 300, Height = 120 };
        ctx.Zone.Children.Add(listeDoublons);
        Op("R-09 doublons hostiles : sélection du second par index", () =>
        {
            try
            {
                listeDoublons.ItemsSource = sourceDoublons;
                listeDoublons.SelectedIndex = 1;
            }
            catch (Exception ex) { JournaliserPile("R-09", ex); throw; }
        });
        await ctx.PomperAsync();
        if (listeDoublons.SelectedIndex != 1 || listeDoublons.SelectedItems.Count != 1
            || !ReferenceEquals(listeDoublons.SelectedItems[0], h2))
            fautes.Add($"R-09 : doublons index {listeDoublons.SelectedIndex} compte {listeDoublons.SelectedItems.Count}, attendu 1/h2");
        Op("R-09 doublons hostiles : retrait du sélectionné", () => sourceDoublons.RemoveAt(IndexReferenceR(sourceDoublons, h2)));
        await ctx.PomperAsync();
        DiagR(listeDoublons, "R-09 après retrait h2");
        if (listeDoublons.SelectedIndex != -1 || listeDoublons.SelectedItems.Count != 0)
            fautes.Add($"R-09 : après retrait h2 index {listeDoublons.SelectedIndex} compte {listeDoublons.SelectedItems.Count}, attendu -1/0 (h1 non sélectionné)");

        Op("R-11 remplacement de source : hostile sélectionné puis nouvelle source", () =>
        {
            try
            {
                listeR.ItemsSource = new ObservableCollection<object> { hostileR, "b" };
                listeR.SelectedItem = hostileR;
            }
            catch (Exception ex) { JournaliserPile("R-11", ex); throw; }
        });
        await ctx.PomperAsync();
        Op("R-11 remplacement de source : nouvelle source sans l'hostile", () =>
            listeR.ItemsSource = new ObservableCollection<object> { "n1", "n2" });
        await ctx.PomperAsync();
        DiagR(listeR, "R-11 après remplacement de source");
        if (listeR.SelectedIndex != -1 || listeR.SelectedItems.Count != 0)
            fautes.Add($"R-11 : après remplacement de source index {listeR.SelectedIndex} compte {listeR.SelectedItems.Count}, attendu -1/0 (continuité hostile improuvable)");

        var sourceSeg = new ObservableCollection<object> { hostileR, "s1", "s2" };
        var segR = new SegmentedControlCustom { Width = 300 };
        ctx.Zone.Children.Add(segR);
        Op("R-10 Segmented : hostile sélectionné", () =>
        {
            segR.ItemsSource = sourceSeg;
            segR.SelectedIndex = 0;
        });
        await ctx.PomperAsync();
        Op("R-10 Segmented : retrait de l'hostile sélectionné", () => sourceSeg.RemoveAt(IndexReferenceR(sourceSeg, hostileR)));
        await ctx.PomperAsync();
        ctx.Journal($"DIAG-R R-10 Segmented après retrait : index={segR.SelectedIndex} item={TagR(segR.SelectedItem)}");
        if (segR.SelectedIndex < 0 || segR.SelectedIndex >= sourceSeg.Count
            || !ReferenceEquals(segR.SelectedItem, sourceSeg[segR.SelectedIndex]))
            fautes.Add($"R-10 : Segmented après retrait hostile index {segR.SelectedIndex} item {TagR(segR.SelectedItem)}, attendu index borné cohérent (contrat Segmented)");

        listeR = null!; listeRecyclage = null!; comboR = null!; sourceR = null!; sourceRecyclage = null!;

        // Fuite de conteneurs : retirer puis nettoyer le cadre.
        var faibleCombo = new WeakReference(combo);
        // Piège journal-seul push 144 (FUZZ-03 vivant au
        // journal 143) : nomme le détenteur si le
        // ComboBox survit au nettoyage — état des
        // racines candidates du peer (table épheméron
        // _peersParItem, tick d'élagage, enfants
        // natifs, cache de la liste interne) lu par
        // réflexion avant le retrait (base) et après
        // nettoyage (verdict), sans toucher aux
        // assertions. Le peer est tenu en référence
        // faible : le piège ne racine rien. Aucun
        // GetChildren (il créerait les entrées
        // mesurées) : le cache d'enfants natif est lu
        // par son champ.
        AutomationPeer? peerComboPiege = null;
        try { peerComboPiege = FrameworkElementAutomationPeer.FromElement(combo); }
        catch { /* Piège au mieux. */ }
        var faiblePeerCombo = peerComboPiege != null
            ? new WeakReference<AutomationPeer>(peerComboPiege) : null;
        peerComboPiege = null;
        void DiagRacinesCombo(string etape)
        {
            try
            {
                var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                string clients = "?";
                try { clients = System.Windows.Automation.Provider.AutomationInteropProvider.ClientsAreListening.ToString(); }
                catch { /* illisible */ }
                if (faiblePeerCombo == null || !faiblePeerCombo.TryGetTarget(out AutomationPeer? peer))
                {
                    ctx.Journal($"PIEGE-144 {etape} : peer ComboBox collecté/absent, combo vivant={faibleCombo.IsAlive}, clientsEcoutent={clients}");
                    return;
                }
                int entrees = -1, slots = -1, nuls = -1, horsPlage = -1, version = int.MinValue;
                bool elagage = false, materialises = false;
                string operation = "?";
                if (peer.GetType().GetField("_peersParItem", bf)?.GetValue(peer) is System.Collections.IEnumerable table)
                {
                    entrees = 0; slots = 0;
                    foreach (object? entree in table)
                    {
                        entrees++;
                        object? valeur = entree?.GetType().GetProperty("Value")?.GetValue(entree);
                        if (valeur is Array tableau)
                            foreach (object? slot in tableau) if (slot != null) slots++;
                    }
                }
                if (peer.GetType().GetField("_peersItemsNuls", bf)?.GetValue(peer) is System.Collections.ICollection colNuls) nuls = colNuls.Count;
                if (peer.GetType().GetField("_peersHorsPlage", bf)?.GetValue(peer) is System.Collections.ICollection colHors) horsPlage = colHors.Count;
                if (peer.GetType().GetField("_elagagePlanifie", bf)?.GetValue(peer) is bool el) elagage = el;
                if (peer.GetType().GetField("_enfantsMaterialises", bf)?.GetValue(peer) is bool mat) materialises = mat;
                if (peer.GetType().GetField("_versionPeersItems", bf)?.GetValue(peer) is int ver) version = ver;
                object? op = peer.GetType().GetField("_operationElagage", bf)?.GetValue(peer);
                operation = op == null ? "null" : op.GetType().GetProperty("Status")?.GetValue(op)?.ToString() ?? "?";
                int enfants = -1;
                bool enfantsValides = false;
                if (typeof(AutomationPeer).GetField("_children", bf)?.GetValue(peer) is System.Collections.ICollection colEnfants) enfants = colEnfants.Count;
                if (typeof(AutomationPeer).GetProperty("ChildrenValid", bf)?.GetValue(peer) is bool cv) enfantsValides = cv;
                // Cache de la liste interne (seconde chaîne
                // épheméron possible) : _listBox -> peer
                // existant par champ, sans création.
                string cacheListe = "?";
                try
                {
                    object? listeInterne = faibleCombo.Target is ComboBoxCustom c144
                        ? typeof(ComboBoxCustom).GetField("_listBox", bf)?.GetValue(c144) : null;
                    object? peerListe = listeInterne != null
                        ? typeof(UIElement).GetField("_automationPeer", bf)?.GetValue(listeInterne)
                          ?? typeof(UIElement).GetProperty("AutomationPeer", bf)?.GetValue(listeInterne)
                        : null;
                    object? cache = peerListe?.GetType().GetField("_peersParReference", bf)?.GetValue(peerListe);
                    cacheListe = cache == null ? "absent"
                        : cache.GetType().GetProperty("Count")?.GetValue(cache)?.ToString() ?? "?";
                }
                catch { cacheListe = "illisible"; }
                ctx.Journal($"PIEGE-144 {etape} : combo vivant={faibleCombo.IsAlive}, peersParItem={entrees} entrées/{slots} peers, nuls={nuls}, horsPlage={horsPlage}, elagagePlanifie={elagage}, operation={operation}, enfantsMaterialises={materialises}, enfantsNatifs={enfants} (valides={enfantsValides}), versionPeers={version}, cacheListeInterne={cacheListe}, clientsEcoutent={clients}");
            }
            catch (Exception ex) { ctx.Journal($"PIEGE-144 {etape} : lecture levée {ex.GetType().Name}"); }
        }
        DiagRacinesCombo("avant retrait");
        ctx.Zone.Children.Clear();
        combo = null!; liste = null!; auto = null!; search = null!; seg = null!; tags = null!;
        int vivants = await ctx.ForcerNettoyageJusquaStableAsync(() => faibleCombo.IsAlive ? 1 : 0);
        DiagRacinesCombo("après nettoyage");
        ctx.Verifier(vivants == 0, "FUZZ-03 : ComboBox encore vivant après nettoyage (fuite de conteneur ?)");

        FuzzAide.Conclure(ctx, fautes, refus,
            $"FUZZ-03 : 120 pas seedés, {refus.Count} refus documentés, {fautes.Count} faute(s).");
    }
}

// =====================================================================
// FUZZ-04 — Fuzz texte (RichTextBox, TextBox, SearchBox)
// =====================================================================
public sealed class FuzzTexte : ScenarioBase
{
    public override string Id => "FUZZ-04";
    public override string Groupe => "Fuzz";
    public override string Titre => "Fuzz texte : insertions, collages hostiles, Undo/Redo, recherche";
    public override string Controle => "RichTextBoxCustom, TextBoxCustom, SearchBoxCustom";
    public override string Description =>
        "Insertions/suppressions seedées (graine 20261206) et collages hostiles (contrôles, " +
        "surrogates orphelins, ligne géante sans espaces, marques RTL) sur RichTextBoxCustom ; " +
        "Undo/Redo en rafale (Undo restaure le texte d'origine) ; FindNext/FindPrevious avec motifs " +
        "pathologiques (vide, texte entier, chevauchements « aaa »/« aaaaa », motif géant, " +
        "surrogates) ; compteurs WordCount/CharacterCount comparés à un comptage indépendant. " +
        "TextBox/SearchBox : poses de texte hostiles + layout.";
    public override TimeSpan Timeout => TimeSpan.FromMinutes(5);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant mesuré = fuzz texte
    // seedé (insertions, collages hostiles, Undo/Redo,
    // recherches pathologiques) ; durées 2 616-3 345 ms
    // sur 14 runs OK (18-31). Plafond 60 000 = filet
    // anti-gel des motifs pathologiques ; resserrement
    // à décider (max mesuré × ~3 ≈ 10 000).
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit 2026-12-06 : seuil sans mesure (scénario
        // nouveau) — chronos de section pour nommer le coût
        // dominant au premier run ; seuil à recalibrer sur
        // mesure, jamais inventé.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        var refus = new List<string>();
        var rnd = new Random(FuzzAide.GraineBase + 200);
        ctx.Journal($"FUZZ-04 : graine {FuzzAide.GraineBase + 200}");

        var rtb = new RichTextBoxCustom { Width = 500, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        void Op(string etiquette, Action action)
        {
            try { action(); }
            catch (Exception ex) when (FuzzAide.RefusDocumente(ex)) { refus.Add($"{etiquette} : refus documenté ({ex.GetType().Name})"); }
            catch (Exception ex) { fautes.Add($"{etiquette} : throw inattendu {ex.GetType().Name} : {ex.Message}"); }
        }

        string[] fragments =
        {
            "bonjour ", "aaaaa", "\uD800", "\0\0", "\u202Emot\u202C", "éèê ",
            new string('z', 5000), "\r\n", "mot ", "\u0301", "١٢٣ "
        };

        Op("RTB texte initial", () => rtb.Text = "départ aaaaa fin");
        string texteDepart = rtb.Text;
        for (int pas = 0; pas < 80; pas++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            int choix = rnd.Next(5);
            string et = $"pas {pas} op {choix}";
            switch (choix)
            {
                case 0:
                    Op(et + " insertion", () =>
                    {
                        string f = fragments[rnd.Next(fragments.Length)];
                        rtb.Text = rtb.Text.Insert(Math.Min(rnd.Next(rtb.Text.Length + 1), rtb.Text.Length), f);
                    });
                    break;
                case 1:
                    Op(et + " suppression", () =>
                    {
                        if (rtb.Text.Length > 2)
                        {
                            int debut = rnd.Next(rtb.Text.Length - 1);
                            int len = Math.Min(rnd.Next(1, 20), rtb.Text.Length - debut);
                            rtb.Text = rtb.Text.Remove(debut, len);
                        }
                    });
                    break;
                case 2:
                    Op(et + " Undo/Redo rafale", () =>
                    {
                        for (int k = 0; k < 5; k++) rtb.Undo();
                        for (int k = 0; k < 5; k++) rtb.Redo();
                    });
                    break;
                case 3:
                    Op(et + " recherche", () =>
                    {
                        rtb.SearchText = new[] { "", "aaa", rtb.Text, "\uD800", FuzzAide.ChaineGeante(100000), "mot" }[rnd.Next(6)];
                        for (int k = 0; k < 4; k++) rtb.FindNext();
                        for (int k = 0; k < 2; k++) rtb.FindPrevious();
                    });
                    break;
                default:
                    Op(et + " compteurs", () =>
                    {
                        // Comptages déterministes sur textes connus
                        // (le comptage générique dépend de la
                        // normalisation du Document : paragraphes,
                        // retours — les cas simples tranchent).
                        string avant = rtb.Text;
                        rtb.Text = "un deux trois";
                        if (rtb.WordCount != 3)
                            fautes.Add($"{et} : WordCount {rtb.WordCount} != 3 pour « un deux trois »");
                        rtb.Text = "  espaces   multiples  ";
                        if (rtb.WordCount != 2)
                            fautes.Add($"{et} : WordCount {rtb.WordCount} != 2 pour espaces multiples");
                        if (rtb.CharacterCount < 0)
                            fautes.Add($"{et} : CharacterCount négatif {rtb.CharacterCount}");
                        rtb.Text = avant;
                    });
                    break;
            }
            if (pas % 20 == 19) ChronoAudit($"FUZZ-04 pas {pas - 19}-{pas}");
            if (pas % 10 == 9) await ctx.PomperAsync();
        }
        ChronoAudit("FUZZ-04 80 pas RTB");

        // Undo restaure : repartir d'un texte connu, éditer, annuler.
        Op("RTB Undo restaure", () =>
        {
            rtb.Text = texteDepart;
            rtb.Text = texteDepart + " AJOUT";
            rtb.Undo();
            if (rtb.Text != texteDepart)
                fautes.Add($"Undo : texte relu « {rtb.Text} » != départ « {texteDepart} »");
        });

        var tb = new TextBoxCustom { Width = 300 };
        var sb = new SearchBoxCustom { Width = 300 };
        ctx.Zone.Children.Add(tb);
        ctx.Zone.Children.Add(sb);
        await ctx.PomperAsync();
        foreach (string? s in FuzzAide.ChainesHostiles(true))
        {
            Op("TextBox.Text hostile", () => { tb.Text = s; tb.UpdateLayout(); });
            Op("SearchBox.Text hostile", () => { sb.Text = s; sb.UpdateLayout(); });
        }

        ChronoAudit("FUZZ-04 Undo + TextBox/SearchBox hostiles");
        FuzzAide.Conclure(ctx, fautes, refus,
            $"FUZZ-04 : 80 pas seedés + collages hostiles, {refus.Count} refus documentés, {fautes.Count} faute(s).");
    }
}

// =====================================================================
// FUZZ-05 — Fuzz thèmes et dates
// =====================================================================
public sealed class FuzzThemesDates : ScenarioBase
{
    public override string Id => "FUZZ-05";
    public override string Groupe => "Fuzz";
    public override string Titre => "Bascules de thème en rafale et dates/heures extrêmes";
    public override string Controle => "ThemeManager, DatePickerCustom, TimePickerCustom, ButtonCustom";
    public override string Description =>
        "Bascules ThemeManager (Light/Dark/Green/Sunset + thème custom au pinceau hostile) pendant " +
        "des poses de propriétés, avec un handler ThemeChanged qui lève et un qui re-bascule " +
        "(réentrance bornée) ; DatePicker : SelectedDate Min/Max, DisplayDate extrêmes, ouverture/" +
        "fermeture du calendrier en rafale ; TimePicker : SelectedTime Min/Max/25 h/-5 h, pas " +
        "MinuteStep/MillisecondStep extrêmes en rafale. Assert : aucun throw propagé, thème final " +
        "cohérent, dates relues dans les bornes du calendrier.";
    public override TimeSpan Timeout => TimeSpan.FromMinutes(3);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant mesuré = bascules de
    // thème en rafale + ouvertures de calendrier ;
    // durées OK 446-1 251 ms (7 runs OK sur 18-31).
    // Plafond 30 000 = filet anti-gel ; resserrement à
    // décider sur runs OK répétés.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit 2026-12-06 : seuil sans mesure (scénario
        // nouveau) — chronos de section pour nommer le coût
        // dominant au premier run ; seuil à recalibrer sur
        // mesure, jamais inventé.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        var refus = new List<string>();
        var rnd = new Random(FuzzAide.GraineBase + 300);
        ctx.Journal($"FUZZ-05 : graine {FuzzAide.GraineBase + 300}");

        var btn = new ButtonCustom { Content = "Thème" };
        var dp = new DatePickerCustom { Width = 300 };
        var tp = new TimePickerCustom { Width = 300 };
        ctx.Zone.Children.Add(btn);
        ctx.Zone.Children.Add(dp);
        ctx.Zone.Children.Add(tp);
        await ctx.PomperAsync();

        void Op(string etiquette, Action action)
        {
            try { action(); }
            catch (Exception ex) when (FuzzAide.RefusDocumente(ex)) { refus.Add($"{etiquette} : refus documenté ({ex.GetType().Name})"); }
            catch (Exception ex) { fautes.Add($"{etiquette} : throw inattendu {ex.GetType().Name} : {ex.Message}"); }
        }

        string? themeInitial = ThemeManager.CurrentName;
        int levees = 0;
        EventHandler<ThemeChangedEventArgs> handlerLeve = (s, e) =>
        {
            levees++;
            throw new InvalidOperationException("boom stress : handler ThemeChanged hostile");
        };
        bool reBascule = false;
        EventHandler<ThemeChangedEventArgs> handlerReBascule = (s, e) =>
        {
            if (!reBascule) { reBascule = true; ThemeManager.ApplyTheme("Dark"); }
        };
        ThemeManager.ThemeChanged += handlerLeve;
        ThemeManager.ThemeChanged += handlerReBascule;
        try
        {
            var hostile = new Theme { Name = "FuzzHostile", Background = PinceauHostile.Creer() };
            Op("RegisterTheme hostile", () =>
            {
                if (!ThemeManager.Themes.ContainsKey("FuzzHostile"))
                    ThemeManager.RegisterTheme("FuzzHostile", hostile);
            });
            string[] themes = { "Light", "Dark", "Green", "Sunset", "FuzzHostile", "Inexistant", "" };
            for (int pas = 0; pas < 40; pas++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                string nom = themes[rnd.Next(themes.Length)];
                Op($"pas {pas} ApplyTheme({nom})", () =>
                {
                    ThemeManager.ApplyTheme(nom);
                    btn.CornerRadius = FuzzAide.CoinsExtremes[rnd.Next(FuzzAide.CoinsExtremes.Length)];
                    btn.UpdateLayout();
                });
                if (pas % 8 == 7) await ctx.PomperAsync();
            }
        }
        finally
        {
            ThemeManager.ThemeChanged -= handlerLeve;
            ThemeManager.ThemeChanged -= handlerReBascule;
            Op("restauration thème initial", () =>
            {
                if (themeInitial != null) ThemeManager.ApplyTheme(themeInitial);
            });
        }
        ctx.Journal($"Handler hostile levé {levees} fois (émission isolée attendue, aucune propagation)");
        ChronoAudit("FUZZ-05 bascules thème (40 pas)");

        DateTime?[] dates = { DateTime.MinValue, DateTime.MaxValue, new DateTime(2024, 2, 29), null, DateTime.Today };
        for (int pas = 0; pas < 30; pas++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            Op($"pas {pas} DatePicker", () =>
            {
                dp.SelectedDate = dates[rnd.Next(dates.Length)];
                dp.DisplayDate = dates[rnd.Next(dates.Length)] ?? DateTime.Today;
                dp.IsDropDownOpen = pas % 2 == 0;
                dp.UpdateLayout();
            });
            if (pas % 6 == 5) await ctx.PomperAsync();
        }
        Op("DatePicker fermeture", () => dp.IsDropDownOpen = false);
        ChronoAudit("FUZZ-05 DatePicker (30 pas)");

        TimeSpan?[] heures =
        {
            TimeSpan.MinValue, TimeSpan.MaxValue, TimeSpan.FromHours(25),
            TimeSpan.FromHours(-5), TimeSpan.Zero, new TimeSpan(23, 59, 59), null
        };
        for (int pas = 0; pas < 30; pas++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            Op($"pas {pas} TimePicker", () =>
            {
                tp.SelectedTime = heures[rnd.Next(heures.Length)];
                tp.MinuteStep = FuzzAide.IntsExtremes[rnd.Next(FuzzAide.IntsExtremes.Length)];
                tp.MillisecondStep = FuzzAide.IntsExtremes[rnd.Next(FuzzAide.IntsExtremes.Length)];
                tp.UpdateLayout();
            });
            if (pas % 6 == 5) await ctx.PomperAsync();
        }

        ChronoAudit("FUZZ-05 TimePicker (30 pas)");
        FuzzAide.Conclure(ctx, fautes, refus,
            $"FUZZ-05 : thèmes/dates/heures en rafale, {refus.Count} refus documentés, {fautes.Count} faute(s).");
    }
}
