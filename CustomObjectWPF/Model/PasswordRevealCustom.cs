// CustomObjectWPF — PasswordRevealCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Force d'un mot de passe (PasswordRevealCustom.Strength). 4 niveaux,
/// du plus faible au plus fort — comparables avec &gt;= pour vérifier
/// une norme (ex. : Strength &gt;= PasswordStrength.Good).
/// Indicateur GROSSIER, pas une norme de sécurité à lui seul
/// (audit 2027-01-01, F09) : longueur + variété, moins un niveau
/// si un patron évident est détecté (mot courant du type
/// password/motdepasse/qwerty, caractère dominant répété,
/// séquence ascendante/descendante de 8 ou plus). Il ne connaît
/// ni dictionnaire complet, ni fuites, ni entropie réelle :
/// une app qui gate une création de compte doit poser
/// MinimumStrength ET vérifier la présence (IsStrongEnough est
/// faux à vide), idéalement avec sa propre politique.
/// Règles de base :
///   Fort : 12 caractères ou plus ET les 4 types (minuscule,
///     majuscule, chiffre, spécial).
///   Bon : 10 caractères ou plus ET au moins 3 types sur 4,
///     ou 12 ou plus ET au moins 2 types.
///   Moyen : 8 caractères ou plus ET au moins 2 types sur 4.
///   Faible : tout le reste (dont vide).
/// </summary>
public enum PasswordStrength
{
    /// <summary>Weak.</summary>
    Weak,    // Faible : 1 segment (rouge)
    /// <summary>Fair.</summary>
    Fair,    // Moyen : 2 segments (orange)
    /// <summary>Good.</summary>
    Good,    // Bon : 3 segments (jaune-vert)
    /// <summary>Strong.</summary>
    Strong   // Fort : 4 segments (vert)
}

/// <summary>
/// Champ mot de passe 2-en-1 : un PasswordBox + un TextBox + un bouton
/// œil dans un seul contrôle. L'œil (ou IsPasswordRevealed en code)
/// bascule entre masqué (PasswordBox, caractères •) et visible (TextBox,
/// texte en clair). Toutes les propriétés visuelles (Background,
/// Foreground, BorderBrush, CornerRadius, taille de police...) sont
/// portées par le contrôle lui-même et appliquées aux DEUX champs :
/// elles restent donc identiques malgré le switch (ex : Background
/// rouge en mode texte = rouge aussi en mode mot de passe).
/// Mot de passe aligné sur le PasswordBox de WPF :
/// Password est une propriété CLR NON bindable (plus de
/// PasswordProperty) — lecture/écriture en code, événement
/// PasswordChanged, copie SecurePassword, Clear() pour vider.
/// Le TextBox interne ne contient le texte clair que pendant la
/// révélation : au masquage (et à Clear), son texte et son
/// historique d'annulation sont effacés. Un seul champ interne
/// porte le secret à la fois (révélé : le champ clair, le
/// PasswordBox interne est vidé ; masqué : l'inverse).
/// Défauts durs (audit sécurité 2027-01-01, lot A) : en mode
/// révélé, copie/coupe/glisser/menu contextuel et annulation
/// sont bloqués (AllowCopyWhenRevealed, faux par défaut, est
/// l'opt-in explicite) ; le remasquage est automatique à la
/// perte de focus clavier, au déchargement, au masquage du
/// contrôle, à sa désactivation, à la désactivation de la
/// fenêtre et à Clear() ; un client UIA d'un autre processus
/// ne peut pas révéler (AllowAutomationReveal, faux par
/// défaut ; remasquer par UIA reste toujours permis) et le
/// peer du champ clair interne dit IsPassword avec une valeur
/// vide, comme le composite. Un template est du code de
/// confiance, mais les bindings posés sur le champ clair et
/// les miroirs ElementName/Password dans le template sont
/// neutralisés à l'application du template.
/// Exemple d'usage :
///   &lt;custom:PasswordRevealCustom PasswordChanged="Mdp_PasswordChanged"
///       IsPasswordRevealed="False" CornerRadius="10" Height="42" /&gt;
/// Template en XAML (Model/PasswordRevealCustom.xaml, fusionné
/// par Themes/Generic.xaml, v59) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart] ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_PwdBox", Type = typeof(Controls.PasswordBox))]
[TemplatePart(Name = "PART_TxtBox", Type = typeof(PasswordRevealTextBox))] // PasswordRevealTextBox dans le template livré (peer IsPassword) ; un TextBox ordinaire reste accepté, durci en code, mais son peer natif n'est pas masqué
[TemplatePart(Name = "PART_RevealButton", Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_EyeImage", Type = typeof(Image))]
[TemplatePart(Name = "PART_StrengthBar", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Segment0", Type = typeof(Border))]
[TemplatePart(Name = "PART_Segment1", Type = typeof(Border))]
[TemplatePart(Name = "PART_Segment2", Type = typeof(Border))]
[TemplatePart(Name = "PART_Segment3", Type = typeof(Border))]
[TemplatePart(Name = "PART_EyeButtonBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class PasswordRevealCustom : Control
{
    // Le template vit en XAML (Model/PasswordRevealCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur PasswordRevealCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static PasswordRevealCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PasswordRevealCustom),
            new FrameworkPropertyMetadata(typeof(PasswordRevealCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState + force s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(PasswordRevealCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(PasswordRevealCustom));
    }

    #region Images intégrées (base64)

    // Les deux icônes œil sont INTÉGRÉES au fichier (base64) : aucun
    // fichier externe, aucun dossier /Image/ requis — le contrôle est
    // autonome, le .cs voyage seul. Les PNG d'origine de Samuel (noirs
    // sur fond transparent) sont encodés tels quels ; RevealImage /
    // HideImage restent modifiables en XAML pour mettre d'autres images.
    // Pour régénérer ces chaînes à partir d'autres PNG, en PowerShell :
    //   [Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\chemin\image.png"))

    private const string RevealImageBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAwwAAAIfCAYAAADdSlv6AAAQAElEQVR4Aezdi5XctrIo0LkvQjsDOwM7AskR2BnYGdihvQzu7ZJE" +
        "TU+rP/wARAHYZw3UM90kULVBgCzpyPp/b/5HgAABAgQIECBAgACBBwIKhgcw3ibQn4CICRAgQIAAAQLlBRQM5U31SIAAAQIEjgk4" +
        "mwABAokEFAyJJkMoBAgQIECAAAECYwmMkI2CYYRZlAMBAgQIECBAgACBSgIKhkqwuu1NQLwECBAgQIAAAQL3BBQM91S8R4AAAQL9" +
        "CoicAAECBIoKKBiKcuqMAAECBAgQIECglIB+cggoGHLMgygIECBAgAABAgQIpBRQMKSclt6CEi8BAgQIECBAgMCoAgqGUWdWXgQI" +
        "ENgj4BwCBAgQIHAjoGC4AfEjAQIECBAgQGAEATkQKCWgYCglqR8CBAgQIECAAAECAwooGJpPqgAIECBAgAABAgQI5BVQMOSdG5ER" +
        "INCbgHgJECBAgMCAAgqGASdVSgQIECBAgMAxAWcTIPAuoGB4t/AdAQIECBAgQIAAAQI3Ap0XDDfZ+JEAAQIECBAgQIAAgaICCoai" +
        "nDojQGC3gBMJECBAgACBlAIKhpTTIigCBAgQINCvgMgJEBhLQMEw1nzKhgABAgQIECBAgEApgS/9KBi+MPiFAAECBAgQIECAAIF7" +
        "AgqGeyreI9CbgHgJECBAgAABApUEFAyVYHVLgAABAgT2CDiHAAEC2QQUDNlmRDwECBAgQIAAAQIjCAyTg4JhmKmUCAECBAgQIECA" +
        "AIHyAgqG8qZ67E1AvAQIECBAgAABAg8FFAwPaXxAgAABAr0JiJcAAQIEygsoGMqb6pEAAQIECBAgQOCYgLMTCSgYEk2GUAgQIECA" +
        "AAECBAhkE1AwZJuR3uIRLwECBAgQIECAwNACCoahp1dyBAgQWC/gSAIECBAgcE9AwXBPxXsECBAgQIAAgX4FRE6gqICCoSinzggQ" +
        "IECAAAECBAiMJaBgaDmfxiZAgAABAgQIECCQXEDBkHyChEeAQB8CoiRAgAABAqMKKBhGnVl5ESBAgAABAnsEnEOAwI2AguEGxI8E" +
        "CBAgQIAAAQIECLwL9FswvOfgOwIECBAgQIAAAQIEKgkoGCrB6pYAgfUCjiRAgAABAgTyCigY8s6NyAgQIECAQG8C4iVAYEABBcOA" +
        "kyolAgQIECBAgAABAscE3s9WMLxb+I4AAQIECBAgQIAAgRsBBcMNiB8J9CYgXgIECBAgQIBATQEFQ01dfRMgQIAAgfUCjiRAgEBK" +
        "AQVDymkRFAECBAgQIECAQL8CY0WuYBhrPmVDgAABAgQIECBAoKiAgqEop856ExAvAQIECBAgQIDAcwEFw3MfnxIgQIBAHwKiJECA" +
        "AIFKAgqGSrC6JUCAAAECBAgQ2CPgnGwCCoZsMyIeAgQIECBAgAABAokEFAyJJqO3UMRLgAABAgQIECAwvoCCYfw5liEBAgReCfic" +
        "AAECBAg8FFAwPKTxAQECBAgQIECgNwHxEigvoGAob6pHAgQIECBAgAABAsMIKBgaTaVhCRAgQIAAAQIECPQgoGDoYZbESIBAZgGx" +
        "ESBAgACBoQUUDENPr+QIECBAgACB9QKOJEDgnoCC4Z6K9wgQIECAAAECBAgQ+CLQZcHwJXK/ECBAgAABAgQIECBQXUDBUJ3YAAQI" +
        "PBHwEQECBAgQIJBcQMGQfIKER4AAAQIE+hAQJQECowooGEadWXkRIECAAAECBAgQ2CNwc46C4QbEjwQIECBAgAABAgQIvAsoGN4t" +
        "fEegNwHxEiBAgAABAgSqCygYqhMbgAABAgQIvBLwOQECBPIKKBjyzo3ICBAgQIAAAQIEehMYMF4Fw4CTKiUCBAgQIECAAAECpQQU" +
        "DKUk9dObgHgJECBAgAABAgRWCCgYViA5hAABAgQyC4iNAAECBGoKKBhq6uqbAAECBAgQIEBgvYAjUwooGFJOi6AIECBAgAABAgQI" +
        "5BBQMOSYh96iEC8BAmMJfBorHdkQIECAQEkBBUNJTX0RIECgvMD/Xrqs2N6i788Vxrh06YsAAQIERhBQMIwwi3IgQKBHgXhQX9N6" +
        "zC1iXpNbHBPHagQIlBDQB4FKAgqGSrC6JUBgaoG/L9nHw/CzdjnE10XgmdHy2eUwXwQIECDQSkDBcL68EQkQGEdgeaC9ff1lnBRT" +
        "ZHLru/ycIjhBECBAYHQBBcPoMyw/AgRKCCwPqDevJbrWxwGB2/lYfj7QpVMJECBA4FZAwXAr4mcCBGYWWB44b19nNukx99v5W37u" +
        "MRcxnyVgHAIEHgooGB7S+IAAgQkElgfJ5XWClKdOcZnn5XVqDMkTIEBgrUBvBcPavBxHgACBW4HlIfH69fYYP88lcH0tLN/PJSBb" +
        "AgQIrBBQMKxAcggBAjUEqvYZ/xDZ8gC4vFYdUOfDCCzXy/XrMMlJhAABAnsEFAx71JxDgEBGgesHvPiHyDLGKKY+Ba6vrfhP5vaZ" +
        "Rc2o9U2AwNACCoahp1dyBIYWuH6Ii++HTlZyaQTiP5kb19t1SxOcQAgQIHBU4N75CoZ7Kt4jQCCjwPUDWnyfMUYxzSkQ1+PS5hSQ" +
        "NQECQwsoGIaeXsmNKzBFZrd/D2GKpCXZvcBSOCyv3SckAQIECCgYXAMECGQSWB6y4tXfQ8g0M2LZKxDX8tLu9+FdAgQIJBdQMCSf" +
        "IOERmEBgeZiK1wnSleLEAnGNX7eJKaROYEyBUbNSMIw6s/IikFfg+oEpvs8bqcgI1BWI639pdUfSOwECBA4IKBgO4Dm1VwFxNxBY" +
        "HoritcHwhiSQXiDWxtLSBytAAgTmElAwzDXfsiVwpsDy8BOvZ45rrJkExsw11szSxsxQVgQIdCWgYOhqugRLIL3A8pATr+mDFSCB" +
        "DgRiLS2tg3CFSGC/gDPzCigY8s6NyAj0JOCBpqfZEmuvAss6i9decxA3AQIdCigYOpy0tiEbncAXAf9GwhcGvxBoJhBFw9KaBWFg" +
        "AgTmEFAwzDHPsiRQSmB5QPFvJJQSbdmPsUcRWNbln6MkJA8CBHIJKBhyzYdoCGQUWB5G4jVjfGIiQOCrwG+Xl1in0S7f+ppJQK4E" +
        "agooGGrq6ptAvwLxwLG0frMQOYF5BZb1G6/zKsicAIEiAgqGIoxrO3EcgfQC8XARLX2gAiRAYLVArOloq09wIAECBK4FFAzXGr4n" +
        "MK9APExEm1dga+aOJ9CfQKzxaP1FLmICBJoKKBia8hucQFOBeHBYWtNADE6AwKkCy7qP11MHzjqYuAgQeC6gYHju41MCIwrEQ0K0" +
        "EXOTEwEC2wRiL1jatjMdTYDANAIdFQzTzIlECdQQWB4I4rVG//okQKB/gdgfovWfiQwIECgqoGAoyqkzAukE4uYfLVdgoiFAILNA" +
        "7BnR/LsOmWdJbAROFFAwnIhtKAInCcSNfmknDWkYAgQGFFj17zoMmLeUCBC4EVAw3ID4kUDHAoqEjidP6ASSC9hfkk+Q8AgUEHjY" +
        "hYLhIY0PCHQh8PclSjfyC4IvAgROEVj2m3g9ZUCDECDQXkDB0H4OREBgm8D70XHD/uX9R99NLPA/l9zPbP9cxvNFIPYgCgQITCCg" +
        "YJhgkqU4lEDcoJc2VGKSuSvw3+XdNYXA5bBTv369jJYxrktYfX0NEO2yH8XrAOlIgQCBewIKhnsq3iOQTyBuxtHyRSaiUgL3HsB/" +
        "LtV5o37u5dQoFMOeIBB7VLQThjIEgXQCQwekYBh6eiU3gEDcfKMNkIoUrgRmfpCeOferS2Dob2PPijZ0kpIjMJOAgmGm2Zbr21s/" +
        "BnGzjdZPxCJ9JnD7kPzs2Bk/u/X5PCPCgDnHHhZtwNSkRGAuAQXDXPMt2/wCcXONlj9SET4SuH34jZ8fHev9+wJ/XN4Ot+t2eevj" +
        "l5+6EYg9LVo3AQuUAIGPAgqGjx5+ItBKIG6m0VqNb9xjAh5sj/mtOZvxGqXcx8QeFy13lKJrIWDM5AIKhuQTJLzhBeLmGW34RAdL" +
        "8PrhNb4fLL306YT5dUsfsAA/CMSeF+3Dm34gQCCvgIIh79zki0xEJQXiZhmtZJ/6qivgAbWu75Hezc0RvXbnxh4YrV0ERiZAYJWA" +
        "gmEVk4MIFBOIm2O0Yh3qqLrA8jBafaAzBxh4rGW+4t+wGDjNoVKLPTHaUElJhsBIAgqGkWZTLpkF4mYYLXOMYnsXWB464/X9Xd/1" +
        "JBD/hkXMX7Se4p451tgjo81ssCd35xCoLqBgqE5sgMkF4uYXbXKGbtKPh8to3QQs0FUCMadLW3WCg5oKxJ4ZrWkQBidA4F1AwfBu" +
        "Ufc7vc8mEDe7aLPl3WO+y4NkvPYYv5i3CcQ8R9t2lqNbCMQeGq3F2MYkQOBKQMFwheFbAgUE4uYWrUBXuqgoEA+MS9s8jBOGEFjm" +
        "P16HSGjgJGJPjTZwilIjkFtAwZB7fkTXj0DczKL1E/GckcbDYbQ5s5f1I4G4JqI9+tz7OQRij41WMhp9ESCwQkDBsALJIQSeCMTN" +
        "K9qTQ3yUQCAeBqMlCEUIiQXiGomWOEShXQRiz412+dYXAQJnCPRRMJwhYQwC2wTiZhVt21mOPlsgHv6inT2u8foWiGsmWt9ZjB99" +
        "7MHRxs9UhgQaCygYGk+A4bsUcIM6MG0nnRoPe9FOGs4wgwrENRRt0PSGSSv25D+HyUYiBBIKKBgSToqQ0grETSla2gAF9hYPd9FQ" +
        "ECgpENdUtJJ9jtBXphx+uwRjf74g+CJQQ0DBUENVn6MJxE0o2mh5jZRPPMxFGyknueQTiGssWr7IRLQIxF4dbfnZKwECqwSeH6Rg" +
        "eO7j07kF/r6k78ZzQUj+5QEu+QQNGJ5rLv+kxt79b/4wRUigDwEFQx/zJMrzBeJm88v5wz4f0affBeKBbWnf3/QNgRMFlusvXk8c" +
        "1lAbBH66HBt7+eXFFwECRwQUDEf0nDuiQNxcoo2Y2yg5eUAbZSbHyWPPNTlO9vkziT09Wv5IRUggqYCCIenECOt0gbiZRDt9YAOu" +
        "FoiHsmirT3AggRMF4tqMduKQhtooEHt8tI2nOZzAK4HxP1cwjD/HMnwt4Aby2qjlEfEQFq1lDMYmsFYgrtVoa4933PkCsef7z7Ce" +
        "727EjgUUDB1PntC3Cdw5Om4a0e585K0kAh68kkyEMDYLuHY3k516gv8M66ncButdQMHQ+wyKf49AFAnR9pzrnHME4mEr2jmjGaU3" +
        "gV7ijWs4Wi/xzhhn3AuizZi7nAmsFlAwrKZy4CACbgz5J9IDVv45EuE2Adf0Nq8WR7s3tFD/MqZfehBQMPQwS2IsIRA3g2gl+tJH" +
        "HYF4qIpWp3e9EmgrENd2tLZRGP2ZQNwjoj07xmcEphRQMEw57duT7viM2PyjdZzCFKF7kJpimiV5EXCtXxCSf8U9I1ryMIVH4DwB" +
        "BcN51kY6X8CGf7751hH/uZzgAeqCcOKXodoLxDUfrX0kIngm4B7yTMdnUwkoGKaa7mmSjU0+2jQJd5poPDD92mnswiZQQiDWQIl+" +
        "9FFPIO4l0eqNcKhnU4ZH4AAAEABJREFUJxM4R0DBcI6zUc4RiE092jmjGeWIgAelI3rOHUkg1sJfIyU0aC5xb4k2aHrSIvBcQMHw" +
        "3KfIpzo5RcBGfgrz4UHi4Sja4Y50QGAggd8vuVgXF4QOvtxrOpgkIZYXUDCUN9XjuQKxeUc7d1Sj7REY4YFoT97OIbBWwBpZK9X2" +
        "uLjnRGsbhdEJnCigYDgR21DFBWzYxUmrdehBqBqtjgcTsFZOm9DDA7kHHSbUQS8CCoZeZkqc1wKxSUe7fs/3eQU8AOWdG5HlFLBm" +
        "cs7LvajiXhTt3mfeIzCMQPqCYRhpiZQSsDGXkjynHw8+5zgbZTyBWDvRxstszIzcm8acV1l9E1AwfIPwkl4gNuNo6QMV4BeBeNCJ" +
        "9uWHb794IUBgu4B1tN2s1Rlxj4rWanzjEqgmoGCoRqvjQgKx+UYr1J1uThDwgHMCsiGmEki4pqby35ps3LOibT3P8QTSCigY0k6N" +
        "wC4CNtwLQmdfHmw6mzDhdiNgbXUzVd8DdQ/7TuGb1AIrglMwrEBySBMBG20T9kODeqA5xOdkAi8FYo1Fe3mgA9IIxL0sWpqABEJg" +
        "j4CCYY+ac2oKxMYareYYPfadPWYPMdlnSHwjCVhv/c2m+1p/cybiKwEFwxWGb5sL2FCbT8GuADy87GJz0rwCRTK37oowntpJ3OOi" +
        "nTqowQiUEFAwlFDUx1GB2ECjHe3H+ecKxANLtHNHNRoBAouA9bdI9PXqftfXfD2PdpJPFQyTTHTiNG2ciSfnSWgeVJ7g+IjAiQLW" +
        "4onYBYeKe1+0gl3qikA9AQVDPVs9PxeIjTLa86PKfKqXsgIeUMp66o3AUQFr8qhgu/PdB9vZG3mDgIJhA5ZDiwnYIItRnt6RB5PT" +
        "yQ34UcBPDwSszQcwHbztntjBJM0eooJh9ivg3PxjU4x27qhGKyXggaSUpH4I1BGwRuu4ntFr3BujnTFWnjFE0o2AgqGbqeo+UBth" +
        "31PoQaTv+RP9PALWat9z7V7Z9/wNG72CYdipLZbY0Y5i84t2tB/ntxPwANLO3sgE9ghYs3vU8pwT98xoeSISyfQCCobpL4GqADa8" +
        "qryndO7B4xTmswYxzkQC1m7/k+0e2v8cDpOBgmGYqUyXiI0u3ZRsDsgDx2YyJxBIJWANp5qOXcHEvTTajyd7h8CJAgqGE7EnGSo2" +
        "tmiTpDtsmv8Mm5nECMwloGgYY77dV8eYx26zUDDUnbrZerehjTPjv46TikwITC+gaBjjEnCPHWMeu8xCwdDltKUM2kaWclp2BeXh" +
        "4i5bN2/GWizZ/uwmc4E+E7Cun+n081ms7U/9hCvSUQQUDKPMZLs8YvOK1i4CI5cU8FBRUrNeX7HmHrXSo/526fCssS5D+SJwgkDf" +
        "Q3y+hB9r8vLii8A5AgqGc5xHHcWGNdbMKhZyzmess9uWJdLbuJafs8Qnjo8C1vhHj95/st56n8GO4s9cMHTEOF2oNqnxptyDRJ45" +
        "XdbX8ponsvWRLLHH6/qzHHmGgLV+hvK5Y1hn53pPOZqCYcppP5S0jekQX8qTT3iASJl3lqDi7wjEulpalrhKxbHktbz+W6pj/ewW" +
        "sOZ306U9MdZX2uAE1r+AgqH/OTwzAxvSmdrnjOXB4Rzn21FiLS0t/o7A7ecj//zTJbnI/fLiq6HA/rXfMGhDPxWIdRXt6UE+JLBH" +
        "QMGwR22+c2IDijZf5jImUE4g1tDSyvXaZ08eVnPMm3nIMQ+lo4h9pnSf+htUYG1aCoa1UvMeZ+MZd+49LNSf21g/S6s/Wh8juO76" +
        "mCdR9i0Q+07fGYg+lYCCIdV0pAvGhpNiSqoE4aGtCuv3TmPtRPv+hm++CLjuvjCk+sWcpJqOosHEHhStaKc6m1NAwTDnvL/KOjaY" +
        "aK+O83mfAh4Q6sxb/GXeWDfR6oyg1/4FcmZgT8g5L6WisieVkpy4HwXDxJP/IHUbywOYQd72YFB+IuNfXY11E3+Zt3zvY/QY1120" +
        "MbIZMwvzM+a8LlnFHrV877WQwEzdKBhmmu3XudpQXhs5gsAiEOslWvyrq8t7Xn8U8CD6o0nWd/7KGpi4igjEfhW/wVGkM53MJaBg" +
        "mGu+n2UbG8mzzzv9TNhXAh7crjAOfBtrJdqBLqY51TXX11T/3le4ot0hEL/BYf/aATf7KQqG2a+At7fYOKKRGFvAg9vx+Y11Eu14" +
        "T3P0UP6am8OtdZbmrfUMnDO+vewc52FGUTAMM5W7ErFh7GLr7iQPAMenzFrZZuia2+aV7Wjzl21G6sTTdF+rk5JeawkoGGrJ5u43" +
        "NolouaMUHYH2ArFOorWPpJ8IPGz2M1ciJRD7WzQSBJ4KKBie8gz54YaNYcj8Z0vKw9u+GY91Em3f2fOe5XobZ+7N5ThzuSYT+90a" +
        "pYmPUTDMNfk2hLnm2w1/+3zHGom2/czsZ9SPz/VW3/jsEczp2eJtx7P3tfVPPbqCIfX0FA3ORlCUU2cDClgj+yfVg+V+O2cS2CxQ" +
        "8QT7YEXcnrtWMPQ8e+ti//NymA3ggjDZlwe49RMe6yPa+jMcSWAeAXvJPHO9ZBr7YbTlZ68E3hQM1S6CFB3Hgv8tRSSCOFPADX69" +
        "dqyR9Uc78p6A6+2eyljvmeOx5nNtNvbHtVITHKdgGHeSLfRx51ZmZQTWr5Ey443YiwfJEWdVTgTeBeyT7xZTf6dgGHP6LfAx53VN" +
        "Vh7gXiv9fTnEGrkgHPxyrR0E7Oz0Yea7M/cM4dovM8xC4xgUDI0noMLwFnYF1E66dEN/PVGxPn55fZgjCBC4I2CPuYMyyVuxd0ab" +
        "JF1p3gokLRhuw/TzCoFYyNFWHOoQAlMKWB/lpt2DYzlLPRHoScA+2tNsFYxVwVAQs2FXFnBD/CRD532AywFkjeSYB1H0L2Cv6X8O" +
        "j2ZgPz0q2OH5CoYOJ+0mZAv3BsSPBK4EYn1Eu3rLtwcFPDAeBOz59G+xuwa+QUz8Yl+dbPIVDH1PuAXb9/yVit7N+76k9XHf5ci7" +
        "rrUjes4lMJaAPbbv+dwUvYJhE1eag2ORRksTkECaCXiAu09vfdx38S6BUgL2nlKSffcTe220vrMQ/UsBBcNLonQHWJjppqRiQLre" +
        "I2CN7FF7fY4HxNdGjiAwq4B9d/CZVzD0NcEWZF/zVTvaz7UH6LB/a6TDSZsl5AHzVEQOOKkHUrL/HsDLfqqCIfsMvcdnIb5b+O6r" +
        "wB9fX/z6TcAa+QbhhQABAo0EZtmHG/G2G1bB0M5+y8gW4BatOY71O3sf59ka+ehR+ifXW2nRcfpzbYwzl6Uyif3431Kd6SeHgIIh" +
        "xzw8iyIW3rPPffZIwPuzCFgjs8y0PAkQ6EXgp0ugf1+ar0EEFAx5JzIegqLljVBkrQT8jt67vDXyblHruxTXW63k9FtEwDVShHG4" +
        "Tn65ZGSPviCM8KVgyDmLFljOeRFVLgHrJNd8iGZuAUXD3PP/LPvbvfrZsT5LKqBgyDcxFla+OckUkZvy19mwTr46+JUAAQI9CNiz" +
        "e5ilJzEqGJ7gNPgoz4JqkLwhCawU8P+LXQlV4LB/CvShi3kE/Kee55nrPZl6xtmjluQcBUOSibiEYSFdEHw9FfCnC29vsU7i/xf7" +
        "FMqHHwUO/PTrgXOdOp+A/9TzfHO+NePYw7ee4/gEAgqG9pMQiyda+0hEQIAAAQIEjgn4jY1jfq/OHuHzeOaJNkIu0+SgYGg71RZM" +
        "W/+eRncT/vqnCz3NmVgJECBA4LGAZ6DHNuk+UTDUmJJ1fVoo65wcRSAErJdQ0AgQIDCWgL29k/lUMLSZKAukjXuvo87+pwtN10uv" +
        "F02BuGe/7goQTtuFa2faqd+VuD1+F9u5JykYzvWO0SyMUNAIrBOwXtY5OYoAgdcCjsgrYK/POzdfIlMwfGE47RcL4jTqYQbyO3XD" +
        "TKVECEwlYO+aarqLJOsZqQhjnU7yFQx18mzdayyCaK3jMD6BngSsmZ5mS6wECBA4LmDfP25YpQcFQxVWnRIgEAIHmpvGATynEkgi" +
        "4B/+SzIRnYUR+3+0zsIeO1wFQ935/fPSvYv+guBrl8Csf6Rvzey6XJxEoKrAns79w3971JyzCLgXLBIJXhUM9SYhLvTf6nWvZwIE" +
        "CBAgQIDA0ALxLDV0gm2S2z6qgmG72ZozXOBrlBzzTMCfLjzT8RkBAr0IzLqX9TI/PcTpmSrBLCkYyk+CC7u86ZQ9Tpi0tTPhpEuZ" +
        "AAECKwTcH1Yg1TxEwVBW1wVd1lNvBAi0EfirzbDDjjp7Yv/NDiD/IgKesYow7utEwbDP7d5ZLuR7Kt7bIzDjH+FbP3uulHrn+PtX" +
        "9Wxn7PnnGZOWcxWBBPeKKnml71TBUGaKXMBlHPVCgAABAgQIEHgm4JnrmU6lzxQMx2FduMcNi/fQcYf+dKHjyRM6AQIPBWbc2x5i" +
        "+OCwgGevw4TbOlAwbPO6PdoFeyviZwLbBKyhbV4zHi1nAgQI3BOI+8enex94r7yAgmG/aVyo+892JgECBAgQIEBgKoHiyX4u3qMO" +
        "7wooGO6yvHxTsfCSyAE7BGb7I3vraMdF4hQCHQvMtsd1PFVdhR73kmhdBd1bsAqG7TM2/EW5ncQZBAgQIECAAIGmAv7vSRX5FQzr" +
        "caNQiLb+DEcSIPBIwFp6JFP2fb0RIEBgFoH4vye5t1SabQXDOlgX4DonR+0X8Ef1++2cSYBAPwL2ut1z5cSVAp7ZVkJtOUzB8FrL" +
        "hffayBEEtghYU1u02h1rntrZG5kAgWMC9q9jfj+crWD4geTDG5svuA9n+4EAAQIECBAgQKCFgGe4guoKhseYLrTHNj4hsFegp3W1" +
        "N0fnESDwXMD/Lem5j0/LCbjnFLJUMNyHdIHdd/FuHQE3zzqueiVAgMA3AS8TC3imKzD5CoYfEV1YP5p4h0AJAWurhOK5fZizc72N" +
        "RoBAHQF72UHXVAXDwVxKnO6CKqGoDwIECBAgQIBALgHPeAfmQ8HwjudCerfw3XkCo/7fkW4Fra9bET8TmFtglr1v7lnOl7170c45" +
        "UTB8hXMBfXXwKwECBG4F/r19w8+zCciXwFACnvl2TKeC4e3NhbPjwnEKAQLTCPw0TaYSJUBgFoF5n/12zvDsBYMLZueF4zQCGwSs" +
        "sw1YDiUwkYD/W9JEk50wVfemDZMyc8HgQtlwoTi0isCjm2WVwXRK4ICA/fIAnlMJEEgrYG9bOTWzFgwukJUXiMMIECBA4IiAcwkQ" +
        "SC7gmXDFBM1YMLgwVlwYDiFQSMB6KwSZoBtzmWAShECAQBWBdftblaH76HS2gsEF0cd1KUoCBAgQmEPA/zVzjnnuIUvPiE9maaaC" +
        "wYXw5EIY6KNeUpnhJuk/x9nL1bg+TvvoeitHEiDQn4A97sGczVIwuAAeXADeJlBRwH+OsyLuHF3LkgABAqcLeGa8Qz5DwWDi70y8" +
        "twgQILBTwJ66E85pBKYW6Ct5+9zNfI1eMJjwmwn3I4GTBD6dNI5hCBAgQIBADQHPkFeqIxcMJvpqold+6zACpQQ+l+pIPwI5qnQA" +
        "ABAASURBVCkF7K8pp0VQBAgUFrDXfQMdtWAwwd8m2EtKgRn+wnNK+LmCqp7tn9VHMEDcy6KNLmFPHH2G+85vhjX4coZGLBhM7Mtp" +
        "dwABAgQOC/x2uAcdPBNwL3umM9tn8m0tMP16HK1gmH5CW68o4xO4CFiHF4RJvsx1+YkO02jle9YjAQJHBKZelyMVDK0n8shF6FwC" +
        "BAj0KmDvLTdzjywfvV9uZD0RILBGYNq1OErBMO0Errm6HUOAwFYBx28UsAdvBHM4AQLdCky5341QMEw5cd0uM4ETIECAwD2B2e9l" +
        "9f7i8z1t7xE4JjDdeu29YJhuwo5d385OIDD6TdGaTHCRNQrB3O+HZ7ffzpkEWglMtW6zFAx7JnuqidoD5BwCBAicLGBf3g6+1mzt" +
        "cdsjcAYBAnsFplmXvRYM00zQ3ivYeQTaCRh5cgH78/oLgNV6K0cSyCowxTrusWCYYmKyrgpxESBAYIWAffo1Uh9Gr/NwBAECb2/D" +
        "r+feCobhJ8SqI0CAwCAC9uvHE8nmsY1PCPQqkH5dH4HtqWAYeiKOTKJzCSQRsEaTTESiMOKa+JQongyhhEmGOMRAgEB5gWHXdy8F" +
        "w7ATUP5a1WPfAqInMJzA50tG9vC3t78LOIzu+M/FyBeB3gWGXKc9FAxDwve+GsRPgACBjQLz7eXvQJH7L+8/+u6BwK8P3vc2gd4E" +
        "Ys33FvPTeHsoGJ4m4EMCHQmM/m8wdDQVQm0kMNxNdIXjjDmvYHEIgb4EdkQ71NrPXjAMhb3jYnMKAQIERhOIfT3aaHnd5hM5Rrt9" +
        "388ECMwjMMwekLlgGAZ5nnXROlPjEyDQkUDs8dE6Cnl1qKPmtRrAgQQIfBcYYj/IWjAMgfv9UvENAQIECDwSuL/fPzo69/uRS7Tc" +
        "UYqOAIGzBbrfFzIWDN2jnn0VGo9AAgHrNsEkdBxCXD/Rek0hYo92RvxnjXNGLsaYRECa/QtkKxhshP1fUzIgQIDAXoG4B0Tbe/7Z" +
        "50Ws0c4e13gECPQn0PVekalg6Bqyv+v2NmI/EyBAII1A3A+Wliaob4EsccXrt7e8ECBAYJVAt/tGloKhW8BVl4eDCBAgcKbAWGPF" +
        "/WFprTL78zJw6xguIfgiQGAAgdhLuksjQ8HQJVx3My1gAgQI9C8Q94vrVjOj63F+qzmQvgk8E/DZkAKxv3SVWOuCoTuwrmZXsAQI" +
        "EBhbIO4ht21rxp8uJ9z2ET9f3vZFgACBagJd7TMtC4auoJ5fLj4lQIAAgSQCcW/Z0j4niVsYBAjMJxB7VRdZtywYugASJAECkwlI" +
        "lwABAgQInCfQRdHQqmDoAue8a8VIBAgQIECAQGkB/RHoRCD9c3GLgiE9SicXlzD7Evivr3BFS4BAYoGR76P/k9hdaARqCqRe12cX" +
        "DHcwatrrm0Aagf+fJhKBECDQu8BfvScgfgIE7gqkfU4+s2BIi3B3yrxJgMB2AWcQIHCGwO9nDGIMAgQILAJnFQyKhUXc66wC/oRh" +
        "1pmXN4FOBYRNgEATgZTPzGcUDCkTb3IJGHRmAf/w08yzL3cCBAgQILBeoPSz8/qRHxxZu2BIl/ADB28TqC3wT+0B9E+AAAECBAgM" +
        "I5DqGbpmwZAq0WEuH4n0KvDry8AdQIAAAQIECBB4F0jzLF2rYPj3PVffESBwEUiz6C+x+CJAoLKA7ncLfNp9phMJjCmQ4vmhRsEQ" +
        "if005pzJigABAgQIEKgo8Lli37omsEcgwznxbN00jhoFQ9OEDE6AAAECBAgQIECAQDmB0gVD8wqoHI2euhIQLAECBAgQIEBgXIGm" +
        "z9glC4amiYx7fciMAAECcwnIlgABAgTuCjR71i5VMDRL4C6nNwkQIECAAAECBFoLGL+8QJNn7hIFQ5PAy/vrkQABAgQIECBAgEB6" +
        "gdOfvY8WDKcHnH4KewxQzAQIECBAgAABAj0JnPoMfrRg6AlWrAQI1BP4r17Xet4i4FgCBAgQIFBa4EjBcGplUzpx/REgUFTg56K9" +
        "6YwAAQIECBB4JXDas/jeguG0AF9J+ZwAAQIECBAgQIDApAKnPJPvKRhOCaybSRcoAQIECBA4T+B/zhvKSAQIdCJQ/dl8a8FQPaBO" +
        "JkaYBAgMKCAlAgQIECDQqUDVZ/QtBUPVQDqdHGET2CJgDW3RciwBAgT2CziTwIwC1Z4zthQMM8LLmQABAgQIEDhHoNrDzjnhG4XA" +
        "uAJrCoZPl/TrLOJLx74IECBAgAABAgQIECgiEM/s0Yp0tnSypmD4vBzslQABAo8ELu/7y5gXBF8EKgr8VbFvXRMgQOChwKuCoXiF" +
        "8jASHxAgQIAAAQLPBH5/9mHBz3RFgED/AkWf4Z8VDEUH6t9dBgQIECBAgAABAgS6Efjft7cysT4rGMqMoBcCBAgQIECAAAECBFoI" +
        "xN9FPjzuo4LBny4cptUBgfUCjiRAgAABAgQIVBAo8neR7xUMioUKs6VLAt8ERl9f/uLzt4n2Mq1ArcStrVqy+iUwvsDhZ4/bguFw" +
        "h+Oby5AAAQIECBAoLOD5ozCo7koIDNXHoTV2XTAc6mgoUskQIECAAAECBAgQGEtg97P+UjDs7mAsR9n0KCBmAgQIECBAgACBVQK7" +
        "nvmjYNh14qqQHESAwIwC/r/WM856mZz1cl+gyF9avN+1dwkQmFBg87N/FAwTOkmZAAECBAh0I/BHN5EKlMB3Ad+MJBAFg98NHGlG" +
        "5dKDwObKvoekxEiAAIGdAn/vPM9pBAjsE9j87B8FQwy1+cQ4SetfQAYECBAgQKCxwC+Nxzc8gZkEdj3zLwVDQEUH0eJ7jQABAkcE" +
        "7CVH9Pad66wxBaylMedVVgRaCOzeT64LhiVwf7lqkfBKgAABAgQIEDhdwIAEigvsLhYiknsFQ/zlqkOdRscaAQIECBAgQIAAAQLN" +
        "BQ4/198rGJasDne+dDTqq7wIHBCY4S8+20MOXCBOJXARmGENzbAXXqbSF4EmArGHRDs8+LOCITovMkh0pBEgQCCxgNAIECBAgMBI" +
        "AkWf4V8VDAFXdMDoUCNAYBoB+8c0Uy1RAlkExEFgeoHi9941BUOoFx84OtUIECBAgACBuwLuu3dZvEmAwAuBKnvH2oIhYisaQHSo" +
        "EZhcwP93d/ILQPoEJhf4NHn+0idQWqDas/qWgiGSqhZIdK4RINClwKug7RuvhHxO4KPALGvGf8b947z7icARgar7xtaCIRKpGlAM" +
        "oBEgQIAAAQItBIxJgECHAtWfzfcUDOEYgUWL7zUCBAgQIECAAAECBM4ViGfxaPdHLfju3oJhCeGUIJfBvBIYUGCWv8dgrxjw4pVS" +
        "FYFZ1sose1+Vi0SnBC4Cp+4VRwuGS7xvpwYcA2oEBhKQCgECBAgQIEBgi8Dpz94lCoZI8PTAY1CNAIGuBOwTXU2XYLcLHD7DGjlM" +
        "qAMCwws02SdKFQwxO00SiIE1Ap0L+KP5zidQ+AQIECAwmEDOdJo9a5csGIK2WSIxuEaAQHoBe0T6KRJgI4GZ1obfJGl0kRm2a4Gm" +
        "e0TpgiFmIhKKFt9rBGoK6JsAAQIECBAgMLpA8+fqGgXDMmnNk1sC8UqAQCoBe0Oq6cgSzNRxWBNTT7/kCTwUiL0h2sMDzvqgZsEQ" +
        "OaRIMgLRCCQX8Ef0ySdIeAQIFBH4t0gvOsktILoSAqmeoWsXDAGWKuEISCNAoLmAfaH5FAggicBsa+GnJO7CIJBZIN2+cEbBEBOS" +
        "LvEIavImfQIECBAgQIAAgVwCKZ+ZzyoYYioC4L/4RiNA4K7AbP+3pNgT7kJ4c6uA4zsVmG0NzLbHdXpZCruhQNo94cyCIfx/vvyS" +
        "FuMSmy8CBM4VsB+c6200AgSyC4hvRoG4F0ZLm/vZBcMCkRplCdIrAQIECBCoJOA+WAlWtwQ6E+hiL2hVMMRcdgEUgd5p3iJQS2DG" +
        "P7K3F9S6mvRLII/AjHtbHn2RZBXo5v7XsmCIyQuof+IbjQABAm0EjErgdIG4950+qAEJEEgl0NU+0LpgiJn79fJLV2iXeH0RqCkw" +
        "4+/E2QNqXlH6ziQw47V+3p6WaabFQuC+QOwB0e5/mvTdDAXDQtMd3hK4VwIECBAgQIAAAQIvBLp91m1RMDyz7BbyWVI+I0BglYD1" +
        "v4rJQR0LuMY7njyhEzgo0PX6z1YwxFx0DRoJaAQKCHTyR/gFMv3YhfX/0cNP4wjMem3PupeNc+XKpIRA9+s/Y8EQExOw0eJ7jQCB" +
        "uQT+mitd2RJIIiAMAgRKC8SzbLTS/Z7eX9aCYYEYAnlJxiuBjQKz/s7c7xudHE4gu8Cs97I/s0+M+AhUFGi67kvnlb1giHyHAo+E" +
        "NAIEXgpY9y+JHNCJwMzX8m+dzJEwCZQWGG7d91AwxCQGvH+vISS0gQSk8kIg1v2LQ3xMILWAazj19AiOQBWBIdd9LwVDzKh/ryEU" +
        "tNkEZv2/Jc02z/LtXUD8twL2rlsRP48uEIVCtCHz7KlgWCZg2MlYEvRKgMB3Aev9O4VvOhNw7XY2YcIlsAjseB1+vfdYMMQ8Dj8x" +
        "kaRG4JvA7L9TZ71/uxC8dCMw+zU7+57VzYUq0CICU6z3XguGmOGYoGjxvTadgIQnE7DWJ5vwjtN1rXY8eUInsFFgmvXec8GwzOk0" +
        "k7Uk7HVKAb9j9/Zmrb8N+r9x0nKNvr3Zq8a5nmXyWCDWerTHRwz2yQgFQ0zJVJMWCWsEJhWw1iedeGkTINCHwARRTnkfGqVgiOsz" +
        "JjBafK8RGFHA79yNOKtyGkXA/cefLoxyLcvjvkCs8Wj3Px383ZEKhmWqpp3MBeD1qyMIdC0Qazxa10kIfigB1+NQ0ykZAj8ITL/G" +
        "RywYYpann9hA0IYU8KcMQ07rgaSc2lrA/ebrDNibvjr4dTwBa/wyp6MWDJfUvvwFSZMcEhqBMQWs7zHntaesXIM9zVYHsQoxlUCs" +
        "72ipgmoVzMgFw2JqshcJr6MI+J2895m0vt8tfHeugGvv3due9G7huzEErO+beZyhYIiUC058dKcRIJBIwPpONBmThOKam2SipTml" +
        "gPV9Z9pnKRgi9bgAosX3GoHeBfyO3scZ3Le2P/bhJwJrBFxrH5XsRR89/NSvQKztaP1mUDHymQqGhdHFsEh4JTCWgLU91nxmzMY1" +
        "lnFWvsXkhcABAWv7Bd6MBUOQxIURLb7XCPQq4Hf2fpw56/pHE++UEXBt/ehoD/rRxDv9CVjbK+bs5IJhRUTnHuIiOdfbaOUFPpXv" +
        "svseY11H6z4RCaQRcD2lmQqBECgmEOs6WrEOR+5o9oIh5tbFEgparwKfmwVuYAJzCLhH3J9nf7pw38W7fQhY1xvnScHwFSwunGhf" +
        "f/Irgb4E3Ljvz1es6Wj3P/UugecCce1Ee37UIJ9uTMOesxHM4akErOsd06Fg+IjmIvro4ScCIwhY1yPM4rk5uGbO9TYagTMEYl1H" +
        "O2OslmNUGVvB8CNrXEzRfvzEOwTyCvgdv+dzY00/9/Hpu4Br5d3i3nf2mnsq3ssuYF0fnCEWSAPjAAAQAElEQVQFw2NAF9djG58c" +
        "Fahzvhv5c1dr+rmPT9/eXCNv/kdgKIFY09GGSqpFMgqG5+ousuc+PiXQm0Cs6Wi9xS3e+gK7r4v6oaUZwW9KpJkKgawQsKZXIK09" +
        "RMHwWiouuGivj3QEgfYCbujr5sCaXuc0w1FxLUSbIdcjOdpbjug590yBWM/R9ozpnAcCCoYHMHfedvHdQfEWgY4FrOmOJ69Q6K6B" +
        "QpC6IZBEwJquNBEKhm2wcSFG23aWo8sK6O2VgN8JfCX0/nms52jv7/huBoH/Lkma9wvCyi97ykoohzUVsKYr8isY9uG6KPe5Oes8" +
        "ATf4bdbW9DavYkc36Cjm+ucG4/Y6pL2k15mbJ+5Y09HmybhBpgqG/ehxcUbb34MzCRDIJBDrOVqmmMRSVsD8lvXUG4FrgbO//+sy" +
        "oDV9QTjjS8FwXNnFetxQD3UE/M7gPldrep9b5rNiTqNljjFjbPaQjLMiphCI9fx7fKOdI6BgKOMcF26Znmr3ov/ZBNzw9814rOlo" +
        "+852VhaBmMNoWeLpKQ57R0+zNVes1nSD+VYwlEOPCzhauR71RKCMgBv/fsdY09H291DxTF0/FIg5i/bwAB8QINCdQKzpaN0FPkLA" +
        "Cobys+hiLm+qRwKtBazr1jOwfnxztd7q0ZF+k+GRTL339fxcwLp+7lP9UwVDHeK4sKPV6V2vBLYLeADYbnZ7RqzpaLfv+zmHQMxN" +
        "tBzR9BuFvaLfuRsx8ljT0UbMraucFAxbpmv7sS7y7WbOqCfgQaCMbazraGV608tRgZiLaEf7cf7bmz3CVZBJwLpONBsKhvqTERd8" +
        "tPojGYEAgdUCBQ6MdR2tQFe62CgQ7kvbeKrDCRBILmBtJ5wgBcN5kxIL4LzRjETgvoDfQbzvcuTdWNtLO9KPc18L+BeaXxvtPaLn" +
        "vWFvzs7LJxB7ab6oRPSmYDj3IoiFEO3cUY1G4KOAB4OPHiV/ivUdrWSf+np7C9No/oXmtyr/sydUYdXpBoFY39E2nOLQMwXOKxjO" +
        "zCr/WLEoouWPVISjCnhAqDuzsb6j1R1l/N7DMNr4mbbL0F7Qzt7Ib2+f396+/IbAm//lFlAwtJ0fN8K2/rOPvvtBYXa4DfnHGl/a" +
        "htOmPnTxitepIU5I3h5wArIhHgrEGv/j4ac+SCWgYGg/HbFgorWPRAQECNQUiHW+tJrj9Nj34hKvPcbfc8xiJ3C2QKzzaGePa7wD" +
        "AgqGA3iFT7V4CoPqbpWA32FcxVT8oFjv1634AMk7vM49vk8e7pDhWftDTmv6pKz3qlNUr3MFQz3bPT3HQoq251znENgr4MFhr1y5" +
        "82LdL61cr7l6WvKL11yRzReNNT/fnLfOONZ9tNZxGH+ngIJhJ1zl0yyqysAtu086tgeIPBMT6/+25YluXSS38cfP6850VG0Ba722" +
        "sP5vBaz/W5EOf1Yw5J20WGDR8kYostEEPEjkndHYC27bX0nCvY0rfk4SWvUwehvAGu9txvqON/aCaH1nIfovAgqGLwypf4nFFv/Z" +
        "sdRBCm4YAQ8U/Uzl75dQY3+41y4fffla/qGzOObLGyt+iWOjXR8aPz9q18f5Pq/Av3lDE9lgAvHMEvtFZ2kJ95mAguGZTp7P4j87" +
        "ZvHlmY/RI1E09D/DsV9Eu/6HzuLnNW3J/vrY5T2v/Qr81G/oIu9IIPaNeGbpKGShrhFQMKxRynNMLMRoeSI6ORLDnSagaDiN2kAE" +
        "qgrEWo5WdRCdTy8QzybRpocYFUDB0OfMxqKM1mf0ou5FwENGLzPVZ5yiri9gDdc3NsLbm+eRt/H/p2Doe44t0r7nr4foPXD0MEti" +
        "JPCjgLX7o4l3ygrEM0i0t7e3sh3rLZ+AgiHfnGyNKBZrtK3nOZ7AWgEPHmulHEcgh8CnHGGIYlCBeOaINmh60ronoGC4p9Lney8X" +
        "b59piTqJgKIhyUQIg8ALgVir8V+peXGYjwnsEvCssYut/5MUDP3P4XUGsZCjXb/newKlBOJBpFRf+jkm4GwCBAicKRDPFtHOHNNY" +
        "iQQUDIkmo2AosaijFexSVwS+CCgavjD4hUBKAesz5bS8Cir158u/5ZI6SMHVF1Aw1DduOYKioaX+uGN7KBl3bmXWp0D8o2zWZZ9z" +
        "lznqeIa4/rdcMscqtsoCCoaVwB0fFgs+WscpCD2hgIeThJMipCkF/rxk7R9luyD4KiYQzwzRinWoo/4FFAz9z+HaDGLxR1t7vOMI" +
        "vBLotWh4lZfPCfQiEGvwt16CFWd6gXhGiJY+UAGeL6BgON+89YixGURrHYfxxxCIB5YxMpEFgb4ErL0v8+WXQgKeCwpBjtqNgmHU" +
        "mX2dl83htZEj1gl4cFnn5CgCpQT+LtWRfqYXiGeBaNNDAHgucErB8DwEnzYUiE0iWsMQDD2IgKJhkImURnqBWGu/pI9SgNkF4t4f" +
        "LXuc4ksioGBIMhGNw4hNI1rjMAzfgcCzEONB5tnnPiNA4JiANXbMz9lvb3Gvj/bmfwS2CCgYtmiNf2xsItHGz1SGtQQ80NSS1e/s" +
        "AhXW1uyk0+Xv/j7dlJdLWMFQznKknmwqI83m+bnEg02080c2IoExBaynMef1rKzinh7trPGM00Kg8pgKhsrAHXcfm0u0jlMQemMB" +
        "fzGz8QQYfggBxcIQ09gkibiHR2syuEHHElAwjDWfNbKJzSZajb5n63O2fOMvZnrYmW3W5VtKINZOtFL96WcegbhnR5snY5lWF1Aw" +
        "VCceZoDYfKINk5BEThPw0HMatYHOE6g6kjVTlXfYzuMeHW3YBCXWTkDB0M6+15FjM4rWa/zibiPgAaiNu1H7E7BW+puz1hHHPTla" +
        "6zj6HV/kLwUUDC+JHPBAIDanaA8+9jaBHwTiQSjaDx94gwCBLwLWxxcGv2wQcB/egOXQ/QIKhv12zvwqEJvVf1+/rfqrzscR8FA0" +
        "zlzKpIxArIloZXrTy+gCcc+Ne2+00XOVXxIBBUOSieg8jJ8v8du4Lgi+Vgt4OFpNNeKBcroSsBauMHz7UiDutXHPfXmgAwiUFFAw" +
        "lNTUV2xk0UgQWCMQD0rR1hzrGAKjCcS1H220vORTRyDurdHq9H6kV+dOIaBgmGKaT08yNrVopw9swC4FPDR1OW2CPiDgmj+AN9mp" +
        "cS+NNlna0s0moGDINiN14mnVa2xy0VqNb9x+BOIByj/01s98iXS/QFzr+8925iwCce+MNku+8kwuoGBIPkGDhBebXrRB0pFGJQH/" +
        "0NsqWAd1KhCFQrROwxf2SQJxr4x20nCGIbBOQMGwzslRZQRiE4xWpje9jCoQD1V/jpqcvKYT+HTJOK7py4svAjcC7z/GvTHa+zu+" +
        "I5BIQMGQaDImCiU2xWgTpSzVjQK/XY73kHVB8NW1QFzDn7vOQPC1BeJeGK32OPoncEhAwfCazxH1BGKTjP+edL0R9Ny7QDxwRes9" +
        "D/HPJRDXbLS5spbtVoG4B249x/EEmggoGJqwG/RKIP570rFpRrt627cEPggUevj60KcfCNQQcK3WUB2rz7jfRRsrK9kMLaBgGHp6" +
        "u0suNtBo3QUu4FME4kEs2imDGYTARoG4NqNtPM3huwX6OzHub9H6i1zE0wsoGKa/BFICxIb6T8rIBJVBIB7KomWIRQwE4lqMRoLA" +
        "I4G4p0V79Ln3CaQXqF0wpAcQYFqBXy+RxQYb7fKtLwI/CMRDWrQfPvAGgZMEXH8nQXc4TNy7ltZh+EIm8FFAwfDRw085BWy6KeYl" +
        "bRDx0BYtbYACG04grrdowyUmocMC7leHCXWQUUDBkHFWxPRIwEb8SMb7IRAPcNHie41ADYG4vqLV6PvcPo1WWsD9qbSo/lIJKBhS" +
        "TYdgVgrYmFdCTXpYPNBFmzR9aVcQiOspWoWuddm5gPtR5xM4Qvhn5KBgOEPZGLUEbNS1ZMfoNx7woo2RjSxaCMT1E63F2MbMLeD+" +
        "k3t+RFdYQMFQGFR3TQQ62LibuBj0q0A88P379Vu/ElglENdMtFUHO2gqAfebqaZbsouAgmGR8DqCwLKRx+sI+cihnMBPl67iATDa" +
        "5VtfBH4Q+PvyTlwf0S7fPvny0YwCcV+JNmPucibwpmBwEYwqEBt7tFHzk9d+gXggjLa/B2eOJBDXQrRfRkpKLkUE4h6ytCId6iSf" +
        "gIjWCSgY1jk5ql8Bm32/c1c78nhIjFZ7HP3nFIi5j5YzOlG1FHDfaKlv7JQCCoaU0yKojwJFfnIDKMI4ZCfx0Li0IROU1HeBZZ7j" +
        "9fubviHwTcB94huEFwK3AgqGWxE/jy6w3BDidfRc5bddIB4ko20/0xnrBNocFXMarc3oRs0s8NcluLgfRLt864sAgXsCCoZ7Kt6b" +
        "RcANYpaZ3p5nPFwubfvZzsggsMxfvGaIRwz5BOIe8Hu+sPqJSKTzCCgY5plrmd4XiBvG0u4f4d3ZBeKBc2mzW2TPf5mneM0eq/ja" +
        "CCz7fby2icCoBDoUUDB0OGnbQnb0BoG4gUTbcIpDJxOIB9GlfZos96zpLvMRr1ljFFd7gdjbo7WPRAQEOhRQMHQ4aUKuLhA3laVV" +
        "H8wA3Qp8vkQeD6lLu/xY+Uv3i8BiHq/Le14J3BOwl99T8R6BjQIKho1gDp9OwM1muinfnXA8vC5tdydOvCuwuC6vdw/yJoFvAsu+" +
        "Ha/f3sr3IiICPQkoGHqaLbG2FIgbz9JaxmHsPgSWB9vltY+o80S5uC2veSITSWYBe3Tm2RFb1wIKhqfT50MCdwXclO6yePOJwPLg" +
        "u7w+OXTKjxaX5XVKBEnvElj243jd1YGTCBB4LaBgeG3kCAKPBOIGFe3R597PJJArluXB+PY1V5Tlo7nNd/m5/Eh6HFngv0tysfdG" +
        "u3zriwCB2gIKhtrC+p9BIG5aS5shXznWE1geoG9f641Yp+fb+Jef64ym11kEln3251kSlieBLAIKhiwzIY5RBJYbWryOkpM82gss" +
        "D9yvXmtH+mr85fPaceh/LoHYT6PNlbVsCSQSqFgwJMpSKATaCMQNLlqb0Y06o8DywF7rdUZTObcRiL1zaW0iMCoBAt8FFAzfKXxD" +
        "oJrActOL12qDVO1Y5wQIEKgvEHvk0uqPZgQCBFYLKBhWUzmQQBGB5Wb4V5HedEKAAIGNAgkPX/bFhKEJiQCBEFAwhIJG4HyB3y9D" +
        "ukleEHwRIDClwLL/xeuUAJImUEDgtC4UDKdRG4jAQ4G4YS7t4UE+IECAQOcC/1zit9ddEHwR6E1AwdDbjIm3P4FtES8303jddqaj" +
        "CRAgkE8g9rKl/ZovPBERILBGQMGwRskxBNoILDfZeG0TgVEJEPgg4IdVArFnLW3VCQ4iQCC3gIIh9/yIjsAisNx8Py9veCVAgEAy" +
        "gWWfShaWcAjcFfDmBgEFwwYshxJIIPDHJYblphyvlx99ESBAoJlA7ENLaxaEgQkQqCugYKjrq/ejAs5/JeBG/UrI5wQIlBZY9p14" +
        "Ld23/ggQSCigYEg4KUIisEMgbtxL23G6UwjUFzBC1wLL/hKv9Ko9WAAACLhJREFUXScieAIEtgsoGLabOYNAdoG4oV+37PGKjwCB" +
        "fALXe0h8ny9CEbUUMPZkAgqGySZculMKxM1+aVMCSJoAgVUC8R9VsFesonIQgbkEFAwjz7fcCPwosDwMxOuPn3qHAIHZBGIvWFr8" +
        "RxVmy1++BAisEFAwrEByCIFBBZaHhOV10DTHSEsWBAoJXP8pQqz9Qt3qhgCBkQUUDCPPrtwIbBOIh4elbTvT0QQIZBZY1nW8+lOE" +
        "9jMlAgLdCSgYupsyARM4RSAeLK7bKYMahACBIgLXaze+L9KpTggQmFdAwfBo7r1PgMC1QDx0LO36fd8TIJBDYFmf8ZojIlEQIDCM" +
        "gIJhmKmUCIHTBOKB5LqdNvDegZxHYECB6zUY3w+YopQIEMgioGDIMhPiINCvQDysXLd+MxE5gbwC12ssvs8bad3I9E6AQAMBBUMD" +
        "dEMSGFwgHmau2+DpSo9AFYHrNRTfVxlEpwQIEFgjUKdgWDOyYwgQmEUgHnZu2yy5y5PAGoHb9RE/rznPMQQIEDhFQMFwCrNBCPQr" +
        "UCnyeCC6bpWG0S2BlALX1358nzJIQREgQGARUDAsEl4JEGgpEA9N161lLMYmUFrg+tqO70v3v7Y/xxEgQGCXgIJhF5uTCBCoLBAP" +
        "Vbet8pC6J1BE4Pa6jZ+LdKwTAgQIvAuc+52C4VxvoxEgsF8gHrxu2/7enEnguMDt9Rg/H+9VDwQIEEgmoGBINiHCGUtANtUF4gHt" +
        "Xqs+sAGmEvh8ydZ1dkHwRYDAnAIKhjnnXdYERhe493D31+hJy++wQFwj966dP97e3g53rgMCBAj0KqBg6HXmxE2AwFaB3y8n3HsY" +
        "jPcuH/maSCDm/F6La2QiBqkSmFVA3lsFFAxbxRxPgMCIAvceHpf3Rsx3hpwe/WlBzOsM+cuRAAECxQQUDMUodVRaQH8EkgjEA+aj" +
        "FiHGg2m8aucJ/PdtqEfzEu/704JvSF4IECBwVEDBcFTQ+QQIzCywPJjG66u2POTO6LUl51eO8fnPlw7j9fLiiwABAgRqCygYagvr" +
        "nwABAl8FlofceNBd276e2e+va/O8Pq7fbEVOYAoBSc4ooGCYcdblTIBALwLXD9I9ft+LszgJECBA4ImAguEJTs8fiZ0AAQIECBAg" +
        "QIBACQEFQwlFfRAgQKCegJ4JECBAgEBTAQVDU36DEyBAgAABAvMIyJRAnwIKhj7nTdQECBAgQIAAAQIEThFQMNxh9hYBAgQIECBA" +
        "gAABAl8FFAxfHfxKgMCYArIiQIAAAQIEDgooGA4COp0AAQIECBA4Q8AYBAi0ElAwtJI3LgECBAgQIECAAIEOBIoXDB3kLEQCBAgQ" +
        "IECAAAECBFYKKBhWQjmMwIQCUiZAgAABAgQIvCkYXAQECBAgQGB4AQkSIEBgv4CCYb+dMwkQIECAAAECBAicK9BgNAVDA3RDEiBA" +
        "gAABAgQIEOhFQMHQy0yJszcB8RIgQIAAAQIEhhBQMAwxjZIgQIAAgXoCeiZAgMDcAgqGuedf9gQIECBAgACBeQRkuktAwbCLzUkE" +
        "CBAgQIAAAQIE5hBQMMwxz71lKV4CBAgQIECAAIEkAgqGJBMhDAIECIwpICsCBAgQ6F1AwdD7DIqfAAECBAgQIHCGgDGmFVAwTDv1" +
        "EidAgAABAgQIECDwWkDB8NqotyPES4AAAQIECBAgQKCYgIKhGKWOCBAgUFpAfwQIECBAoL2AgqH9HIiAAAECBAgQGF1AfgQ6FlAw" +
        "dDx5QidAgAABAgQIECBQW0DB8FHYTwQIECBAgAABAgQIXAkoGK4wfEuAwEgCciFAgAABAgRKCCgYSijqgwABAgQIEKgnoGcCBJoK" +
        "KBia8hucAAECBAgQIECAQG6BkgVD7kxFR4AAAQIECBAgQIDAZgEFw2YyJxCYQUCOBAgQIECAAIGvAgqGrw5+JUCAAAECYwrIigAB" +
        "AgcFFAwHAZ1OgAABAgQIECBA4AyBVmMoGFrJG5cAAQIECBAgQIBABwIKhg4mSYi9CYiXAAECBAgQIDCOgIJhnLmUCQECBAiUFtAf" +
        "AQIECLwpGFwEBAgQIECAAAECwwtIcL+AgmG/nTMJECBAgAABAgQIDC+gYBh+intLULwECBAgQIAAAQKZBBQMmWZDLAQIEBhJQC4E" +
        "CBAgMISAgmGIaZQEAQIECBAgQKCegJ7nFlAwzD3/sidAgAABAgQIECDwVEDB8JSntw/FS4AAAQIECBAgQKCsgIKhrKfeCBAgUEZA" +
        "LwQIECBAIImAgiHJRAiDAAECBAgQGFNAVgR6F1Aw9D6D4idAgAABAgQIECBQUUDB8B3XNwQIECBAgAABAgQI3AooGG5F/EyAQP8C" +
        "MiBAgAABAgSKCSgYilHqiAABAgQIECgtoD8CBNoLKBjaz4EICBAgQIAAAQIECKQVKFQwpM1PYAQIECBAgAABAgQIHBBQMBzAcyqB" +
        "IQUkRYAAAQIECBC4ElAwXGH4lgABAgQIjCQgFwIECJQQUDCUUNQHAQIECBAgQIAAgXoCTXtWMDTlNzgBAgQIECBAgACB3AIKhtzz" +
        "I7reBMRLgAABAgQIEBhMQMEw2IRKhwABAgTKCOiFAAECBL4KKBi+OviVAAECBAgQIEBgTAFZHRRQMBwEdDoBAgQIECBAgACBkQUU" +
        "DCPPbm+5iZcAAQIECBAgQCCdgIIh3ZQIiAABAv0LyIAAAQIExhFQMIwzlzIhQIAAAQIECJQW0B+BNwWDi4AAAQIECBAgQIAAgYcC" +
        "CoaHNJ19IFwCBAgQIECAAAECFQQUDBVQdUmAAIEjAs4lQIAAAQKZBBQMmWZDLAQIECBAgMBIAnIhMISAgmGIaZQEAQIECBAgQIAA" +
        "gToCCoZw1QgQIECAAAECBAgQuCugYLjL4k0CBHoVEDcBAgQIECBQVkDBUNZTbwQIECBAgEAZAb0QIJBEQMGQZCKEQYAAAQIECBAg" +
        "QCCjwPGCIWNWYiJAgAABAgQIECBAoIjA/wEAAP//t5hUuwAAAAZJREFUAwBO13yKy4g7EQAAAABJRU5ErkJggg==";

    private const string HideImageBase64 =
        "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";

    /// <summary>
    /// Décode une image intégrée (base64) en ImageSource.
    /// CacheOption.OnLoad : l'image est lue tout de suite, le flux
    /// peut être fermé. Freeze : l'image est partageable et peut
    /// servir de valeur par défaut partagée entre les contrôles.
    /// </summary>
    private static ImageSource EmbeddedEyeImage(string base64)
    {
        byte[] bytes = System.Convert.FromBase64String(base64);
        using System.IO.MemoryStream stream = new(bytes);
        Media.Imaging.BitmapImage image = new();
        image.BeginInit();
        image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    #endregion

    #region Dependency Properties

    /// <summary>
    /// True = mot de passe visible (mode texte), False = masqué
    /// (mode mot de passe). Lecture/écriture : l'œil la bascule,
    /// et on peut aussi la basculer en code (get/set). Liée en
    /// TwoWay par défaut : IsPasswordRevealed="{Binding
    /// Visible}" voit chaque bascule de l'œil (et du survol, en mode
    /// RevealOnHover — posé avec SetCurrentValue, donc le Binding
    /// survit), sans avoir à écrire Mode=TwoWay.
    /// </summary>
    public static readonly DependencyProperty IsPasswordRevealedProperty =
        DependencyProperty.Register(
            nameof(IsPasswordRevealed),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsPasswordRevealedChanged));

    /// <summary>
    /// Le mot de passe se révèle tant que la souris survole le champ
    /// (sans cliquer). Faux par défaut (comportement actuel : on clique
    /// sur l'œil pour basculer). Quand c'est vrai, l'œil disparaît
    /// (il ne sert plus à rien) et le survol du champ révèle le texte.
    /// </summary>
    public static readonly DependencyProperty RevealOnHoverProperty =
        DependencyProperty.Register(
            nameof(RevealOnHover),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false, OnRevealOnHoverChanged));

    /// <summary>Le mot de passe se révèle tant que la souris survole le champ (sans cliquer).</summary>
    [Category("Comportement")]
    [Description("Le mot de passe se révèle tant que la souris survole le champ (sans cliquer).")]
    public bool RevealOnHover
    {
        get => (bool)GetValue(RevealOnHoverProperty);
        set => SetValue(RevealOnHoverProperty, value);
    }

    private static void OnRevealOnHoverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom control) control.RefreshRevealOnHover();
    }

    /// <summary>
    /// Autorise copie, coupe, glisser-sortant et menu
    /// contextuel pendant la révélation. FAUX par défaut
    /// (audit 2027-01-01, F01/F04) : comme le PasswordBox
    /// natif, le clair révélé ne part pas au presse-papiers
    /// (historique Win+V et synchronisation cloud compris).
    /// Vrai = opt-in explicite de l'app, qui accepte que le
    /// clair copié survive au remasquage et à Clear().
    /// L'annulation (undo/redo) reste coupée dans les deux
    /// cas : parité PasswordBox natif, aucun opt-in.
    /// </summary>
    public static readonly DependencyProperty AllowCopyWhenRevealedProperty =
        DependencyProperty.Register(
            nameof(AllowCopyWhenRevealed),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false));

    /// <summary>Autorise copie/coupe/glisser/menu contextuel en mode révélé (faux par défaut).</summary>
    [Category("Comportement")]
    [Description("Autorise copie, coupe, glisser-sortant et menu contextuel pendant la révélation. Faux par défaut : le clair ne part pas au presse-papiers.")]
    public bool AllowCopyWhenRevealed
    {
        get => (bool)GetValue(AllowCopyWhenRevealedProperty);
        set => SetValue(AllowCopyWhenRevealedProperty, value);
    }

    /// <summary>
    /// Autorise un client d'automatisation (UIA, autre
    /// processus) à RÉVÉLER le mot de passe par le motif
    /// Toggle. FAUX par défaut (audit 2027-01-01, F05 /
    /// SEC-W01) : sans geste de l'utilisateur, un autre
    /// processus ne fait pas apparaître le clair à l'écran.
    /// Remasquer par Toggle reste toujours permis (sens sûr),
    /// et l'état ToggleState reste lisible. Vrai = opt-in
    /// d'accessibilité assumé par l'app (l'œil visuel est
    /// hors arbre UIA) ; le peer du champ clair reste
    /// IsPassword/valeur vide même alors, et le remasquage
    /// automatique (perte de focus, déchargement…) s'applique.
    /// </summary>
    public static readonly DependencyProperty AllowAutomationRevealProperty =
        DependencyProperty.Register(
            nameof(AllowAutomationReveal),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false));

    /// <summary>Autorise la révélation par UIA/Toggle (faux par défaut ; remasquer reste permis).</summary>
    [Category("Comportement")]
    [Description("Autorise un client UIA d'un autre processus à révéler le mot de passe par Toggle. Faux par défaut ; remasquer reste toujours permis.")]
    public bool AllowAutomationReveal
    {
        get => (bool)GetValue(AllowAutomationRevealProperty);
        set => SetValue(AllowAutomationRevealProperty, value);
    }

    /// <summary>
    /// Autorise un client d'automatisation (UIA) à poser le
    /// mot de passe par ValuePattern.SetValue. VRAI par
    /// défaut : parité du PasswordBox natif et contrat
    /// d'accessibilité/automatisation existant (rupture
    /// majeure si on le coupait d'office). Faux = opt-out :
    /// SetValue lève ElementNotEnabledException et
    /// IsReadOnly UIA devient vrai. Poser une valeur vide
    /// par UIA remasque, comme Clear().
    /// </summary>
    public static readonly DependencyProperty AllowAutomationSetValueProperty =
        DependencyProperty.Register(
            nameof(AllowAutomationSetValue),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(true));

    /// <summary>Autorise SetValue UIA (vrai par défaut, parité native ; faux = opt-out).</summary>
    [Category("Comportement")]
    [Description("Autorise un client UIA à poser le mot de passe par SetValue. Vrai par défaut (parité PasswordBox natif) ; faux refuse l'écriture UIA.")]
    public bool AllowAutomationSetValue
    {
        get => (bool)GetValue(AllowAutomationSetValueProperty);
        set => SetValue(AllowAutomationSetValueProperty, value);
    }

    /// <summary>
    /// Vide le mot de passe au déchargement du contrôle
    /// (changement d'onglet, fermeture). FAUX par défaut :
    /// le déchargement remasque toujours, mais la valeur
    /// survit au retour (contrat des formulaires à onglets).
    /// Vrai = le secret ne survit pas au déchargement ;
    /// PasswordChanged part si le champ n'était pas vide.
    /// </summary>
    public static readonly DependencyProperty ClearOnUnloadProperty =
        DependencyProperty.Register(
            nameof(ClearOnUnload),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false));

    /// <summary>Vide le mot de passe au déchargement (faux par défaut ; remasquage toujours).</summary>
    [Category("Comportement")]
    [Description("Vide le mot de passe quand le contrôle est déchargé. Faux par défaut : seul le remasquage est automatique.")]
    public bool ClearOnUnload
    {
        get => (bool)GetValue(ClearOnUnloadProperty);
        set => SetValue(ClearOnUnloadProperty, value);
    }

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));

    // Composante de coin saine (audit 2026-12-05, harmonisation
    // RA5.8 avec NumericUpDownCustom) : NaN, infini ou négatif
    // -> 0. Sans coercition, un CornerRadius NaN donnait une
    // géométrie NaN à PART_GlowBorder.
    internal static double AssainirEspacement(double valeur)
    {
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : Math.Min(valeur, 10000);
    }

    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        CornerRadius coins = (CornerRadius)baseValue;
        return new CornerRadius(
            AssainirEspacement(coins.TopLeft), AssainirEspacement(coins.TopRight),
            AssainirEspacement(coins.BottomRight), AssainirEspacement(coins.BottomLeft));
    }

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »). "Mot de passe").
    /// Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(PasswordRevealCustom),
            new PropertyMetadata("", null, CoerceWatermark));

    // Plafond du texte d'aide (audit 2026-12-05, même famille
    // que Format/Prefix/Suffix de NumericUpDownCustom) : la
    // valeur effective est tronquée à 256 caractères — un
    // Watermark géant venu de données coûterait une mesure de
    // TextBlock démesurée à chaque layout. null devient ""
    // (le défaut). Coupe sans casser une paire de substitution.
    private static object CoerceWatermark(DependencyObject d, object baseValue)
    {
        string? texte = baseValue as string;
        if (texte == null) return "";
        return texte.Length <= 256
            ? texte
            : texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
    }

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// (Couleur pleine, sans opacité : c'est elle qui fait la
    /// différence avec le texte tapé.)
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>
    /// Caractère affiché à la place de chaque lettre en mode masqué.
    /// Défaut : • (rond plein).
    /// </summary>
    public static readonly DependencyProperty PasswordCharProperty =
        DependencyProperty.Register(
            nameof(PasswordChar),
            typeof(char),
            typeof(PasswordRevealCustom),
            new PropertyMetadata('●', null, CoercePasswordChar));

    // Caractère de masquage sain (audit 2027-01-01, F18) :
    // nul, contrôle ou blanc rendraient longueur et vacuité
    // ambiguës (champ « vide » en apparence plein de points
    // invisibles, ou l'inverse) : coercés au rond plein.
    internal static char CoercePasswordCharValue(char valeur)
        => valeur == '\0' || char.IsControl(valeur) || char.IsWhiteSpace(valeur) ? '●' : valeur;

    private static object CoercePasswordChar(DependencyObject d, object baseValue)
        => CoercePasswordCharValue((char)baseValue);

    /// <summary>
    /// Longueur max du mot de passe (0 = illimitée ; une valeur
    /// négative est coercée à 0, v58 — le MaxLength natif refuse
    /// les négatifs et la liaison interne serait rejetée).
    /// Appliquée aux deux champs internes. Sémantique du
    /// PasswordBox natif : MaxLength contraint la
    /// SAISIE (frappe et collage bloqués au-delà), il ne tronque
    /// pas une valeur posée en code. Poser Password plus long
    /// que MaxLength en code garde donc la valeur complète, et
    /// les champs internes la montrent en entier : la DP et les
    /// champs ne peuvent pas se désynchroniser (voir
    /// SyncPasswordToBoxes, qui repose la valeur sans limite si
    /// un champ interne la tronquait). L'utilisateur peut alors
    /// effacer, mais pas ajouter de caractères tant qu'il est
    /// au-delà de la limite — comme le natif.
    /// </summary>
    public static readonly DependencyProperty MaxLengthProperty =
        DependencyProperty.Register(
            nameof(MaxLength),
            typeof(int),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(0, OnMaxLengthChanged, CoerceMaxLength));

    private static object CoerceMaxLength(DependencyObject d, object baseValue) =>
        CoerceMaxLengthValue((int)baseValue);

    internal static int CoerceMaxLengthValue(int valeur)
    {
        return valeur < 0 ? 0 : valeur;
    }

    // Le plafond des champs internes est posé en code (pas
    // seulement par le Binding Cap du template livré) : un
    // template consommateur sans ce Binding ne doit pas
    // laisser coller au-delà de 65 536 (audit 2027-01-01,
    // F14). Le Binding MaxLength du template est donc retiré
    // à l'application et ce callback tient les champs à jour.
    private static void OnMaxLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c) c.AppliquerPlafondInterne();
    }

    private void AppliquerPlafondInterne()
    {
        int plafond = MaxLengthCapConverter.Cap(MaxLength);
        _pwdBox?.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty, plafond);
        _txtBox?.SetCurrentValue(Controls.TextBox.MaxLengthProperty, plafond);
    }

    /// <summary>
    /// Image de l'œil affichée quand le mot de passe est VISIBLE.
    /// Défaut : l'icône œil intégrée au fichier (base64, aucune
    /// image externe requise).
    /// </summary>
    public static readonly DependencyProperty RevealImageProperty =
        DependencyProperty.Register(
            nameof(RevealImage),
            typeof(ImageSource),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(EmbeddedEyeImage(RevealImageBase64), OnEyeImageChanged, FreezableHelper.CoercerPour(() => RevealImageProperty)));

    /// <summary>
    /// Image de l'œil affichée quand le mot de passe est MASQUÉ.
    /// Défaut : l'icône œil intégrée au fichier (base64, aucune
    /// image externe requise).
    /// </summary>
    public static readonly DependencyProperty HideImageProperty =
        DependencyProperty.Register(
            nameof(HideImage),
            typeof(ImageSource),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(EmbeddedEyeImage(HideImageBase64), OnEyeImageChanged, FreezableHelper.CoercerPour(() => HideImageProperty)));

    /// <summary>
    /// Couleur de l'œil. null (défaut) = l'image telle quelle (noire).
    /// Si définie (couleur unie), l'image de l'œil est recolorée avec
    /// cette couleur (même taille, même position que l'œil noir).
    /// </summary>
    public static readonly DependencyProperty EyeColorProperty =
        DependencyProperty.Register(
            nameof(EyeColor),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnEyeColorChanged, FreezableHelper.CoercerPour(() => EyeColorProperty)));

    /// <summary>
    /// Couleur de l'œil quand la souris le survole. null (défaut) =
    /// pas de changement au survol (l'œil garde EyeColor).
    /// </summary>
    public static readonly DependencyProperty EyeHoverColorProperty =
        DependencyProperty.Register(
            nameof(EyeHoverColor),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnEyeColorChanged, FreezableHelper.CoercerPour(() => EyeHoverColorProperty)));

    /// <summary>
    /// Largeur (en px) du bouton œil. Défaut : 45.
    /// </summary>
    public static readonly DependencyProperty EyeWidthProperty =
        DependencyProperty.Register(
            nameof(EyeWidth),
            typeof(double),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(45.0, null, CoerceEyeWidth));

    // Largeur d'œil saine : non finie -> défaut 45, sinon bornée
    // à [0, 512]. Sans coercition, un EyeWidth énorme écrasait
    // la colonne du champ à 0 et un EyeWidth négatif était
    // rejeté en silence par le Binding de Width du bouton.
    private static object CoerceEyeWidth(DependencyObject d, object baseValue)
    {
        double valeur = (double)baseValue;
        return Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, 512.0) : 45.0;
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Validation (nouveau v61) : verdict de l'app + message,
    // mécanisme partagé ValidationHelper (Common.cs), miroir
    // du Badge. ValidationState null = éteint (aucun espace) ;
    // état non null = espace du message alloué immédiatement,
    // hauteur constante ensuite (aucun saut de layout).
    /// <summary>
    /// Verdict de validation posé par l'application : Normal,
    /// Error ou Success. null (défaut) = validation éteinte :
    /// aucun espace réservé, aucune bordure spéciale. Dès
    /// qu'un état non null est posé, l'espace du message est
    /// alloué immédiatement et ne change plus de hauteur
    /// entre Normal, Error et Success. La librairie ne
    /// produit jamais ce verdict : les règles (« champ
    /// requis », « pas de négatifs ») restent à l'app.
    /// IsValid (CustomRegex) n'y est pas lié (rapport Samuel
    /// v0.1.87) : c'est le verdict seul, sans message, sans
    /// espace réservé et sans bordure imposés — l'app qui
    /// veut afficher l'erreur pose elle-même ValidationState
    /// et ValidationMessage à partir d'IsValid.
    /// </summary>
    public static readonly DependencyProperty ValidationStateProperty =
        DependencyProperty.Register(
            nameof(ValidationState),
            typeof(ValidationState?),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, ValidationHelper.CoercerEtat));

    /// <summary>
    /// Message affiché dans la rangée réservée quand l'état
    /// effectif est Error ou Success (en Normal seulement si
    /// ShowNormalValidationMessage est vrai). null ou vide
    /// (défaut) = bordure seule. Un message plus long que ValidationMessageLines
    /// lignes est tronqué « … » : la hauteur ne grandit
    /// jamais. L'affichage est borné à 1 000 caractères
    /// (la propriété, elle, n'est jamais modifiée).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ValidationMessage),
            typeof(string),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged));

    /// <summary>
    /// État réellement rendu : le verdict de l'app seul
    /// (IsValid / CustomRegex n'y participent pas). null =
    /// validation éteinte.
    /// Lecture seule : l'app le lit (ex. bouton « Envoyer »
    /// actif seulement si aucun champ n'est en Error).
    /// </summary>
    private static readonly DependencyPropertyKey EffectiveValidationStatePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(EffectiveValidationState),
            typeof(ValidationState?),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance EffectiveValidationState.</summary>
    public static readonly DependencyProperty EffectiveValidationStateProperty =
        EffectiveValidationStatePropertyKey.DependencyProperty;

    /// <summary>
    /// Position du message par rapport au champ : Below
    /// (défaut, sous le champ) ou Above (au-dessus). La
    /// hauteur réservée est la même dans les deux cas.
    /// </summary>
    public static readonly DependencyProperty ValidationMessagePositionProperty =
        DependencyProperty.Register(
            nameof(ValidationMessagePosition),
            typeof(ValidationMessagePosition),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(ValidationMessagePosition.Below, OnValidationPropertyChanged, ValidationHelper.CoercerPosition));

    /// <summary>
    /// Hauteur réservée du message, en lignes de la police du
    /// champ. Défaut 1, borné [1, 5] : au-delà, le message
    /// est tronqué « … », jamais de croissance.
    /// </summary>
    public static readonly DependencyProperty ValidationMessageLinesProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageLines),
            typeof(int),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(1, OnValidationPropertyChanged, ValidationHelper.CoercerLignes));

    /// <summary>
    /// Couleur d'erreur (bordure + message). null (défaut) =
    /// rouge classique gelé #FFE53935. Aucun câblage
    /// automatique au thème : pour suivre le thème, lier
    /// soi-même {DynamicResource ThemeError}.
    /// </summary>
    public static readonly DependencyProperty ValidationErrorBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationErrorBrush),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationErrorBrushProperty)));

    /// <summary>
    /// Couleur de succès (bordure + message). null (défaut) =
    /// vert classique gelé #FF43A047. Pour suivre le thème,
    /// lier soi-même {DynamicResource ThemeSuccess}.
    /// </summary>
    public static readonly DependencyProperty ValidationSuccessBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationSuccessBrush),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationMessageForegroundProperty)));

    /// <summary>
    /// Affiche le glyphe d'état (« ⚠ » en Error, « ✓ » en
    /// Success) devant le message. Vrai par défaut : la
    /// couleur seule ne doit pas porter l'information.
    /// </summary>
    public static readonly DependencyProperty ShowValidationIconProperty =
        DependencyProperty.Register(
            nameof(ShowValidationIcon),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(true, OnValidationPropertyChanged));

    /// <summary>
    /// Affiche ValidationMessage aussi en état Normal. Faux
    /// par défaut (rapport Samuel v0.1.87) : en Normal, aucun
    /// message ne s'affiche — la rangée reste réservée
    /// (Hidden, aucun saut de layout entre Normal, Error et
    /// Success), seul le texte est masqué. Vrai = l'app qui
    /// veut un message en Normal l'affiche, sans glyphe.
    /// </summary>
    public static readonly DependencyProperty ShowNormalValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ShowNormalValidationMessage),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged),
            value => value is BadgePosition position && Compat.EnumDefini(position));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    #endregion

    #region Événements PasswordChanged / IsPasswordRevealedChanged

    /// <summary>
    /// Se déclenche quand le mot de passe change (frappe dans
    /// l'un ou l'autre champ, pose en code, Clear), comme le
    /// PasswordBox de WPF. Poser la même valeur ne déclenche
    /// rien. Le mot de passe se lit dans Password ou
    /// SecurePassword (v59, lot 3 : Password n'est plus
    /// bindable, l'événement est le canal de notification).
    /// En XAML : PasswordChanged="MonMotDePasse_PasswordChanged".
    /// En code : monMotDePasse.PasswordChanged += (s, e) => { string n = monMotDePasse.Password; };
    /// </summary>
    public static readonly RoutedEvent PasswordChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PasswordChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(PasswordRevealCustom));

    /// <summary>PasswordChanged.</summary>
    public event RoutedEventHandler PasswordChanged
    {
        add => AddHandler(PasswordChangedEvent, value);
        remove => RemoveHandler(PasswordChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand IsPasswordRevealed change (clic sur
    /// l'œil, survol avec RevealOnHover, code ou Binding), avec
    /// l'ancien et le nouvel état (vrai = mot de passe visible)
    /// .
    /// En XAML : IsPasswordRevealedChanged="MonMotDePasse_IsPasswordRevealedChanged".
    /// </summary>
    public static readonly RoutedEvent IsPasswordRevealedChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(IsPasswordRevealedChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<bool>),
            typeof(PasswordRevealCustom));

    /// <summary>IsPasswordRevealedChanged.</summary>
    public event RoutedPropertyChangedEventHandler<bool> IsPasswordRevealedChanged
    {
        add => AddHandler(IsPasswordRevealedChangedEvent, value);
        remove => RemoveHandler(IsPasswordRevealedChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>
    /// Le mot de passe. Propriété CLR NON bindable,
    /// comme le PasswordBox de WPF : il n'existe pas de
    /// PasswordProperty, un Binding posé sur Password n'a donc
    /// aucun effet (le texte clair ne voyage jamais dans une
    /// source de Binding). Lecture et écriture en code seulement :
    /// la frappe lève PasswordChanged, Clear() vide le champ.
    /// Poser null vaut poser "" (le PasswordBox natif ne retourne
    /// jamais null). Posé plus long que MaxLength, il est conservé
    /// tel quel et affiché en entier : MaxLength contraint la
    /// frappe et le collage, pas les poses en code (v58, W14 —
    /// voir MaxLength).
    /// Sécurité, en toute honnêteté : le mot de passe est stocké
    /// dans un SecureString interne ; la frappe masquée est
    /// adoptée via SecurePassword du champ interne, sans chaîne.
    /// Chaînes transitoires inévitables : le get de cette
    /// propriété (une string est immuable et non effaçable —
    /// pour un vrai secret, préfère SecurePassword), la pose
    /// dans le champ interne visible (leurs API n'acceptent
    /// qu'une string ; un seul champ porte le secret à la
    /// fois), TextBox.Text pendant la révélation (c'est le
    /// principe du mode visible ; effacé au masquage) et le
    /// match CustomRegex si un regex est posé (plafond texte
    /// 1 000 000, pose au-delà de 65 536 tronquée au stockage
    /// et invalide — voir CustomRegex). La frappe, masquée ou
    /// révélée, et le calcul de force ne créent aucune chaîne
    /// côté librairie (audit 2027-01-01, F08). Aucune n'est
    /// journalisée. Poser null ou "" remasque, comme Clear().
    /// Ne jamais poser un vrai secret en XAML littéral : il
    /// vivrait en source et en BAML (démo seulement).
    /// Patron MVVM : un attached behavior côté app qui écoute
    /// PasswordChanged et pousse SecurePassword (ou Password)
    /// dans le ViewModel — la librairie n'impose aucun helper
    /// qui retiendrait le clair par défaut (exemple au README).
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Password
    {
        get
        {
            // Affinité de thread : le PasswordBox natif lève hors thread
            // UI ; sans VerifyAccess, une lecture hors thread courait
            // contre le remplacement du SecureString (lecture d'un
            // SecureString disposé).
            VerifyAccess();
            return ExtraireMotDePasseTransitoire();
        }
        set
        {
            VerifyAccess();
            // Longueur brute retenue avant troncature SecureString
            // (65536) : la borne de validation regex doit voir le
            // dépassement même si le stockage est tronqué (SEC-20).
            _longueurPoseeBrute = value?.Length ?? 0;
            // Pose vide en code = Clear déguisé : remasquer
            // (en finally, même si un handler lève pendant la
            // pose), sinon le prochain mot de passe tapé
            // s'afficherait en clair (audit 2027-01-01, F03).
            try
            {
                PoserMotDePasse(SecurePasswordHelper.CreerSecureString(value));
            }
            finally
            {
                if (string.IsNullOrEmpty(value)) Remasquer();
            }
        }
    }

    /// <summary>
    /// Copie défensive du mot de passe en SecureString (v59,
    /// lot 3), comme PasswordBox.SecurePassword : chaque lecture
    /// retourne une copie indépendante — la modifier ou la
    /// disposer ne touche pas le mot de passe du contrôle.
    /// L'appelant possède la copie (using / Dispose).
    /// Thread d'interface seulement (contrat, parité
    /// PasswordBox natif) : lire un mot de passe depuis un
    /// thread d'arrière-plan lève InvalidOperationException
    /// (VerifyAccess), comme le natif — seul Clear() est
    /// renvoyé (TPL-10), car il ne transporte aucune valeur
    /// sensible vers l'appelant.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SecureString SecurePassword
    {
        get
        {
            VerifyAccess();
            return SecurePasswordHelper.CopierSecureString(_motDePasseSecurise);
        }
    }

    /// <summary>
    /// Vide le mot de passe (les deux champs internes inclus,
    /// historique d'annulation du champ clair compris) ET
    /// remasque, comme PasswordBox.Clear() plus le retour au
    /// mode masqué (audit 2027-01-01, F03 : un Clear en mode
    /// révélé ne laisse pas le champ en clair pour la frappe
    /// suivante). Lève PasswordChanged si le champ
    /// n'était pas déjà vide. Appelable depuis n'importe
    /// quel thread (TPL-10) : renvoyé en synchrone sur le
    /// thread d'interface — les champs sont vidés et
    /// PasswordChanged est levé avant le retour. (Password
    /// et SecurePassword, eux, gardent l'affinité de thread
    /// native : voir leurs documentations.)
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public void Clear()
    {
        // Repli d'arrêt : le renvoi abandonné pendant l'arrêt du
        // Dispatcher laissait le mot de passe en mémoire sans signal
        // (le résumé promettait le vidage avant retour).
        // SecureString.Clear est sûr hors thread : vider au moins le
        // secret stocké ; les champs visuels et PasswordChanged ne
        // peuvent plus partir (le Dispatcher s'arrête), TraceWarning
        // le nomme.
        if (!Dispatcher.CheckAccess() && Dispatcher.HasShutdownStarted)
        {
            try { _motDePasseSecurise.Clear(); } catch { /* déjà disposé */ }
            _longueurPoseeBrute = 0;
            System.Diagnostics.Trace.TraceWarning(
                "PasswordRevealCustom.Clear : Dispatcher en arrêt — secret stocké vidé, champs et événement non levés.");
            return;
        }
        RenvoiUI.Executer(this, ClearCore, "PasswordRevealCustom.Clear");
    }

    private void ClearCore()
    {
        VerifyAccess();
        _longueurPoseeBrute = 0;
        // Remasquer d'abord : le champ clair est vidé par la
        // synchronisation du masquage avant même la pose vide,
        // donc une exception de handler pendant la pose ne
        // laisse pas de clair résiduel (F10). Un contenu déjà
        // copié au presse-papiers avant l'appel ne peut pas
        // être rappelé (copie bloquée par défaut, voir
        // AllowCopyWhenRevealed) ; Clear ne lit pas le
        // presse-papiers de l'utilisateur pour le deviner.
        Remasquer();
        PoserMotDePasse(new SecureString());
    }

    // Remasquage sûr : SetCurrentValue préserve un Binding
    // TwoWay sur IsPasswordRevealed (la source voit le
    // remasquage) ; aucun effet si déjà masqué.
    private void Remasquer()
    {
        if (IsPasswordRevealed)
            SetCurrentValue(IsPasswordRevealedProperty, false);
        else
            ViderTexteInterne();
    }

    /// <summary>True = mot de passe visible (mode texte), False = masqué (mode mot de passe).</summary>
    [Category("Comportement")]
    [Description("True = mot de passe visible (mode texte), False = masqué (mode mot de passe).")]
    public bool IsPasswordRevealed
    {
        get => (bool)GetValue(IsPasswordRevealedProperty);
        set => SetValue(IsPasswordRevealedProperty, value);
    }

    /// <summary>Coins arrondis du champ.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure quand le champ a le focus (clavier).</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le champ a le focus (clavier).")]
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »).")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du texte d'aide.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'aide.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    /// <summary>Caractère affiché à la place de chaque lettre en mode masqué.</summary>
    [Category("Comportement")]
    [Description("Caractère affiché à la place de chaque lettre en mode masqué.")]
    public char PasswordChar
    {
        get => (char)GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    /// <summary>Longueur max du mot de passe (0 = illimitée ; une valeur négative est coercée à 0, v58 — le MaxLength natif refuse les négatifs et la liaison interne serait rejetée).</summary>
    [Category("Comportement")]
    [Description("Longueur max du mot de passe (0 = illimitée ; une valeur négative est coercée à 0, v58 — le MaxLength natif refuse les négatifs et la liaison interne serait rejetée).")]
    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    /// <summary>Image de l'œil affichée quand le mot de passe est VISIBLE.</summary>
    [Category("Comportement")]
    [Description("Image de l'œil affichée quand le mot de passe est VISIBLE.")]
    public ImageSource RevealImage
    {
        get => (ImageSource)GetValue(RevealImageProperty);
        set => SetValue(RevealImageProperty, value);
    }

    /// <summary>Image de l'œil affichée quand le mot de passe est MASQUÉ.</summary>
    [Category("Comportement")]
    [Description("Image de l'œil affichée quand le mot de passe est MASQUÉ.")]
    public ImageSource HideImage
    {
        get => (ImageSource)GetValue(HideImageProperty);
        set => SetValue(HideImageProperty, value);
    }

    /// <summary>Couleur de l'œil.</summary>
    [Category("Apparence")]
    [Description("Couleur de l'œil.")]
    public Brush EyeColor
    {
        get => (Brush)GetValue(EyeColorProperty);
        set => SetValue(EyeColorProperty, value);
    }

    /// <summary>Couleur de l'œil quand la souris le survole.</summary>
    [Category("Apparence")]
    [Description("Couleur de l'œil quand la souris le survole.")]
    public Brush EyeHoverColor
    {
        get => (Brush)GetValue(EyeHoverColorProperty);
        set => SetValue(EyeHoverColorProperty, value);
    }

    /// <summary>Largeur (en px) du bouton œil.</summary>
    [Category("Disposition")]
    [Description("Largeur (en px) du bouton œil.")]
    public double EyeWidth
    {
        get => (double)GetValue(EyeWidthProperty);
        set => SetValue(EyeWidthProperty, value);
    }

    /// <summary>Neon.</summary>
    [Category("Néon")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>NeonColor.</summary>
    [Category("Néon")]
    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    /// <summary>
    /// Texte de la pastille de badge (ex. « 3 »). : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    [Category("Badge")]
    [Description("Coin ou se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille.")]
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur de la bordure de la pastille.")]
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    [Category("Badge")]
    [Description("Épaisseur de la bordure de la pastille.")]
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    /// <summary>Verdict de validation de l'app (null = éteint).</summary>
    [Category("Validation")]
    [Description("Verdict de validation posé par l'application : Normal, Error ou Success. null = validation éteinte, aucun espace réservé.")]
    public ValidationState? ValidationState
    {
        get => (ValidationState?)GetValue(ValidationStateProperty);
        set => SetValue(ValidationStateProperty, value);
    }

    /// <summary>Message affiché quand l'état effectif est Error ou Success.</summary>
    [Category("Validation")]
    [Description("Message affiché dans la rangée réservée quand l'état effectif est Error ou Success. null = bordure seule.")]
    public string? ValidationMessage
    {
        get => (string?)GetValue(ValidationMessageProperty);
        set => SetValue(ValidationMessageProperty, value);
    }

    /// <summary>État effectif rendu (verdict de l'app seul). Lecture seule.</summary>
    [Category("Validation")]
    [Description("État réellement rendu : le verdict de l'app seul, IsValid n'y est pas lié. Lecture seule.")]
    public ValidationState? EffectiveValidationState
        => (ValidationState?)GetValue(EffectiveValidationStateProperty);

    /// <summary>Position du message (Below par défaut, ou Above).</summary>
    [Category("Validation")]
    [Description("Position du message par rapport au champ : Below (défaut) ou Above.")]
    public ValidationMessagePosition ValidationMessagePosition
    {
        get => (ValidationMessagePosition)GetValue(ValidationMessagePositionProperty);
        set => SetValue(ValidationMessagePositionProperty, value);
    }

    /// <summary>Hauteur réservée du message, en lignes (1 par défaut, borné [1, 5]).</summary>
    [Category("Validation")]
    [Description("Hauteur réservée du message, en lignes de la police du champ. Borné [1, 5], troncature au-delà.")]
    public int ValidationMessageLines
    {
        get => (int)GetValue(ValidationMessageLinesProperty);
        set => SetValue(ValidationMessageLinesProperty, value);
    }

    /// <summary>Couleur d'erreur (null = rouge classique #FFE53935).</summary>
    [Category("Validation")]
    [Description("Couleur d'erreur (bordure + message). null = rouge classique gelé #FFE53935.")]
    public Brush? ValidationErrorBrush
    {
        get => (Brush?)GetValue(ValidationErrorBrushProperty);
        set => SetValue(ValidationErrorBrushProperty, value);
    }

    /// <summary>Couleur de succès (null = vert classique #FF43A047).</summary>
    [Category("Validation")]
    [Description("Couleur de succès (bordure + message). null = vert classique gelé #FF43A047.")]
    public Brush? ValidationSuccessBrush
    {
        get => (Brush?)GetValue(ValidationSuccessBrushProperty);
        set => SetValue(ValidationSuccessBrushProperty, value);
    }

    /// <summary>Couleur du texte du message (null = pinceau de l'état).</summary>
    [Category("Validation")]
    [Description("Couleur du texte du message. null = le pinceau de l'état effectif.")]
    public Brush? ValidationMessageForeground
    {
        get => (Brush?)GetValue(ValidationMessageForegroundProperty);
        set => SetValue(ValidationMessageForegroundProperty, value);
    }

    /// <summary>Affiche le glyphe « ⚠ »/« ✓ » devant le message (vrai par défaut).</summary>
    [Category("Validation")]
    [Description("Affiche le glyphe d'état devant le message. Vrai par défaut.")]
    public bool ShowValidationIcon
    {
        get => (bool)GetValue(ShowValidationIconProperty);
        set => SetValue(ShowValidationIconProperty, value);
    }

    /// <summary>Affiche ValidationMessage aussi en état Normal (faux par défaut : aucun message en Normal, rangée réservée gardée).</summary>
    [Category("Validation")]
    [Description("Affiche ValidationMessage aussi en état Normal. Faux par défaut : aucun message en Normal, la rangée réservée reste allouée.")]
    public bool ShowNormalValidationMessage
    {
        get => (bool)GetValue(ShowNormalValidationMessageProperty);
        set => SetValue(ShowNormalValidationMessageProperty, value);
    }

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Champs

    private Controls.PasswordBox? _pwdBox;
    private Controls.TextBox? _txtBox;
    private ToggleButton? _revealButton;
    private Image? _eyeImage;
    private Controls.TextBlock? _watermark;

    // Le mot de passe, en SecureString : jamais stocké en string
    // ni dans une DependencyProperty. Remplacé (et l'ancien
    // disposé) à chaque changement effectif.
    private SecureString _motDePasseSecurise = new();

    // Vrai quand la souris survole le bouton œil (pour EyeHoverColor).
    private bool _isEyeHovered;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;
    private Controls.Grid? _strengthBar;
    private Border?[] _segments = new Border?[4];

    // Garde anti-boucle : quand on copie la valeur d'un champ à l'autre,
    // les événements (PasswordChanged / TextChanged) se redéclenchent —
    // sans ce flag, ils se recopieraient en boucle.
    private bool _isSyncing;

    // Réentrance de synchronisation (audit 2027-01-01, F10) :
    // un handler consommateur qui appelle Clear() pendant une
    // pose voyait sa synchronisation avalée par la garde
    // _isSyncing, puis la pose externe reposait l'ancien
    // clair. La demande est mise en file et rejouée après la
    // passe en cours, sur l'état courant.
    private bool _syncEnAttente;

    // Glisser-sortant du champ clair : vrai si la pression
    // souris a commencé dans une sélection existante (le
    // geste que le TextEditor transforme en drag). Le
    // mouvement suivant est alors absorbé avant le natif.
    private bool _pressionDansSelection;
    private Point _pointPressionSelection;

    // Fenêtre hôte suivie pour le remasquage à la
    // désactivation (alt-tab, partage d'écran) ; rebranchée
    // à chaque Loaded, débranchée à l'Unloaded.
    private Window? _fenetreHote;

    #endregion

    #region Constructeur

    /// <summary>PasswordRevealCustom().</summary>
    public PasswordRevealCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Survol relie au theme par defaut (v0.2.6, remarque
        // Samuel : HoverBackground sans couleur / pas relie au
        // theme sur la majorite des controles). ThemeBorder
        // (Accent pour les bordures), retombee historique sans
        // theme ; valeur posee (XAML/code/Binding, Transparent
        // ou null explicite compris) toujours gagnante.
        _ = new ThemeBrushFallback(this, EyeHoverColorProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        // Taille de base + bordure + fond comme le PasswordBox d'origine :
        // sans ça, le contrôle apparaît minuscule, sans bordure et sans
        // fond (Control n'a pas de BorderBrush/BorderThickness/Background
        // par défaut). Posés avec SetCurrentValue : un Style ou une valeur
        // en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);

        // Mêmes défauts neutres que TextBoxCustom (voir son constructeur).
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte (et le curseur, et les points du mot de passe)
        // doit être sombre, sinon il est invisible dans une fenêtre
        // sombre (Foreground clair hérité sur fond blanc). Posé avec
        // SetValue (valeur locale) : SetCurrentValue perd contre
        // l'héritage, il fallait écrire Foreground="Black" en XAML
        // pour le corriger. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Déchargement : remasque toujours, quel que soit le
        // mode de révélation (œil, code, survol, UIA) — un
        // contrôle déchargé ne revient jamais révélé
        // (audit 2027-01-01, F02). ClearOnUnload vide en plus.
        Unloaded += OnUnloaded;
        Loaded += OnLoaded;
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        // Remasquage automatique (F02/F18) : désactivé ou
        // masqué, le clair ne reste pas affiché (opacité 0,5
        // ne protège rien). Le retour à activé/visible ne
        // re-révèle jamais : il faut un nouveau geste.
        if ((e.Property == IsEnabledProperty || e.Property == IsVisibleProperty)
            && e.NewValue is false)
            Remasquer();
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        FreezableHelper.TransfertHeriteSurChangement(this, e);
    }


    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // CI 444 SEC-47 : à OnApplyTemplate l'arbre du
        // template hostile n'est pas encore parenté, le
        // balayage ne voyait pas le miroir. Re-balayage au
        // Loaded (arbre matérialisé) et avant chaque pose
        // révélée (SyncPasswordToBoxesUneFois).
        NeutraliserBindingsTemplate();
        Window? fenetre = Window.GetWindow(this);
        if (!ReferenceEquals(fenetre, _fenetreHote))
        {
            if (_fenetreHote != null) _fenetreHote.Deactivated -= Fenetre_Deactivated;
            _fenetreHote = fenetre;
            if (_fenetreHote != null) _fenetreHote.Deactivated += Fenetre_Deactivated;
        }
    }

    private void Fenetre_Deactivated(object? sender, EventArgs e) => Remasquer();

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_fenetreHote != null)
        {
            _fenetreHote.Deactivated -= Fenetre_Deactivated;
            _fenetreHote = null;
        }
        _pressionDansSelection = false;
        Remasquer();
        if (ClearOnUnload)
        {
            _longueurPoseeBrute = 0;
            PoserMotDePasse(new SecureString());
        }
    }

    // Perte du focus clavier vers l'extérieur du contrôle :
    // remasquer (F02). Le clic sur l'œil ne déplace pas le
    // focus clavier (Focusable=false) ; la bascule interne
    // transfère le focus entre les deux champs, donc
    // NewFocus reste dans le contrôle et ne remasque pas.
    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsPasswordRevealed) return;
        if (e.NewFocus is DependencyObject nouveau && EstDansControle(nouveau)) return;
        // Différé d'un cran Input : le clic sur l'œil
        // (Focusable=false) peut faire transiter le focus
        // clavier avant que RevealButton_Click ne le remette
        // dans le champ — remasquer sur-le-champ lutterait
        // avec la bascule de l'œil. Au cran suivant, si le
        // focus est revenu dans le contrôle, rien ne se
        // passe ; sinon (tabulation, clic ailleurs) on
        // remasque. RevealOnHover + souris encore sur le
        // champ : le survol gouverne, pas le focus.
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () =>
        {
            if (!IsPasswordRevealed || IsKeyboardFocusWithin) return;
            if (RevealOnHover && IsMouseOver) return;
            Remasquer();
        });
    }

    private bool EstDansControle(DependencyObject element)
    {
        for (DependencyObject? courant = element; courant != null;
             courant = courant is FrameworkElement fe && fe.Parent != null ? fe.Parent
                       : courant is Visual || courant is System.Windows.Media.Media3D.Visual3D
                           ? VisualTreeHelper.GetParent(courant) : null)
        {
            if (ReferenceEquals(courant, this)) return true;
        }
        return false;
    }

    #endregion

    #region Callbacks

    /// <summary>
    /// Affiche l'indicateur de force sous le champ (4 segments).
    /// Faux par défaut (il faut l'activer explicitement, comme le Néon).
    /// Logique Expander (Samuel 2026-12-18) : true = espace
    /// alloué en dessous, taille du champ jamais touchée
    /// (Height posé = taille du champ, total = Height + 12) ;
    /// false = aucun espace.
    /// Les 4 règles (v45, 4 regex, voir ComputeStrength) : on compte
    /// les types de caractères présents — minuscule Unicode (\p{Ll}),
    /// majuscule Unicode (\p{Lu}), chiffre Unicode (\p{Nd}), spécial
    /// (tout le reste) — puis longueur en caractères Unicode +
    /// variété ensemble : Fort = 12 caractères ou plus ET les 4 types ;
    /// Bon = 10 ou plus ET au moins 3 types, ou 12 ou plus ET au
    /// moins 2 types (la longueur compense la variété) ; Moyen = 8
    /// ou plus ET au moins 2 types ; Faible = tout le reste (dont vide).
    /// </summary>
    public static readonly DependencyProperty ShowPasswordStrengthProperty =
        DependencyProperty.Register(
            nameof(ShowPasswordStrength),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false, OnShowPasswordStrengthChanged));

    /// <summary>Affiche l'indicateur de force sous le champ (4 segments).</summary>
    [Category("Comportement")]
    [Description("Affiche l'indicateur de force sous le champ (4 segments).")]
    public bool ShowPasswordStrength
    {
        get => (bool)GetValue(ShowPasswordStrengthProperty);
        set => SetValue(ShowPasswordStrengthProperty, value);
    }

    private static void OnShowPasswordStrengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c) c.RefreshStrength();
    }

    // Force actuelle du mot de passe, en lecture seule (le contrôle
    // la calcule). À lire en code pour vérifier une norme, ex. :
    //   if (motDePasse.Strength >= PasswordStrength.Good) { ... }
    // (Weak &lt; Fair &lt; Good &lt; Strong, donc &gt;= marche.)
    // Elle est recalculée à chaque frappe, MÊME si la barre n'est pas
    // affichée (ShowPasswordStrength = faux) : on peut la récupérer
    // quand on veut — par exemple avec un bouton « Valider » qui lit
    // Strength et compare à la norme voulue. Elle ne se lie jamais
    // en TwoWay (c'est un résultat calculé, pas une entrée) : on la
    // lit en code, ou on la lie en OneWay.
    private static readonly DependencyPropertyKey StrengthPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Strength),
            typeof(PasswordStrength),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(PasswordStrength.Weak));

    /// <summary>Identifie la propriété de dépendance Strength.</summary>
    public static readonly DependencyProperty StrengthProperty =
        StrengthPropertyKey.DependencyProperty;

    /// <summary>Strength.</summary>
    [Category("Comportement")]
    public PasswordStrength Strength
    {
        get => (PasswordStrength)GetValue(StrengthProperty);
        private set => SetValue(StrengthPropertyKey, value);
    }

    // Force : longueur + variété Unicode, pénalité de patron
    // évident, aucun clair matérialisé (voir ComputeStrength).
    // Mots courants détectés en sous-chaîne normalisée
    // (minuscules, leetspeak basique @/0/1/3/$/! ramené aux
    // lettres) : « Password1! » et « P@ssw0rd! » ne sont pas
    // « Bon » (audit 2027-01-01, F09). Liste volontairement
    // courte et locale — ce n'est pas un dictionnaire, juste
    // les évidences qui trompaient l'indicateur.
    private static readonly string[] MotsCourantsForce =
    {
        "password", "motdepasse", "qwerty", "azerty", "letmein",
        "welcome", "admin", "bonjour", "soleil", "123456", "654321",
    };

    // Calcule la force SANS matérialiser de chaîne (F08) :
    // balayage du SecureString par tampon BSTR effacé, classes
    // Unicode par CharUnicodeInfo (Ll/Lu/Nd, le reste =
    // spécial ; un caractère hors BMP compte pour un scalaire
    // et tombe en spécial, comme un emoji avant). Types
    // cherchés dans les LongueurMaxBalayageForce premiers
    // caractères (plafond documenté v59 lot 2C), longueur
    // comptée jusqu'à 12 scalaires. Pénalité d'un niveau si
    // patron évident dans les 256 premiers caractères : mot
    // courant, caractère dominant (>= moitié, longueur >= 8),
    // séquence monotone de 8 ou plus (lettres/chiffres).
    // Longueur + variété ensemble :
    //   Fort : 12 ou plus ET les 4 types.
    //   Bon : 10 ou plus ET au moins 3 types, ou 12 ou plus
    //         ET au moins 2 types (VAL-22).
    //   Moyen : 8 ou plus ET au moins 2 types.
    //   Faible : tout le reste (dont vide).
    internal static PasswordStrength ComputeStrength(SecureString motDePasse)
    {
        int total = motDePasse.Length;
        if (total == 0) return PasswordStrength.Weak;
        int balaye = Math.Min(total, LongueurMaxBalayageForce);
        IntPtr tampon = Marshal.SecureStringToBSTR(motDePasse);
        try
        {
            bool minuscule = false, majuscule = false, chiffre = false, special = false;
            int longueur = 0;
            // Fenêtre de pénalité : caractères normalisés,
            // tableau effacé après usage (jamais une string).
            int fenetre = Math.Min(total, 256);
            char[] normalise = new char[fenetre];
            try
            {
                for (int i = 0; i < balaye; i++)
                {
                    char c = (char)Marshal.ReadInt16(tampon, i * 2);
                    if (i < fenetre) normalise[i] = NormaliserForce(c);
                    if (char.IsLowSurrogate(c)) continue;
                    if (longueur < 12) longueur++;
                    if (char.IsHighSurrogate(c)) { special = true; continue; }
                    switch (CharUnicodeInfo.GetUnicodeCategory(c))
                    {
                        case UnicodeCategory.LowercaseLetter: minuscule = true; break;
                        case UnicodeCategory.UppercaseLetter: majuscule = true; break;
                        case UnicodeCategory.DecimalDigitNumber: chiffre = true; break;
                        default: special = true; break;
                    }
                }
                int types = (minuscule ? 1 : 0) + (majuscule ? 1 : 0)
                    + (chiffre ? 1 : 0) + (special ? 1 : 0);
                PasswordStrength niveau =
                    longueur >= 12 && types == 4 ? PasswordStrength.Strong
                    : (longueur >= 10 && types >= 3) || (longueur >= 12 && types >= 2) ? PasswordStrength.Good
                    : longueur >= 8 && types >= 2 ? PasswordStrength.Fair
                    : PasswordStrength.Weak;
                // Dominant répété (>= moitié) : plafond Fair
                // direct (CI 442 SEC-49 : aaaaaaaaaa1!A
                // Strong - 1 = Good restait trompeur).
                if (DominantForce(normalise, total)
                    && niveau > PasswordStrength.Fair)
                    niveau = PasswordStrength.Fair;
                else if (niveau > PasswordStrength.Weak && PatronEvidentForce(normalise, total))
                    niveau--;
                return niveau;
            }
            finally
            {
                Array.Clear(normalise, 0, normalise.Length);
            }
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tampon);
        }
    }

    private static char NormaliserForce(char c) => c switch
    {
        '@' => 'a',
        '0' => 'o',
        '1' => 'l',
        '3' => 'e',
        '$' => 's',
        '!' => 'i',
        _ => char.ToLowerInvariant(c),
    };

    // Patron évident sur la fenêtre normalisée : mot courant
    // en sous-chaîne, caractère dominant répété, ou séquence
    // monotone (abc…/cba…/123…/321…) de 8 ou plus. Le total
    // réel borne le verdict dominant (un mot de passe géant
    // dont les 256 premiers caractères sont identiques est
    // dominant dans la fenêtre, ce qui suffit à pénaliser).
    private static bool PatronEvidentForce(char[] normalise, int total)
    {
        int n = normalise.Length;
        foreach (string mot in MotsCourantsForce)
        {
            if (mot.Length > n) continue;
            for (int i = 0; i + mot.Length <= n; i++)
            {
                bool egal = true;
                for (int j = 0; j < mot.Length; j++)
                    if (normalise[i + j] != mot[j]) { egal = false; break; }
                if (egal) return true;
            }
        }
        if (DominantForce(normalise, total)) return true;
        if (total >= 8)
        {
            int montee = 1, descente = 1;
            for (int i = 1; i < n; i++)
            {
                int ecart = normalise[i] - normalise[i - 1];
                montee = ecart == 1 ? montee + 1 : 1;
                descente = ecart == -1 ? descente + 1 : 1;
                if (montee >= 8 || descente >= 8) return true;
            }
        }
        return false;
    }

    private static bool DominantForce(char[] normalise, int total)
    {
        int n = normalise.Length;
        if (total < 8) return false;
        for (int i = 0; i < n; i++)
        {
            bool dejaVu = false;
            for (int j = 0; j < i; j++)
                if (normalise[j] == normalise[i]) { dejaVu = true; break; }
            if (dejaVu) continue;
            int compte = 0;
            for (int j = i; j < n; j++)
                if (normalise[j] == normalise[i]) compte++;
            if (compte * 2 >= n) return true;
        }
        return false;
    }

    // Plafond de l'œil : l'image de l'œil ne doit jamais forcer
    // le champ à grandir. Sa hauteur est plafonnée à la hauteur
    // du champ moins ce qui l'entoure : bordure (haut + bas) +
    // Padding vertical + ses propres marges verticales (1 + 3) +
    // la barre de force (12 px) quand elle est affichée sous le
    // champ (rapport v0.1.87 : elle s'ajoute à la hauteur
    // totale, le champ garde sa taille normale). Ex. :
    // champ de 42 px, EyeWidth = 60 → œil plafonné à 32 px (au
    // lieu de 34 px, qui faisait passer le champ à ~52 px) ;
    // champ de 32 px → 22 px. Sans ce plafond, la ligne du champ
    // (Auto) grandissait avec l'image : œil intégré 200x143, œil
    // carré 64x64, même cause. La réserve est calculée sur les
    // valeurs RÉELLES (BorderThickness et Padding peuvent être
    // changés en XAML), pas sur des constantes. Appelé au
    // chargement, à chaque redimensionnement (SizeChanged) et
    // quand la barre de force apparaît / disparaît.
    private void RefreshEyeMaxHeight()
    {
        if (_eyeImage == null) return;
        double hauteur = ActualHeight > 0 ? ActualHeight : MinHeight;
        double reserve = BorderThickness.Top + BorderThickness.Bottom
            + Padding.Top + Padding.Bottom + 4.0;
        // ActualHeight = champ + espaces Expander (force +
        // validation) : les retirer pour plafonner l'œil
        // sur la seule hauteur du champ.
        reserve += ValidationHelper.EspaceSupplementaire(this);
        _eyeImage.MaxHeight = Math.Max(0, hauteur - reserve);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshEyeMaxHeight();
    }

    // Met à jour la force lue en code + les 4 segments visuels.
    // Vide = 0 segment rempli ; sinon 1 à 4 selon le niveau, tous de
    // la couleur du niveau (rouge / orange / jaune-vert / vert).
    private void RefreshStrength()
    {
        // Espace Expander force (Samuel 2026-12-18) : true =
        // ouvert, 12 px alloués en dessous (barre 6 + marge
        // 6), taille du champ jamais touchée ; false =
        // fermé, aucun espace. Posé avant le garde template
        // pour que Height suive même sans partie.
        ValidationHelper.PoserEspaceForce(this, ShowPasswordStrength ? 12.0 : 0);
        Strength = ComputeStrength(_motDePasseSecurise);
        // Vide n'est jamais « assez fort », même avec
        // MinimumStrength=Weak (F09 : champ vide accepté par
        // un gate IsStrongEnough sans contrôle de présence).
        IsStrongEnough = LongueurMotDePasse > 0 && Strength >= MinimumStrength;
        if (_strengthBar == null) return;
        _strengthBar.Visibility = ShowPasswordStrength
            ? Visibility.Visible : Visibility.Collapsed;
        // La barre de force change la hauteur du contrôle : l'œil
        // doit être re-plafonné (voir RefreshEyeMaxHeight, P7).
        RefreshEyeMaxHeight();
        if (!ShowPasswordStrength) return;
        bool vide = LongueurMotDePasse == 0;
        int remplis = vide ? 0 : (int)Strength + 1;
        Brush couleurNiveau = Strength switch
        {
            PasswordStrength.Weak => PinceauHelper.Gele(Color.FromRgb(0xE5, 0x39, 0x35)),
            PasswordStrength.Fair => PinceauHelper.Gele(Color.FromRgb(0xFB, 0x8C, 0x00)),
            PasswordStrength.Good => PinceauHelper.Gele(Color.FromRgb(0x9E, 0x9D, 0x24)),
            _ => PinceauHelper.Gele(Color.FromRgb(0x43, 0xA0, 0x47)),
        };
        Brush gris = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));
        for (int i = 0; i < 4; i++)
        {
            if (_segments[i] != null)
                _segments[i]!.Background = i < remplis ? couleurNiveau : gris;
        }
    }

    // Niveau de force exigé : IsStrongEnough est vrai
    // quand le champ est non vide ET Strength atteint ce
    // niveau. Weak par défaut : rien n'est exigé au-delà de
    // la présence — poser un vrai minimum pour gater.
    // (Weak < Fair < Good < Strong, donc >= marche.)
    /// <summary>Identifie la propriété de dépendance MinimumStrength.</summary>
    public static readonly DependencyProperty MinimumStrengthProperty =
        DependencyProperty.Register(
            nameof(MinimumStrength),
            typeof(PasswordStrength),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(PasswordStrength.Weak, OnMinimumStrengthChanged),
            value => value is PasswordStrength niveau && Compat.EnumDefini(niveau));

    /// <summary>MinimumStrength.</summary>
    [Category("Comportement")]
    public PasswordStrength MinimumStrength
    {
        get => (PasswordStrength)GetValue(MinimumStrengthProperty);
        set => SetValue(MinimumStrengthProperty, value);
    }

    private static void OnMinimumStrengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c) c.RefreshStrength();
    }

    // Vrai quand la force atteint le niveau exigé (MinimumStrength).
    // Lecture seule : recalculé à chaque frappe, MÊME si la barre
    // n'est pas affichée — on peut le lire en code quand on veut.
    private static readonly DependencyPropertyKey IsStrongEnoughPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsStrongEnough),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(false));

    /// <summary>Identifie la propriété de dépendance IsStrongEnough.</summary>
    public static readonly DependencyProperty IsStrongEnoughProperty =
        IsStrongEnoughPropertyKey.DependencyProperty;

    /// <summary>IsStrongEnough.</summary>
    [Category("Comportement")]
    public bool IsStrongEnough
    {
        get => (bool)GetValue(IsStrongEnoughProperty);
        private set => SetValue(IsStrongEnoughPropertyKey, value);
    }

    /// <summary>
    /// Regex personnalisé : ta propre règle, vérifiée
    /// INDÉPENDAMMENT de la force (Strength / MinimumStrength).
    /// Le pattern est entouré de ^(?:...)$ en interne : il doit matcher
    /// le mot de passe EN ENTIER, pas juste un bout (comme InputMask
    /// sur TextBoxCustom). null ou vide (défaut) = pas de règle custom,
    /// IsValid reste vrai. Un mot de passe vide est toujours valide :
    /// IsValid signifie « format correct ou vide », pas « champ
    /// requis rempli » — une app qui exige un mot de passe doit
    /// vérifier la présence séparément. La saisie n'est jamais
    /// bloquée. Plafonds de sécurité : un pattern de
    /// plus de 4096 caractères est invalide sans compilation
    /// (IsRegexValid faux, RegexError explique), un mot de passe
    /// de plus de 1 000 000 de caractères est invalide sans
    /// lancer le regex, et une pose de plus de 65 536 caractères
    /// (plafond SecureString : le stockage est tronqué là où le
    /// PasswordBox natif lèverait) est invalide sans lancer le
    /// regex sur le préfixe tronqué (SEC-36).
    /// </summary>
    public static readonly DependencyProperty CustomRegexProperty =
        DependencyProperty.Register(
            nameof(CustomRegex),
            typeof(string),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null, OnCustomRegexChanged));

    /// <summary>Regex personnalisé : ta propre règle, vérifiée INDÉPENDAMMENT de la force (Strength / MinimumStrength).</summary>
    [Category("Comportement")]
    [Description("Regex personnalisé (nouveau v46) : ta propre règle, vérifiée INDÉPENDAMMENT de la force (Strength / MinimumStrength).")]
    public string? CustomRegex
    {
        get => (string?)GetValue(CustomRegexProperty);
        set => SetValue(CustomRegexProperty, value);
    }

    private static void OnCustomRegexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c)
        {
            c.CompileCustomRegex();
            c.ValidateCustomRegex();
        }
    }

    /// <summary>
    /// Vrai quand le mot de passe matche CustomRegex (ou quand il n'y
    /// a pas de regex custom). Lecture seule : calculé à chaque frappe
    /// et quand CustomRegex change. Faux aussi quand le regex lui-même
    /// est mal formé (voir IsRegexValid / RegexError). Un mot de
    /// passe vide est toujours valide : IsValid signifie « format
    /// correct ou vide », pas « champ requis rempli ».
    /// </summary>
    private static readonly DependencyPropertyKey IsValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsValid),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(true));

    /// <summary>Identifie la propriété de dépendance IsValid.</summary>
    public static readonly DependencyProperty IsValidProperty =
        IsValidPropertyKey.DependencyProperty;

    /// <summary>IsValid.</summary>
    [Category("Comportement")]
    public bool IsValid
    {
        get => (bool)GetValue(IsValidProperty);
        private set => SetValue(IsValidPropertyKey, value);
    }

    // Validateur de regex : vrai quand CustomRegex est un
    // pattern valide (ou quand il n'y en a pas). Faux quand le
    // pattern est mal formé — dans ce cas le contrôle NE
    // L'EXÉCUTE PAS, IsValid devient faux, et RegexError dit
    // pourquoi. Ça te le dit juste en posant le regex, pas
    // besoin d'essayer.
    private static readonly DependencyPropertyKey IsRegexValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsRegexValid),
            typeof(bool),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(true));

    /// <summary>Identifie la propriété de dépendance IsRegexValid.</summary>
    public static readonly DependencyProperty IsRegexValidProperty =
        IsRegexValidPropertyKey.DependencyProperty;

    /// <summary>IsRegexValid.</summary>
    [Category("Comportement")]
    public bool IsRegexValid
    {
        get => (bool)GetValue(IsRegexValidProperty);
        private set => SetValue(IsRegexValidPropertyKey, value);
    }

    // Message d'erreur du regex quand il est mal formé (null quand
    // il est valide). Lecture seule. Ex. : "Quantifier {x,y} following
    // nothing" pour un pattern comme "{3}".
    private static readonly DependencyPropertyKey RegexErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(RegexError),
            typeof(string),
            typeof(PasswordRevealCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance RegexError.</summary>
    public static readonly DependencyProperty RegexErrorProperty =
        RegexErrorPropertyKey.DependencyProperty;

    /// <summary>RegexError.</summary>
    [Category("Comportement")]
    public string? RegexError
    {
        get => (string?)GetValue(RegexErrorProperty);
        private set => SetValue(RegexErrorPropertyKey, value);
    }

    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;

    // Plafonds regex : le timeout de 100 ms borne UN match, pas
    // la compilation d'un pattern géant ni la somme des
    // validations par frappe. LongueurMaxPatternRegex : au-delà,
    // le pattern est invalide sans compilation.
    // LongueurMaxTexteRegex : au-delà, le mot de passe est
    // invalide sans lancer le regex (et le balayage de force de
    // ComputeStrength est borné à la même longueur).
    // RegexCacheMax : nombre de patterns compilés gardés en
    // cache (purge totale au-delà). Mêmes valeurs que
    // TextBoxCustom et PasswordBoxCustom (RA5.8).
    internal const int LongueurMaxPatternRegex = 4096;
    internal const int LongueurMaxTexteRegex = 1000000;

    // Plafond du balayage de force (ComputeStrength) : distinct
    // du plafond regex ci-dessus — le balayage de types reste
    // borné à 100000 caractères (plafond documenté v59 lot 2C,
    // inchangé par l'alignement SEC-15 du plafond regex).
    internal const int LongueurMaxBalayageForce = 100000;
    internal const int RegexCacheMax = 32;

    // Cache de compilation borné (v59, lot 2C) : un Binding qui
    // pousse des patterns en boucle ne recompile plus le même
    // pattern. Les patterns au-delà du plafond n'y entrent jamais
    // (leur clé géante resterait en mémoire). Regex est
    // thread-safe en lecture (IsMatch) ; le verrou ne protège que
    // le dictionnaire.
    private static readonly Dictionary<string, (Regex? Regex, string? Erreur)> CacheRegexCustom = new(StringComparer.Ordinal);
    private static readonly object VerrouCacheRegexCustom = new();

    // Moteur NonBacktracking (décision D15, audit 2e ronde) :
    // RegexOptions.NonBacktracking (.NET 7+) garantit un temps
    // linéaire — un motif catastrophique ((a+)+$...) ne peut
    // plus exploser en backtracking. La librairie cible aussi
    // net6 sans #if : la valeur est résolue par Enum.TryParse
    // sur le nom du membre — sur net6 il n'existe pas, TryParse
    // rend faux et le champ vaut None (moteur classique +
    // timeout de 100 ms, comportement d'avant) ; sur net8/10 il
    // vaut NonBacktracking. Résolu une fois, en champ statique.
    private static readonly RegexOptions OptionsNonBacktracking =
        Enum.TryParse<RegexOptions>("NonBacktracking", out RegexOptions options) ? options : RegexOptions.None;

    // Retourne le Regex compilé (ancré \A(?:...)\z, timeout
    // 100 ms) et son erreur éventuelle pour un pattern. Ne lève
    // jamais : pattern mal formé ou trop long = Regex null et
    // Erreur remplie. Même ancrage strict et même timeout qu'avant
    // (v57, C9/C2) : le $ de .NET matcherait avant un \n final,
    // \z exige la vraie fin ; un regex catastrophique
    // ((x+x+)+y...) ne gèle plus le thread UI (au timeout,
    // ValidateCustomRegex traite le mot de passe comme invalide).
    // Moteur (décision D15, audit 2e ronde) : NonBacktracking
    // d'abord quand le runtime le fournit (net8/10) et que le
    // motif le permet — temps linéaire garanti, avec un
    // timeout généreux de 2 s sur ce chemin : mesuré le 2026-12-05, un match
    // NonBacktracking à froid sur 100 000 caractères prend
    // ~300 ms (2 ms à chaud) ; le timeout de 100 ms calibré
    // pour le moteur classique rendait donc invalides des
    // textes légitimes (plafond documenté 1M). La garantie
    // linéaire fait le travail anti-ReDoS ; les 2 s restent
    // un filet contre un DFA pathologique. Repli
    // moteur classique sinon (net6, motif incompatible) :
    // timeout de 100 ms conservé, inchangé.
    // Profondeur d'imbrication des groupes (audit 2026-12-05) :
    // l'analyseur de Regex est récursif ; un pattern de 4096
    // parenthèses ouvrantes peut partir en
    // StackOverflowException à la compilation, non rattrapable.
    // Au-delà de 100 niveaux, le pattern est invalide sans
    // compilation. Comptage prudent : échappements et classes
    // de caractères respectés.
    private static bool ProfondeurRegexExcessive(string pattern)
    {
        int profondeur = 0;
        bool dansClasse = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\') { i++; continue; }
            if (dansClasse)
            {
                if (c == ']') dansClasse = false;
                continue;
            }
            if (c == '[') dansClasse = true;
            else if (c == '(')
            {
                profondeur++;
                if (profondeur > 100) return true;
            }
            else if (c == ')' && profondeur > 0) profondeur--;
        }
        return false;
    }

    private static (Regex? Regex, string? Erreur) ObtenirRegexCustom(string pattern)
    {
        if (pattern.Length > LongueurMaxPatternRegex)
            return (null, "Pattern trop long (maximum 4096 caractères).");
        if (ProfondeurRegexExcessive(pattern))
            return (null, "Pattern trop imbriqué (maximum 100 niveaux de groupes).");
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.TryGetValue(pattern, out (Regex? Regex, string? Erreur) enCache))
                return enCache;
        }
        (Regex? Regex, string? Erreur) entree;
        string motifAncre = "\\A(?:" + pattern + ")\\z";
        try
        {
            // NonBacktracking actif : pas de timeout — sa garantie de
            // temps linéaire remplace le timeout (mesuré 2026-12-05 :
            // 100k caractères = 300 ms à froid, 94 ms à chaud ; le
            // timeout de 100 ms calibré pour le moteur classique
            // rendait invalides des textes légitimes de 100k/1M).
            // Sur net6 (OptionsNonBacktracking == None) : moteur
            // classique, timeout de 100 ms conservé.
            entree = (new Regex(motifAncre, OptionsNonBacktracking, OptionsNonBacktracking != RegexOptions.None ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(100)), null);
        }
        catch (Exception ex) when (ex is NotSupportedException
                                    || (ex is ArgumentException && OptionsNonBacktracking != RegexOptions.None))
        {
            // Motif incompatible avec NonBacktracking
            // (backreference, lookaround, groupe atomique... :
            // NotSupportedException à la construction) ou refusé
            // par son analyse : repli sur le moteur classique,
            // même ancrage et même timeout de 100 ms — la
            // validation reste correcte, bornée par le timeout.
            // Si le motif est vraiment mal formé, la construction
            // classique lève à son tour : son message est
            // l'erreur rapportée (pas celui de NonBacktracking).
            try
            {
                entree = (new Regex(motifAncre, RegexOptions.None, TimeSpan.FromMilliseconds(100)), null);
            }
            catch (ArgumentException exClassique)
            {
                entree = (null, exClassique.Message);
            }
        }
        catch (ArgumentException ex)
        {
            entree = (null, ex.Message);
        }
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.Count >= RegexCacheMax && !CacheRegexCustom.ContainsKey(pattern))
                CacheRegexCustom.Clear();
            CacheRegexCustom[pattern] = entree;
        }
        return entree;
    }

    // Compile le regex custom une fois (au lieu de le recompiler à
    // chaque frappe). Un pattern mal formé ou trop long ne plante
    // pas : _customRegexInvalid est vrai, le message est gardé
    // dans _customRegexError, et ValidateCustomRegex met IsValid à
    // faux avec IsRegexValid à faux — le regex n'est jamais
    // exécuté.
    private void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        (_customRegex, _customRegexError) = ObtenirRegexCustom(CustomRegex);
        _customRegexInvalid = _customRegex == null;
    }

    // Recalcule IsValid + IsRegexValid + RegexError. Appelé à chaque
    // changement de mot de passe et quand CustomRegex change.
    // Règles : regex mal formé = IsValid faux, IsRegexValid faux,
    // RegexError = message ; pas de regex = valide ; mot de passe
    // vide = valide ; sinon IsValid = le mot de passe matche le regex.
    private void ValidateCustomRegex()
    {
        if (_customRegexInvalid)
        {
            IsValid = false;
            IsRegexValid = false;
            RegexError = _customRegexError;
        }
        else if (_customRegex == null)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasse == 0)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMaxTexteRegex)
        {
            // Mot de passe géant (v59, lot 2C) : invalide sans
            // lancer le regex (agrégat par frappe sur le thread
            // UI). Le pattern reste valide : même verdict qu'un
            // non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMotDePasse)
        {
            // Pose tronquée au plafond SecureString (audit
            // 2026-12-05) : la longueur brute dépasse le stocké,
            // le regex ne peut pas juger la vraie valeur — le
            // lancer sur le préfixe tronqué rendait un verdict
            // faux (valide si le préfixe matche). Invalide sans
            // lancer le regex, comme un non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else
        {
            // Timeout regex (v57, C2) : un regex catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le mot
            // de passe est alors invalide, sans gel ni crash. Le regex
            // reste « valide » (IsRegexValid vrai) : il est bien formé,
            // il n'a juste pas fini à temps.
            bool matches;
            try
            {
                matches = _customRegex.IsMatch(ExtraireMotDePasseTransitoire());
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                IsValid = true;
                IsRegexValid = true;
                RegexError = null;
            }
            else
            {
                IsValid = false;
                IsRegexValid = true;
                RegexError = null;
            }
        }
    
        // IsValid est le verdict seul (rapport Samuel
        // v0.1.87) : il ne pilote ni ValidationState, ni
        // message, ni espace réservé, ni bordure. L'app lit
        // IsValid et pose elle-même ValidationState /
        // ValidationMessage si elle veut un affichage.
}

    private static void OnIsPasswordRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c)
        {
            // Le champ qui a le focus va être replié par le
            // trigger : sans transfert, le focus clavier se perd
            // (bascule en code, masquage automatique, survol qui
            // entre/sort pendant la frappe — audit 2026-12-05).
            bool avaitFocus = c.IsKeyboardFocusWithin;
            c.SyncPasswordToBoxes();
            c.RefreshEyeImage();
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<bool>(
                    (bool)e.OldValue, (bool)e.NewValue, IsPasswordRevealedChangedEvent));
            }
            c.LeverChangementBasculeUIA((bool)e.OldValue, (bool)e.NewValue);
            if (avaitFocus)
            {
                // Différé : le trigger de visibilité s'applique
                // après ce callback ; Focus() sur un champ encore
                // replié échouerait.
                c.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
                    () => c.FocusVisibleBox());
            }
        }
    }

    // Accessibilité (UIA) : le motif Toggle du peer suit
    // IsPasswordRevealed ; signaler le changement aux clients.
    // FromElement ; la bascule change aussi la disponibilité du
    // motif Text (délégué au champ masqué seulement) — invalider
    // le peer pour que les clients re-demandent les motifs.
    private void LeverChangementBasculeUIA(bool ancienneValeur, bool nouvelleValeur)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is AutomationPeer peer)
        {
            peer.InvalidatePeer();
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                TogglePatternIdentifiers.ToggleStateProperty,
                ancienneValeur ? ToggleState.On : ToggleState.Off,
                nouvelleValeur ? ToggleState.On : ToggleState.Off);
        }
    }

    private static void OnEyeImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c)
        {
            c.RefreshEyeImage();
        }
    }

    private static void OnEyeColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c)
        {
            c.RefreshEyeImage();
        }
    }


    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c)
        {
            c.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom c)
        {
            c.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(c, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Synchronisation

    // Longueur du mot de passe sans le matérialiser.
    private int LongueurMotDePasse => _motDePasseSecurise.Length;

    // Longueur de la dernière pose par la propriété Password
    // (avant troncature à 65536), -1 si le contenu vient de la
    // frappe. Sert uniquement à la borne de validation regex.
    private int _longueurPoseeBrute = -1;

    private int LongueurMotDePasseValidation =>
        _longueurPoseeBrute > _motDePasseSecurise.Length
            ? _longueurPoseeBrute
            : _motDePasseSecurise.Length;

    private string ExtraireMotDePasseTransitoire() =>
        SecurePasswordHelper.ExtrairePrefixe(_motDePasseSecurise, int.MaxValue);

    // Pose centrale : remplace le SecureString si la valeur
    // change vraiment (même valeur = aucun événement, comme
    // l'ancien callback DP), synchronise les champs, rafraîchit
    // force, validation et watermark, puis lève PasswordChanged
    // (sauf SilentUpdate, comme avant). nouveau est consommé :
    // disposé si inchangé, adopté sinon.
    private void PoserMotDePasse(SecureString nouveau)
    {
        if (SecurePasswordHelper.SecureStringsEgaux(_motDePasseSecurise, nouveau))
        {
            nouveau.Dispose();
            SyncPasswordToBoxes();
            RefreshWatermark();
            // Même stockage tronqué mais longueur brute différente
            // (deux poses > 65536) : la validation doit suivre.
            ValidateCustomRegex();
            return;
        }
        _motDePasseSecurise.Dispose();
        _motDePasseSecurise = nouveau;
        SyncPasswordToBoxes();
        RefreshStrength();
        ValidateCustomRegex();
        RefreshWatermark();
        if (!SilentUpdate.IsSilent) RaiseEvent(new RoutedEventArgs(PasswordChangedEvent, this));
        // Accessibilité (UIA) : signaler le changement sans jamais
        // exposer le mot de passe (ancienne/nouvelle = vide).
        LeverChangementValeurUIA(string.Empty, string.Empty);
    }

    // Le texte d'aide n'apparaît que champ vide. Piloté en code
    // : l'ancien trigger lisait la DP Password, qui n'existe
    // plus — la longueur du SecureString suffit, sans
    // matérialiser le mot de passe.
    private void RefreshWatermark()
    {
        if (_watermark != null)
            _watermark.Visibility = LongueurMotDePasse == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// Copie le mot de passe dans le champ interne VISIBLE
    /// seulement (si différent) et vide le champ caché.
    /// Appelé quand Password change en code, quand le mode
    /// bascule et au chargement du template. Comparaisons en
    /// SecureString / texte déjà présent : aucune chaîne si
    /// déjà à jour (frappe comprise).
    /// </summary>
    private void SyncPasswordToBoxes()
    {
        // Réentrance (F10) : demande pendant une passe =
        // file, rejouée sur l'état courant après la passe.
        if (_isSyncing)
        {
            _syncEnAttente = true;
            return;
        }
        _isSyncing = true;
        try
        {
            do
            {
                _syncEnAttente = false;
                SyncPasswordToBoxesUneFois();
            }
            while (_syncEnAttente);
        }
        finally
        {
            _isSyncing = false;
            _syncEnAttente = false;
            // Exception de handler pendant la pose : le champ
            // CACHÉ ne doit jamais retenir le secret (F10).
            // Le champ visible, lui, suit l'état courant au
            // prochain sync ; ici on ne masque pas l'erreur.
            try
            {
                if (IsPasswordRevealed) ViderMasqueInterne();
                else ViderTexteInterne();
            }
            catch { /* nettoyage best-effort, erreur d'origine prioritaire */ }
        }
    }

    // Un seul champ porte le secret (F08) : révélé, le
    // PasswordBox interne est vidé et seul le champ clair
    // reçoit le texte ; masqué, le champ clair est vidé
    // D'ABORD (avant toute pose pouvant lever) et seul le
    // PasswordBox reçoit la valeur. La frappe dans le champ
    // visible ne crée donc aucune chaîne de synchronisation :
    // le champ visible est déjà à jour, le caché déjà vide.
    private void SyncPasswordToBoxesUneFois()
    {
        if (IsPasswordRevealed)
        {
            NeutraliserBindingsTemplate();
            ViderMasqueInterne();
            if (_txtBox != null)
            {
                if (LongueurMotDePasse == 0)
                {
                    // Clear en mode révélé (SEC-30) : vider +
                    // purger l'annulation.
                    ViderTexteInterne();
                }
                else
                {
                    string transitoire = ExtraireMotDePasseTransitoire();
                    if (_txtBox.Text != transitoire) PoserTexteInterne(transitoire);
                }
            }
            // Re-balayage après pose (CI 448 SEC-47) : un
            // miroir dont le binding a été ré-attaché par le
            // template entre le balayage et la pose reçoit
            // le clair puis est coupé et vidé ici, avant
            // tout rendu.
            NeutraliserBindingsTemplate();
        }
        else
        {
            ViderTexteInterne();
            if (_pwdBox != null)
            {
                using SecureString copieInterne = _pwdBox.SecurePassword;
                if (!SecurePasswordHelper.SecureStringsEgaux(copieInterne, _motDePasseSecurise))
                    PoserMotDePasseInterne(ExtraireMotDePasseTransitoire());
            }
        }
    }

    // Vide le PasswordBox interne sans matérialiser sa
    // valeur (longueur SecureString seulement).
    private void ViderMasqueInterne()
    {
        if (_pwdBox == null) return;
        using SecureString copie = _pwdBox.SecurePassword;
        if (copie.Length > 0) _pwdBox.Password = string.Empty;
    }

    // Vide le champ clair et son historique d'annulation.
    // Appelé sous la garde _isSyncing par
    // SyncPasswordToBoxes : le TextChanged levé est absorbé.
    private void ViderTexteInterne()
    {
        if (_txtBox == null) return;
        if (_txtBox.Text.Length > 0)
        {
            _txtBox.Text = string.Empty;
            PurgerAnnulation();
        }
        else if (_txtBox.CanUndo || _txtBox.CanRedo)
        {
            PurgerAnnulation();
        }
        // Sinon : déjà vide et sans historique — ne pas basculer
        // UndoLimit à chaque frappe masquée.
    }

    // Annulation coupée en permanence sur le champ clair
    // (audit 2027-01-01, F04 : parité PasswordBox natif, qui
    // n'a pas d'undo — Ctrl+Z ne ressuscite plus un ancien
    // mot de passe pendant la révélation). UndoLimit reste
    // à 0, jamais restauré ; IsUndoEnabled faux en plus.
    private void PurgerAnnulation()
    {
        if (_txtBox == null) return;
        _txtBox.IsUndoEnabled = false;
        _txtBox.UndoLimit = 0;
    }

    // Pose la valeur complète dans le PasswordBox interne. Le
    // natif ne tronque pas une pose programmatique, mais si un
    // champ interne le faisait (MaxLength), le SecureString et
    // le champ divergeraient en silence : on repose alors la
    // valeur avec MaxLength temporairement à 0 (SetCurrentValue
    // : la liaison MaxLength du template survit), puis on remet
    // la limite. Résultat garanti : champ interne == mot de
    // passe.
    private void PoserMotDePasseInterne(string pwd)
    {
        if (_pwdBox == null) return;
        _pwdBox.Password = pwd;
        // Comparaison en SecureString (F08) : relire
        // _pwdBox.Password matérialisait une seconde copie
        // claire à chaque pose.
        using (SecureString copie = _pwdBox.SecurePassword)
        {
            if (SecurePasswordHelper.SecureStringsEgaux(copie, _motDePasseSecurise)) return;
        }
        _pwdBox.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty, 0);
        try
        {
            _pwdBox.Password = pwd;
        }
        finally
        {
            // Repose plafonnée : voir PoserTexteInterne.
            _pwdBox.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty, MaxLengthCapConverter.Cap(MaxLength));
        }
    }

    // Même garantie côté TextBox (mode révélé) : voir
    // PoserMotDePasseInterne.
    private void PoserTexteInterne(string texte)
    {
        if (_txtBox == null) return;
        _txtBox.Text = texte;
        if (_txtBox.Text != texte)
        {
            _txtBox.SetCurrentValue(Controls.TextBox.MaxLengthProperty, 0);
            try
            {
                _txtBox.Text = texte;
            }
            finally
            {
                // Repose plafonnée : le Binding du template plafonne à 65
                // 536 (MaxLengthCapConverter) ; reposer la valeur brute (0 =
                // illimité) perdrait le plafond.
                _txtBox.SetCurrentValue(Controls.TextBox.MaxLengthProperty, MaxLengthCapConverter.Cap(MaxLength));
            }
        }
        // Annulation coupée en permanence (F04) : la pose ne
        // crée aucune unité récupérable, frappe comprise.
        PurgerAnnulation();
    }

    private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isSyncing || _pwdBox == null) return;
        // Adoption via SecurePassword (copie du champ interne) :
        // la frappe masquée ne crée aucune chaîne côté librairie.
        _longueurPoseeBrute = -1; // frappe : le stocké redevient la vérité
        PoserMotDePasse(_pwdBox.SecurePassword);
    }

    private void TxtBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSyncing || _txtBox == null) return;
        // Frappe en mode révélé : TextBox.Text est déjà la chaîne
        // transitoire du mode visible (voir Password). Défense en
        // profondeur : le plafond 65 536 du champ ne vit que dans le
        // binding Cap du template livré — un template consommateur
        // sans ce binding laisserait coller > 65 536 caractères,
        // stockés tronqués avec brute=-1 (validation jugée sur le
        // préfixe, faux-valide possible). La longueur brute du champ
        // est retenue quand elle dépasse le plafond.
        string texte = _txtBox.Text;
        _longueurPoseeBrute = texte.Length > SecurePasswordHelper.LongueurMaxSecureString
            ? texte.Length
            : -1; // frappe : le stocké redevient la vérité
        PoserMotDePasse(SecurePasswordHelper.CreerSecureString(texte));
    }

    /// <summary>
    /// Choisit l'image de l'œil : l'image brute (pas de couleur) ou
    /// l'image recolorée (EyeColor, ou EyeHoverColor quand la souris
    /// survole l'œil). L'œil est TOUJOURS rendu par le même élément
    /// (eyeImage) : teinté ou non, il a exactement la même taille
    /// et la même position (l'ancien masque sur un Border donnait un
    /// œil plus petit et décalé). Appelé au chargement, quand l'œil
    /// ou sa couleur change, quand le mode bascule et au survol.
    /// </summary>
    private void RefreshEyeImage()
    {
        if (_eyeImage == null) return;

        // Rapport v0.1.87 (Samuel) : « Déplace l'œil ouvert
        // de 1px vers la droite, pas le fermer ». Marge
        // gauche +1 / droite -1 dans l'état révélé
        // seulement : la boîte garde la même largeur
        // (total horizontal inchangé), l'image centrée
        // se déplace d'exactement 1 px à droite, sans
        // changer de taille ; l'œil fermé ne bouge pas.
        _eyeImage.Margin = IsPasswordRevealed
            ? new Thickness(5, 1, 3, 3)
            : new Thickness(4, 1, 4, 3);

        ImageSource current = IsPasswordRevealed ? RevealImage : HideImage;
        if (current == null)
        {
            _eyeImage.Source = null;
            return;
        }

        // Couleur effective : le survol gagne sur la couleur de
        // base, mais seulement en couleur unie — un EyeHoverColor
        // non uni (dégradé) ne doit pas faire perdre la teinte de
        // base au survol.
        SolidColorBrush? solid = (_isEyeHovered ? EyeHoverColor as SolidColorBrush : null)
            ?? EyeColor as SolidColorBrush;

        _eyeImage.Source = solid != null
            ? TintedEyeImage(current, solid.Color)
            : current;
    }

    /// <summary>
    /// Recolore une image d'œil (noire sur transparent) avec une
    /// couleur unie : chaque pixel opaque prend la couleur, l'alpha
    /// (donc la forme et les bords adoucis) est gardé tel quel.
    /// L'image retournée a exactement la même taille que l'originale.
    /// Délégué à IconTintHelper : garde de
    /// dimensions, arithmétique sûre, échec = source non teintée,
    /// cache borné. Mêmes pixels que l'ancienne copie locale pour
    /// les images normales.
    /// </summary>
    private static ImageSource TintedEyeImage(ImageSource source, Media.Color color) =>
        IconTintHelper.Teinter(source, color);

    /// <summary>
    /// Donne le focus au champ actuellement visible (le TextBox si
    /// révélé, sinon le PasswordBox). Ne fait rien si le champ
    /// visé a déjà le focus.
    /// </summary>
    // Champ visible pour le peer UIA (SetFocus, audit UIA
    // 2026-12-05 équipe D) : même cible que FocusVisibleBox.
    internal FrameworkElement? ChampVisibleUIA =>
        IsPasswordRevealed ? (FrameworkElement?)_txtBox : _pwdBox;

    private void FocusVisibleBox()
    {
        UIElement? target = IsPasswordRevealed
            ? (UIElement?)_txtBox
            : (UIElement?)_pwdBox;

        if (target != null && !target.IsKeyboardFocused)
        {
            target.Focus();
        }
    }

    #endregion

    #region Template et focus

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new PasswordRevealCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour
    // les clients d'accessibilité, seulement si un client
    // écoute. FromElement.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA, audit 2026-12-05) : après
    // (ré)application du template, re-lier les peers des
    // champs internes (EventsSource) et invalider le peer
    // du composite (fournisseurs délégués périmés).
    private void RelierPeersInternesUIA()
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is PasswordRevealCustomAutomationPeer peer)
        {
            peer.RelierChampsInternes();
            peer.InvalidatePeer();
        }
    }

    // Champs internes pour la délégation UIA du peer : le
    // champ masqué porte le motif Text (jamais le clair),
    // le champ visible porte Scroll.
    internal Controls.PasswordBox? ChampMasqueUIA => _pwdBox;

    // ---- Durcissement du champ clair (audit 2027-01-01,
    // F01/F04/F07/F14) : posé en CODE à chaque application de
    // template, donc un template consommateur ne peut pas
    // rouvrir copie/coupe/glisser/annulation ni exfiltrer le
    // clair par Binding sur la partie. Le code déjà dans le
    // processus avec une référence au champ n'est pas une
    // frontière (il peut lire Password) ; le XAML/template
    // sans code, si.
    private void DurcirChampClair()
    {
        if (_txtBox == null) return;
        // Exfiltration par Binding de la partie (F07) :
        // Text="{Binding Evil, Mode=TwoWay}" recevait le clair
        // à la révélation. Retiré avant toute pose.
        BindingOperations.ClearBinding(_txtBox, Controls.TextBox.TextProperty);
        BindingOperations.ClearBinding(_txtBox, Controls.TextBox.MaxLengthProperty);
        BindingOperations.ClearBinding(_txtBox, FrameworkElement.ContextMenuProperty);
        _txtBox.IsUndoEnabled = false;
        _txtBox.UndoLimit = 0;
        _txtBox.AllowDrop = false;
        SpellCheck.SetIsEnabled(_txtBox, false);
        InputMethod.SetIsInputMethodEnabled(_txtBox, false);
        _txtBox.SetCurrentValue(Controls.TextBox.MaxLengthProperty,
            MaxLengthCapConverter.Cap(MaxLength));
        // Commandes Copy/Cut : bindings consommateurs retirés,
        // les nôtres répondent CanExecute selon l'opt-in.
        for (int i = _txtBox.CommandBindings.Count - 1; i >= 0; i--)
        {
            ICommand commande = _txtBox.CommandBindings[i].Command;
            if (commande == ApplicationCommands.Copy || commande == ApplicationCommands.Cut)
                _txtBox.CommandBindings.RemoveAt(i);
        }
        _txtBox.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy,
            ChampClair_CopieExecutee, ChampClair_CopiePossible));
        _txtBox.CommandBindings.Add(new CommandBinding(ApplicationCommands.Cut,
            ChampClair_CopieExecutee, ChampClair_CopiePossible));
        DataObject.RemoveCopyingHandler(_txtBox, ChampClair_Copying);
        DataObject.AddCopyingHandler(_txtBox, ChampClair_Copying);
        DataObject.RemovePastingHandler(_txtBox, Champ_PastingPlafond);
        DataObject.AddPastingHandler(_txtBox, Champ_PastingPlafond);
        CollageTextePlain.ProtegerDepot(_txtBox);
        _txtBox.ContextMenuOpening -= ChampClair_ContextMenuOpening;
        _txtBox.ContextMenuOpening += ChampClair_ContextMenuOpening;
        _txtBox.PreviewMouseLeftButtonDown -= ChampClair_PreviewMouseLeftButtonDown;
        _txtBox.PreviewMouseLeftButtonDown += ChampClair_PreviewMouseLeftButtonDown;
        _txtBox.PreviewMouseMove -= ChampClair_PreviewMouseMove;
        _txtBox.PreviewMouseMove += ChampClair_PreviewMouseMove;
        _txtBox.PreviewMouseLeftButtonUp -= ChampClair_PreviewMouseLeftButtonUp;
        _txtBox.PreviewMouseLeftButtonUp += ChampClair_PreviewMouseLeftButtonUp;
        _txtBox.RemoveHandler(DragDrop.QueryContinueDragEvent,
            (QueryContinueDragEventHandler)ChampClair_QueryContinueDrag);
        // handledEventsToo : le handler de classe TextBox
        // marque l'événement Handled avant les handlers
        // d'instance ordinaires (CI 448 SEC-41 : Action
        // restait Continue).
        _txtBox.AddHandler(DragDrop.QueryContinueDragEvent,
            (QueryContinueDragEventHandler)ChampClair_QueryContinueDrag, true);
    }

    private void RetirerDurcissementChampClair(Controls.TextBox champ)
    {
        DataObject.RemoveCopyingHandler(champ, ChampClair_Copying);
        DataObject.RemovePastingHandler(champ, Champ_PastingPlafond);
        CollageTextePlain.Retirer(champ);
        champ.ContextMenuOpening -= ChampClair_ContextMenuOpening;
        champ.PreviewMouseLeftButtonDown -= ChampClair_PreviewMouseLeftButtonDown;
        champ.PreviewMouseMove -= ChampClair_PreviewMouseMove;
        champ.PreviewMouseLeftButtonUp -= ChampClair_PreviewMouseLeftButtonUp;
        champ.RemoveHandler(DragDrop.QueryContinueDragEvent,
            (QueryContinueDragEventHandler)ChampClair_QueryContinueDrag);
        _pressionDansSelection = false;
    }

    private void DurcirChampMasque()
    {
        if (_pwdBox == null) return;
        BindingOperations.ClearBinding(_pwdBox, Controls.PasswordBox.MaxLengthProperty);
        _pwdBox.AllowDrop = false;
        _pwdBox.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty,
            MaxLengthCapConverter.Cap(MaxLength));
        DataObject.RemoveCopyingHandler(_pwdBox, ChampMasque_Copying);
        DataObject.AddCopyingHandler(_pwdBox, ChampMasque_Copying);
        DataObject.RemovePastingHandler(_pwdBox, Champ_PastingPlafond);
        DataObject.AddPastingHandler(_pwdBox, Champ_PastingPlafond);
    }

    private void RetirerDurcissementChampMasque(Controls.PasswordBox champ)
    {
        DataObject.RemoveCopyingHandler(champ, ChampMasque_Copying);
        DataObject.RemovePastingHandler(champ, Champ_PastingPlafond);
    }

    private void ChampClair_CopiePossible(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = AllowCopyWhenRevealed;
        e.Handled = true;
    }

    private void ChampClair_CopieExecutee(object sender, ExecutedRoutedEventArgs e)
    {
        // CanExecute faux bloque déjà la commande ; ceinture
        // si elle est exécutée par un chemin qui ne le
        // consulte pas. Opt-in vrai : copie explicite en
        // code (CI 451 SEC-41 : laisser Handled faux ne
        // relançait pas le TextEditor, notre CommandBinding
        // d'instance absorbe la route).
        e.Handled = true;
        if (!AllowCopyWhenRevealed) return;
        if (sender is not Controls.TextBox champ
            || champ.SelectionLength == 0) return;
        try { Clipboard.SetText(champ.SelectedText); }
        catch { return; /* presse-papiers occupé */ }
        if (e.Command == ApplicationCommands.Cut)
            champ.SelectedText = string.Empty;
    }

    // Choke point DataObject : copie, coupe et glisser du
    // TextEditor passent par Copying. Annulé sauf opt-in.
    private void ChampClair_Copying(object sender, DataObjectCopyingEventArgs e)
    {
        if (!AllowCopyWhenRevealed) e.CancelCommand();
    }

    // Le PasswordBox natif refuse déjà copie/coupe ; ceinture
    // pour un template/partie exotique.
    private void ChampMasque_Copying(object sender, DataObjectCopyingEventArgs e)
        => e.CancelCommand();

    // Plafond de collage en code (F14) : le Binding Cap du
    // template livré ne doit pas être la seule garde. Texte
    // absent/illisible ou plus long que le plafond
    // SecureString = collage refusé en entier (pas de
    // rétention claire géante, pas d'unité d'annulation).
    private void Champ_PastingPlafond(object sender, DataObjectPastingEventArgs e)
    {
        if (e.CommandCancelled) return;
        string? texte = null;
        try
        {
            if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
                texte = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            else if (e.DataObject.GetDataPresent(DataFormats.Text))
                texte = e.DataObject.GetData(DataFormats.Text) as string;
        }
        catch
        {
            texte = null;
        }
        if (texte == null || texte.Length > SecurePasswordHelper.LongueurMaxSecureString)
            e.CancelCommand();
    }

    private void ChampClair_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        // Menu natif du TextBox (Copier/Couper…) supprimé
        // sauf opt-in ; Ctrl+V et Ctrl+A restent disponibles.
        if (!AllowCopyWhenRevealed) e.Handled = true;
    }

    private void ChampClair_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _pressionDansSelection = false;
        if (AllowCopyWhenRevealed || _txtBox == null || _txtBox.SelectionLength == 0) return;
        _pointPressionSelection = e.GetPosition(_txtBox);
        int index = _txtBox.GetCharacterIndexFromPoint(_pointPressionSelection, true);
        _pressionDansSelection = index >= _txtBox.SelectionStart
            && index < _txtBox.SelectionStart + _txtBox.SelectionLength;
    }

    private void ChampClair_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_pressionDansSelection || AllowCopyWhenRevealed || _txtBox == null) return;
        if (e.LeftButton != MouseButtonState.Pressed) return;
        Point point = e.GetPosition(_txtBox);
        if (Math.Abs(point.X - _pointPressionSelection.X) >= SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(point.Y - _pointPressionSelection.Y) >= SystemParameters.MinimumVerticalDragDistance)
        {
            // Absorber avant que le TextEditor ne lance
            // DoDragDrop avec le clair. La sélection reste.
            e.Handled = true;
        }
    }

    private void ChampClair_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        => _pressionDansSelection = false;

    private void ChampClair_QueryContinueDrag(object sender, QueryContinueDragEventArgs e)
    {
        if (AllowCopyWhenRevealed) return;
        e.Action = DragAction.Cancel;
        e.Handled = true;
    }

    // Miroirs d'exfiltration dans le template (F07) : un
    // élément lié par ElementName=PART_TxtBox/PART_PwdBox, ou
    // par Path=Password/SecurePassword (RelativeSource
    // ancêtre, TemplatedParent ou DataContext), recevrait le
    // clair sans aucun code. Balayage borné de l'arbre du
    // template AVANT la première pose, bindings suspects
    // retirés et valeurs effacées. Les bindings légitimes
    // du template livré (Watermark, IsPasswordRevealed,
    // relais d'accessibilité posé après) ne matchent pas.
    internal static int DiagnosticNeutralisationVisites { get; private set; }
    internal static int DiagnosticNeutralisationRetraits { get; private set; }
    internal static string DiagnosticNeutralisationDetail { get; private set; } = string.Empty;

    private void NeutraliserBindingsTemplate()
    {
        DependencyProperty[] proprietes =
        {
            Controls.TextBlock.TextProperty,
            Controls.TextBox.TextProperty,
            ContentControl.ContentProperty,
            HeaderedContentControl.HeaderProperty,
            FrameworkElement.TagProperty,
            FrameworkElement.DataContextProperty,
            AutomationProperties.NameProperty,
            AutomationProperties.HelpTextProperty,
            AutomationProperties.ItemStatusProperty,
            ToolTipService.ToolTipProperty,
        };
        var pile = new Stack<(DependencyObject Element, int Profondeur)>();
        pile.Push((this, 0));
        // CI 442 SEC-47 : à OnApplyTemplate, l'arbre visuel
        // du template n'est pas encore matérialisé
        // (GetChildrenCount(this) = 0 avant mesure) : le
        // balayage visuel seul ne visitait que le contrôle
        // et le miroir ElementName recevait le clair. On
        // amorce aussi depuis le parent logique des parties
        // (racine du template) et on parcourt les deux
        // arbres, dédupliqués par référence.
        if ((_txtBox as FrameworkElement)?.Parent is DependencyObject racineClair)
            pile.Push((racineClair, 0));
        if ((_pwdBox as FrameworkElement)?.Parent is DependencyObject racineMasque)
            pile.Push((racineMasque, 0));
        // Pas de montée aux ancêtres : balayer toute la
        // fenêtre à chaque sync coûtait 20 s sur VAL-22
        // (CI 449) et pouvait couper des bindings hors
        // template. Le sous-arbre template suffit, avec
        // re-balayage post-pose.
        var dejaVus = new HashSet<object?>(Compat.ComparateurReference);
        int visites = 0;
        while (pile.Count > 0 && visites < 10000)
        {
            (DependencyObject element, int profondeur) = pile.Pop();
            if (!dejaVus.Add(element)) continue;
            visites++;
            if (!ReferenceEquals(element, this))
            {
                foreach (DependencyProperty propriete in proprietes)
                {
                    BindingExpressionBase? expression;
                    try { expression = BindingOperations.GetBindingExpressionBase(element, propriete); }
                    catch { continue; }
                    if (expression != null && BindingExfiltrant(expression.ParentBindingBase))
                    {
                        // ClearBinding seul ne retire pas un
                        // binding de template (CI 449 SEC-47 :
                        // retraits comptés, expression toujours
                        // présente, clair reçu). Poser la valeur
                        // par défaut en local remplace
                        // l'expression de binding.
                        try
                        {
                            element.SetValue(propriete,
                                propriete.DefaultMetadata.DefaultValue);
                        }
                        catch
                        {
                            BindingOperations.ClearBinding(element, propriete);
                            try { element.ClearValue(propriete); }
                            catch { /* valeur déjà sûre */ }
                        }
                        DiagnosticNeutralisationRetraits++;
                        DiagnosticNeutralisationDetail +=
                            element.GetType().Name + "/" + propriete.Name + ";";
                    }
                }
            }
            if (profondeur >= 64) continue;
            if (element is Visual || element is System.Windows.Media.Media3D.Visual3D)
            {
                int enfants = VisualTreeHelper.GetChildrenCount(element);
                for (int i = enfants - 1; i >= 0; i--)
                    pile.Push((VisualTreeHelper.GetChild(element, i), profondeur + 1));
            }
            if (element is FrameworkContentElement || element is FrameworkElement)
            {
                foreach (object enfant in LogicalTreeHelper.GetChildren(element))
                    if (enfant is DependencyObject d) pile.Push((d, profondeur + 1));
            }
        }
        DiagnosticNeutralisationVisites = visites;
    }

    private bool BindingExfiltrant(BindingBase? liaison)
    {
        switch (liaison)
        {
            case Binding binding:
                if (binding.ElementName == "PART_TxtBox" || binding.ElementName == "PART_PwdBox")
                    return true;
                string? chemin = binding.Path?.Path;
                if (chemin == "Password" || chemin == "SecurePassword"
                    || chemin != null && (chemin.StartsWith("Password.", StringComparison.Ordinal)
                        || chemin.StartsWith("SecurePassword.", StringComparison.Ordinal)))
                    return true;
                if (binding.Source != null
                    && (ReferenceEquals(binding.Source, _txtBox)
                        || ReferenceEquals(binding.Source, _pwdBox)
                        || ReferenceEquals(binding.Source, this)))
                    return true;
                return false;
            case MultiBinding multi:
                foreach (BindingBase enfant in multi.Bindings)
                    if (BindingExfiltrant(enfant)) return true;
                return false;
            case PriorityBinding priorite:
                foreach (BindingBase enfant in priorite.Bindings)
                    if (BindingExfiltrant(enfant)) return true;
                return false;
            default:
                return false;
        }
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_pwdBox != null)
        {
            _pwdBox.PasswordChanged -= PwdBox_PasswordChanged;
            RetirerDurcissementChampMasque(_pwdBox);
        }
        if (_txtBox != null)
        {
            _txtBox.TextChanged -= TxtBox_TextChanged;
            RetirerDurcissementChampClair(_txtBox);
        }
        // Les anciens champs partent avec l'ancien arbre : leur
        // contenu est vidé avant détachement.
        if (_txtBox != null) ViderTexteInterne();
        if (_pwdBox != null) _pwdBox.Password = string.Empty;
        if (_revealButton != null)
        {
            _revealButton.Click -= RevealButton_Click;
            _revealButton.MouseEnter -= RevealButton_MouseEnter;
            _revealButton.MouseLeave -= RevealButton_MouseLeave;
        }
        MouseEnter -= Control_MouseEnter;
        MouseLeave -= Control_MouseLeave;

        _pwdBox = GetTemplateChild("PART_PwdBox") as Controls.PasswordBox;
        _txtBox = GetTemplateChild("PART_TxtBox") as Controls.TextBox;
        _revealButton = GetTemplateChild("PART_RevealButton") as ToggleButton;
        _eyeImage = GetTemplateChild("PART_EyeImage") as Image;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _strengthBar = GetTemplateChild("PART_StrengthBar") as Controls.Grid;
        for (int i = 0; i < 4; i++)
            _segments[i] = GetTemplateChild("PART_Segment" + i) as Border;

        // Durcissement AVANT toute pose de valeur : bindings
        // de partie et miroirs neutralisés, copie/undo coupés,
        // plafonds posés en code (F01/F04/F07/F14).
        DurcirChampMasque();
        DurcirChampClair();
        NeutraliserBindingsTemplate();
        if (_pwdBox != null) _pwdBox.PasswordChanged += PwdBox_PasswordChanged;
        if (_txtBox != null) _txtBox.TextChanged += TxtBox_TextChanged;
        // Accessibilité : le focus clavier vit sur le champ interne
        // visible, donc le lecteur d'écran annonce SON peer — sans
        // relais, le nom posé sur le wrapper
        // (AutomationProperties.Name / LabeledBy) n'était jamais
        // annoncé. Relayé aux deux champs.
        RelayerAccessibilite(_pwdBox);
        RelayerAccessibilite(_txtBox);
        if (_revealButton != null)
        {
            _revealButton.Click += RevealButton_Click;
            _revealButton.MouseEnter += RevealButton_MouseEnter;
            _revealButton.MouseLeave += RevealButton_MouseLeave;
        }
        // Survol du champ (RevealOnHover) : branché une fois ici, le
        // gardien dans le gestionnaire ignore tout si c'est faux.
        MouseEnter += Control_MouseEnter;
        MouseLeave += Control_MouseLeave;

        // État initial : les triggers du template gèrent la visibilité
        // des champs, mais la VALEUR (Password) et l'image de l'œil
        // doivent être posées en code au chargement.
        SyncPasswordToBoxes();
        RefreshWatermark();
        RefreshEyeImage();
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_FieldGrid") as Controls.Grid);
        RefreshRevealOnHover();
        RefreshStrength();
        // L'œil ne doit jamais dépasser de la hauteur du champ (P7) :
        // SizeChanged re-plafonne à chaque redimensionnement.
        SizeChanged -= OnSizeChanged;
        SizeChanged += OnSizeChanged;
        RefreshEyeMaxHeight();
        RelierPeersInternesUIA();
    }

    private static void RelayerAccessibilite(FrameworkElement? champ)
    {
        if (champ == null) return;
        champ.SetBinding(AutomationProperties.NameProperty,
            new Binding { Path = new PropertyPath("(AutomationProperties.Name)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
        champ.SetBinding(AutomationProperties.HelpTextProperty,
            new Binding { Path = new PropertyPath("(AutomationProperties.HelpText)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
        champ.SetBinding(AutomationProperties.LabeledByProperty,
            new Binding { Path = new PropertyPath("(AutomationProperties.LabeledBy)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
    }

    // Molette : relayée à la page (rapport Samuel 2026-12-16,
    // scroll bloqué dessus). Le champ interne mono-ligne
    // consommait MouseWheel sans rien défiler ; en Preview on
    // relaie au ScrollViewer ancêtre avant lui.
    /// <summary>OnPreviewMouseWheel(MouseWheelEventArgs).</summary>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        if (WheelScrollHelper.RelayerMoletteAncetre(this, e)) return;
        base.OnPreviewMouseWheel(e);
    }

    /// <summary>
    /// Largeur désirée fixe (revue v58, rapport v57 : « quand
    /// j'écris beaucoup trop, il s'agrandit »). Avant, le plafond
    /// MinWidth ne s'appliquait que si le conteneur donnait une
    /// largeur infinie ; avec une largeur finie (StackPanel,
    /// colonne Auto mesurée finie...), la colonne étoile du
    /// template mesurait le champ interne sans limite et la
    /// largeur désirée suivait le texte tapé — le champ
    /// grandissait à chaque lettre. Maintenant, quand Width est
    /// Auto, la largeur désirée est MinWidth (200 par défaut,
    /// RA5.7), quelle que soit la contrainte : le contenu ne
    /// pilote plus jamais la largeur, le texte défile dans le
    /// champ interne. Width explicite : inchangé (le système de
    /// layout l'applique). Parent qui étire (Stretch) : inchangé
    /// (l'arrangement impose la largeur du parent, fixe elle
    /// aussi). Hauteur : inchangée (ligne du champ + barre de
    /// force).
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        size.Width = LargeurDesireeFixe(Width, MinWidth, size.Width);
        return size;
    }

    // Largeur désirée quand Width est Auto : MinWidth sain,
    // sinon la taille de base 200 (RA5.7). Width explicite :
    // largeur de base inchangée (le layout applique Width).
    // Factorisé dans BornesSecurite (F07) : MinWidth plafonné
    // à TailleLayoutMax, une seule implémentation pour les
    // 7 champs.
    internal static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
        => BornesSecurite.LargeurDesireeFixe(width, minWidth, largeurBase);

    private void RevealButton_Click(object sender, RoutedEventArgs e)
    {
        // Le clic a déjà basculé IsChecked -> IsPasswordRevealed :
        // on remet le focus dans le champ qui vient d'apparaître
        // pour pouvoir continuer à taper sans re-cliquer.
        FocusVisibleBox();
    }

    private void RevealButton_MouseEnter(object sender, MouseEventArgs e)
    {
        _isEyeHovered = true;
        RefreshEyeImage();
    }

    private void RevealButton_MouseLeave(object sender, MouseEventArgs e)
    {
        _isEyeHovered = false;
        RefreshEyeImage();
    }


    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        // Tabulation : le focus arrive sur le contrôle lui-même
        // (les champs internes ne sont pas des arrêts Tab) — on le
        // transfère au champ visible pour pouvoir taper tout de suite.
        // Sans danger de boucle : si le champ visé a déjà le focus,
        // FocusVisibleBox ne fait rien.
        FocusVisibleBox();
    }


    #endregion

    #region Néon (lueur sur la bordure, texte net)

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    // RevealOnHover : l'œil disparaît (il ne sert plus à rien, c'est
    // le survol du champ qui révèle) ; sinon il réapparaît. Quand on
    // active le mode, le mot de passe est masqué jusqu'au survol.
    private void RefreshRevealOnHover()
    {
        if (_revealButton != null)
        {
            _revealButton.Visibility = RevealOnHover ? Visibility.Collapsed : Visibility.Visible;
        }
        // SetCurrentValue : basculer IsPasswordRevealed sans
        // détruire un Binding TwoWay posé dessus (même raison dans
        // Control_MouseEnter / Control_MouseLeave).
        if (RevealOnHover) SetCurrentValue(IsPasswordRevealedProperty, false);
    }

    private void Control_MouseEnter(object sender, MouseEventArgs e)
    {
        if (RevealOnHover) SetCurrentValue(IsPasswordRevealedProperty, true);
    }

    private void Control_MouseLeave(object sender, MouseEventArgs e)
    {
        if (RevealOnHover) SetCurrentValue(IsPasswordRevealedProperty, false);
    }

    #endregion

    #region Badge (pastille sur un coin)

    // Pastille du badge : creee une seule fois par grille racine et
    // reutilisee tant que le template ne change pas. Si le template
    // est reapplique, la grille est une nouvelle instance : on recree
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (pose par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
    private Border? _badge;

    private void AttachBadge(Controls.Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null || _badge.Parent != rootGrid)
        {
            _badge = BadgeHelper.CreateBadge();
            rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
    }

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordRevealCustom control) control.RefreshValidation();
    }

    // TextBlock du message (PART_ValidationText), retrouvé à
    // OnApplyTemplate ; null tant que le template n'est pas
    // appliqué ou si un template consommateur ne fournit pas
    // la partie (dégradation gracieuse RA6.1 : bordure et
    // HelpText fonctionnent quand même).
    private Controls.TextBlock? _validationText;

    // Message de validation effectif servi en HelpText UIA
    // (borné, sans glyphe), recalculé par RefreshValidation.
    // Le peer le rend quand l'app n'a pas posé d'aide
    // (priorité : aide de l'app > message).
    private string _messageValidationUia = string.Empty;

    /// <summary>Message de validation effectif (pour le peer UIA : HelpText).</summary>
    internal string MessageValidationUia => _messageValidationUia;

    // Garde de réentrance (même patron que ValidateText de
    // TextBoxCustom) : poser EffectiveValidationState peut
    // déclencher un handler consommateur qui repose un état
    // ou un texte, donc RefreshValidation en pleine passe.
    // La réentrance devient une passe unique sur l'état
    // courant, après la passe en cours.
    private bool _enRefreshValidation;
    private bool _refreshValidationEnAttente;

    private void RefreshValidation()
    {
        if (_enRefreshValidation)
        {
            _refreshValidationEnAttente = true;
            return;
        }
        _enRefreshValidation = true;
        try
        {
            do
            {
                _refreshValidationEnAttente = false;
                RefreshValidationUneFois();
            }
            while (_refreshValidationEnAttente);
        }
        finally
        {
            _enRefreshValidation = false;
        }
    }

    private void RefreshValidationUneFois()
    {
        var (effectif, messageAffiche, messageUia, espaceArme) = ValidationHelper.Calculer(
            ValidationState, ValidationMessage,
            // IsValid découplé (rapport Samuel v0.1.87) :
            // aucune règle interne ne s'invite dans le
            // mécanisme partagé sur les Password.
            regleInterneActive: false,
            regleInterneInvalide: false,
            messageInterne: null,
            afficherMessageInterne: false,
            afficherMessageNormal: ShowNormalValidationMessage);
        ValidationState? ancienEffectif = EffectiveValidationState;
        string ancienUia = _messageValidationUia;
        if (ancienEffectif != effectif) SetValue(EffectiveValidationStatePropertyKey, effectif);
        _messageValidationUia = messageUia == null ? string.Empty : ValidationHelper.TexteUiaValidation(messageUia);
        Brush? pinceau = ValidationHelper.PinceauMessage(
            effectif, ValidationMessageForeground, ValidationErrorBrush, ValidationSuccessBrush);
        ValidationHelper.UpdateValidation(
            _validationText, this, effectif, messageAffiche, espaceArme,
            ValidationMessagePosition, ValidationMessageLines, pinceau, ShowValidationIcon);
        // Notification UIA seulement sur changement du HelpText
        // effectif (aide de l'app prioritaire) : revalider à
        // chaque frappe ne spamme pas le lecteur d'écran.
        if (ancienEffectif != effectif || !string.Equals(ancienUia, _messageValidationUia, StringComparison.Ordinal))
            ValidationHelper.NotifierUia(this, ancienUia, _messageValidationUia);
    }

    #endregion
    // Applique le texte, les couleurs et la position (RA6.1 : rien
    // si la pastille n'existe pas encore — le template n'est pas
    // applique, ex. : BadgeText pose avant le chargement ; la pose
    // est rattrapee par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="PasswordRevealCustom"/> : motif
/// Value sur un champ mot de passe (IsPassword vrai). La valeur
/// exposée est toujours vide — le mot de passe ne sort jamais
/// par UIA, comme le PasswordBox de base. SetValue pose le mot
/// de passe par l'API du contrôle (AllowAutomationSetValue).
/// Toggle ne révèle que si AllowAutomationReveal est vrai ;
/// remasquer est toujours permis (audit 2027-01-01, F05).
/// </summary>
public class PasswordRevealCustomAutomationPeer : FrameworkElementAutomationPeer, IValueProvider, IToggleProvider
{
    /// <summary>Crée le peer pour le champ mot de passe donné.</summary>
    public PasswordRevealCustomAutomationPeer(PasswordRevealCustom owner) : base(owner)
    {
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
        RelierChampsInternes();
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    // (Balayage anomalies latentes 2026-12-05 : garde
    // étendue aux peers que l'audit n'avait pas couverts.)
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

    // GetLabeledByCore de base crée le peer de l'élément
    // étiquette (CreatePeerForElement) : un
    // OnCreateAutomationPeer consommateur qui lève cassait
    // la lecture directe de LabeledBy (balayage anomalies
    // latentes 2026-12-05 — les replis NomEtiquette ne
    // gardaient que le chemin du nom). Repli : aucune
    // étiquette.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.EtiquetteGardee(Owner)!;

    // Badge en ItemStatus :
    // la pastille reste Raw-only, son texte est annoncé
    // avec le contrôle — sémantique partagée
    // UiaHelper.StatutBadge (texte affiché, point =
    // « notification » localisé, null = aucun statut,
    // ItemStatus posé par l'app prioritaire).
    /// <inheritdoc/>
    protected override string GetItemStatusCore()
    {
        string? pose = null;
        string? texte = null;
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try { texte = (Owner as PasswordRevealCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        UiaHelper.LeverProprieteConnecteeUia(this, ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

    // Les peers des champs internes délèguent leurs
    // événements à ce peer (précédent
    // PasswordBoxAutomationPeer, EventsSource) : un seul
    // nœud Edit pour le composite.
    internal void RelierChampsInternes()
    {
        Relier(Controle.ChampMasqueUIA);
        Relier(Controle.ChampVisibleUIA);

        void Relier(UIElement? champ)
        {
            if (champ != null
                && UIElementAutomationPeer.CreatePeerForElement(champ) is AutomationPeer peerInterne)
                peerInterne.EventsSource = this;
        }
    }

    private PasswordRevealCustom Controle => (PasswordRevealCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(PasswordRevealCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Value || patternInterface == PatternInterface.Toggle)
            return this;
        // Text délégué au champ MASQUÉ seulement : le TextAdaptor du
        // PasswordBox natif rend les points, jamais le clair — même
        // révélé, le motif Text ne doit pas devenir un canal de
        // lecture du mot de passe en clair pour un client UIA (le
        // clair reste un choix visuel de l'utilisateur). Scroll
        // délégué au champ visible (défilement réel).
        if (patternInterface == PatternInterface.Text)
            return Controle.IsPasswordRevealed
                ? null
                : PeerDe(Controle.ChampMasqueUIA)?.GetPattern(patternInterface);
        // Scroll gardé : le champ visible rend son ScrollViewer tel
        // quel — SetScrollPercent y laisse passer NaN (voir
        // FournisseurScrollGarde).
        if (patternInterface == PatternInterface.Scroll)
        {
            return PeerDe(Controle.ChampVisibleUIA)?.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

    private static AutomationPeer? PeerDe(UIElement? champ)
        => champ == null ? null : UIElementAutomationPeer.CreatePeerForElement(champ);

    // Motif Toggle : l'état reste lisible et le remasquage
    // toujours permis, mais RÉVÉLER depuis un autre
    // processus exige l'opt-in AllowAutomationReveal
    // (défaut faux, F05/SEC-W01 : Toggle + capture d'écran
    // ou élément focalisé = extraction sans geste). L'app
    // qui veut l'œil accessible arme l'opt-in en connaissance
    // de cause ; le peer du champ clair reste masqué.
    /// <inheritdoc/>
    public ToggleState ToggleState => Controle.IsPasswordRevealed ? ToggleState.On : ToggleState.Off;

    /// <inheritdoc/>
    public void Toggle()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        bool cible = !Controle.IsPasswordRevealed;
        if (cible && !Controle.AllowAutomationReveal)
            throw new ElementNotEnabledException();
        Controle.SetCurrentValue(PasswordRevealCustom.IsPasswordRevealedProperty, cible);
    }

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette) et GetPlainText
    // (Content.ToString d'un ContentControl), le
    // GetHelpTextCore de base par le ToolTip FrameworkElement
    // et son GetPlainText. Repli gardé : les valeurs posées
    // par AutomationProperties, lues directement.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
        // Message de validation (ValidationState) : sans aide
        // posée par l'app, le message effectif est l'aide utile
        // pour un lecteur d'écran (canal HelpText, ItemStatus
        // reste au badge). Lecture gardée : un peer ne lève
        // jamais (TPL-05).
        if (string.IsNullOrEmpty(aide) && Owner is PasswordRevealCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => true;

    // Focus composite :
    // OnGotFocus transfère le focus au champ visible, donc
    // UIElement.Focus() rend faux et le SetFocusCore de base
    // levait « SetFocusFailed » après un focus réussi. Le
    // focus UIA va directement au champ visible ;
    // HasKeyboardFocus rapporte le focus du composite (les
    // peers internes sont masqués : un seul nœud Edit).
    /// <inheritdoc/>
    protected override void SetFocusCore() => UiaHelper.FocaliserCible(Controle, Controle.ChampVisibleUIA);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled || !Controle.AllowAutomationSetValue;

    /// <inheritdoc/>
    public string Value => string.Empty;

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled || !Controle.AllowAutomationSetValue)
            throw new ElementNotEnabledException();
        // Parité PasswordBox natif : null lève ArgumentNullException
        // au lieu de vider le mot de passe en silence.
        Compat.ThrowIfNull(value);
        Controle.Password = value;
    }
}

/// <summary>
/// Champ clair interne de <see cref="PasswordRevealCustom"/>
/// (partie PART_TxtBox du template livré). Publique parce
/// que le XAML du template doit pouvoir l'instancier ; ce
/// n'est pas un contrôle à utiliser seul — son peer
/// d'accessibilité dit IsPassword, rend une valeur vide et
/// n'offre pas le motif Text, pour que le clair révélé reste
/// visuel seulement et ne sorte pas par UIA via l'élément
/// focalisé ou la vue brute (audit 2027-01-01, F06/SEC-W01).
/// Un template consommateur qui met un TextBox ordinaire à
/// la place garde le durcissement code (copie/undo/bindings)
/// mais pas ce peer : utiliser ce type pour la partie.
/// </summary>
[Browsable(false)]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class PasswordRevealTextBox : Controls.TextBox
{
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
        => new PasswordRevealTextBoxAutomationPeer(this);
}

// Peer du champ clair : IsPassword vrai, Value vide,
// SetValue refusé, motif Text absent (le composite délègue
// Text au champ masqué seulement, et rien quand révélé).
// Scroll reste délégué au natif (défilement réel, aucune
// donnée). Le nom/aide relayés par le composite restent
// annoncés par la base.
internal sealed class PasswordRevealTextBoxAutomationPeer
    : TextBoxAutomationPeer, IValueProvider
{
    internal PasswordRevealTextBoxAutomationPeer(PasswordRevealTextBox owner) : base(owner)
    {
    }

    protected override bool IsPasswordCore() => true;

    protected override string GetClassNameCore() => nameof(PasswordRevealTextBox);

    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Value) return this;
        if (patternInterface == PatternInterface.Text) return null;
        if (patternInterface == PatternInterface.Scroll)
        {
            return base.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

    string IValueProvider.Value => string.Empty;

    bool IValueProvider.IsReadOnly => true;

    void IValueProvider.SetValue(string value)
        => throw new InvalidOperationException(
            "PasswordRevealTextBox : valeur en lecture seule par UIA (champ mot de passe).");
}
