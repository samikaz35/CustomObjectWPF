// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TextBoxCustom.cs:1213 le 2026-12-01 — adaptations : verbatim sauf visibilité. Le Regex est construit sans timeout (RegexOptions.None, comme l'original).
// Extrait de TextBoxCustom.cs:1237 le 2026-12-01 — adaptations : SetValue(IsValidPropertyKey, valid) -> affectation IsValid ; écriture dans le TextBlock d'erreur -> MessageErreur. Logique de décision inchangée.
// Extrait de PasswordBoxCustom.cs:501 le 2026-12-01 — adaptations : verbatim sauf visibilité (Regex sans timeout, comme l'original).
// Extrait de PasswordBoxCustom.cs:523 le 2026-12-01 — adaptations : verbatim sauf visibilité : l'original pose IsValid/IsRegexValid/RegexError par leurs wrappers CLR, repris ici comme propriétés.
// Extrait de PasswordRevealCustom.cs:1419 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de PasswordRevealCustom.cs:1441 le 2026-12-01 — adaptations : verbatim sauf visibilité et garde null sur Password (inatteignable à cet endroit : la branche IsNullOrEmpty précède).

#nullable enable

using System;
using System.Text.RegularExpressions;

namespace StressConsole.Extractions;

// Simulateur du couple CompileMask/ValidateText de TextBoxCustom :
// les DP InputMask/Text/ErrorMessage deviennent des propriétés,
// IsValid (DP en lecture seule) et le texte d'erreur deviennent
// des propriétés posées par ValidateText.
public sealed class MasqueTexteSim
{
    public string? InputMask { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public bool IsValid { get; private set; } = true;
    public string MessageErreur { get; private set; } = string.Empty;
    private Regex? _maskRegex;
    private bool _maskInvalid;
    public void CompileMask()
    {
        _maskInvalid = false;
        _maskRegex = null;
        if (string.IsNullOrEmpty(InputMask)) return;
        try
        {
            _maskRegex = new Regex("^(?:" + InputMask + ")$", RegexOptions.None);
        }
        catch (ArgumentException)
        {
            _maskInvalid = true;
        }
    }
    public void ValidateText()
    {
        bool valid;
        string message;
        if (_maskInvalid)
        {
            valid = false;
            message = "Masque invalide";
        }
        else if (_maskRegex == null)
        {
            valid = true;
            message = string.Empty;
        }
        else if (string.IsNullOrEmpty(Text))
        {
            valid = true;
            message = string.Empty;
        }
        else if (_maskRegex.IsMatch(Text))
        {
            valid = true;
            message = string.Empty;
        }
        else
        {
            valid = false;
            message = string.IsNullOrEmpty(ErrorMessage) ? "Format invalide" : ErrorMessage;
        }
        IsValid = valid;
        MessageErreur = message;
    }
}

// Simulateur du couple CompileCustomRegex/ValidateCustomRegex
// de PasswordBoxCustom (DP -> propriétés, mêmes noms).
public sealed class RegexMotDePasseSim
{
    public string? CustomRegex { get; set; }
    public string Password { get; set; } = string.Empty;
    public bool IsValid { get; private set; } = true;
    public bool IsRegexValid { get; private set; } = true;
    public string? RegexError { get; private set; }
    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;
    public void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        try
        {
            _customRegex = new Regex("^(?:" + CustomRegex + ")$", RegexOptions.None);
        }
        catch (ArgumentException ex)
        {
            _customRegexInvalid = true;
            _customRegexError = ex.Message;
        }
    }
    public void ValidateCustomRegex()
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
        else if (string.IsNullOrEmpty(Password))
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (_customRegex.IsMatch(Password))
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
}

// Même couple, extrait de PasswordRevealCustom (code dupliqué
// dans la librairie : extrait séparément pour vérifier les deux).
public sealed class RegexMotDePasseRevealSim
{
    public string? CustomRegex { get; set; }
    public string? Password { get; set; }
    public bool IsValid { get; private set; } = true;
    public bool IsRegexValid { get; private set; } = true;
    public string? RegexError { get; private set; }
    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;
    public void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        try
        {
            _customRegex = new Regex("^(?:" + CustomRegex + ")$", RegexOptions.None);
        }
        catch (ArgumentException ex)
        {
            _customRegexInvalid = true;
            _customRegexError = ex.Message;
        }
    }
    public void ValidateCustomRegex()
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
        else if (string.IsNullOrEmpty(Password))
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (_customRegex.IsMatch(Password ?? string.Empty))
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
}
