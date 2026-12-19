using System.Windows.Input;

namespace Universal3DHub.ViewModels;

public sealed class RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null) : ICommand
{
    private readonly Action<object?> _execute = execute;
    private readonly Predicate<object?>? _canExecute = canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is null ? null : _ => canExecute())
    {
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    public void Execute(object? parameter) => _execute(parameter);

    public static void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}

public sealed class AsyncRelayCommand(Func<object?, Task> executeAsync, Predicate<object?>? canExecute = null) : ICommand
{
    private bool _isExecuting;

    public AsyncRelayCommand(Func<Task> executeAsync, Func<bool>? canExecute = null)
        : this(_ => executeAsync(), canExecute is null ? null : _ => canExecute())
    {
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => !_isExecuting && (canExecute?.Invoke(parameter) ?? true);

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter)) return;
        _isExecuting = true;
        RelayCommand.RaiseCanExecuteChanged();
        try
        {
            await executeAsync(parameter);
        }
        catch (Exception ex)
        {
            // async void не должен выпускать исключение в Dispatcher — иначе падает всё приложение.
            System.Diagnostics.Trace.TraceError($"[AsyncRelayCommand] Необработанная ошибка команды: {ex}");
            System.Diagnostics.Debug.WriteLine($"[AsyncRelayCommand] Необработанная ошибка команды: {ex}");
            try
            {
                CommandErrorOccurred?.Invoke(ex);
            }
            catch (Exception handlerEx)
            {
                System.Diagnostics.Trace.TraceError($"[AsyncRelayCommand] Ошибка в обработчике CommandErrorOccurred: {handlerEx}");
            }
        }
        finally
        {
            _isExecuting = false;
            RelayCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Событие для централизованного показа/логирования ошибок асинхронных команд.</summary>
    public static event Action<Exception>? CommandErrorOccurred;
}
