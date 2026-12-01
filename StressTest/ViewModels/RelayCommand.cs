using System.Windows.Input;

namespace StressTest.ViewModels;

/// <summary>Commande synchrone simple (ICommand sans dépendance externe).</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action _action;
    private readonly Func<bool>? _peutExecuter;

    public RelayCommand(Action action, Func<bool>? peutExecuter = null)
    {
        _action = action;
        _peutExecuter = peutExecuter;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _peutExecuter?.Invoke() ?? true;

    public void Execute(object? parameter) => _action();

    public void LeverCanExecuteChange() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// Commande asynchrone : même sémantique que les anciens handlers
/// async void — une exception hors des filets du runner remonte au
/// filet Dispatcher de App (journalisée et classée, jamais avalée).
/// </summary>
public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _action;
    private readonly Func<bool>? _peutExecuter;

    public AsyncRelayCommand(Func<Task> action, Func<bool>? peutExecuter = null)
    {
        _action = action;
        _peutExecuter = peutExecuter;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _peutExecuter?.Invoke() ?? true;

    public void Execute(object? parameter) => ExecuterSansAttendre();

    private async void ExecuterSansAttendre() => await _action();

    public void LeverCanExecuteChange() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
