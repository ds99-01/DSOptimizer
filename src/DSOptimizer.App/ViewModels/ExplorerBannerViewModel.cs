using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DSOptimizer.Core.Gui;

namespace DSOptimizer.App.ViewModels;

/// <summary>
/// Baner „Efekt będzie widać po restarcie Eksploratora” (albo po ponownym zalogowaniu) z liczników <see cref="PendingEffects"/>.
/// „Uruchom ponownie Eksplorator” działa od jednego kliknięcia, bo tekst obok mówi, co restart zamknie; nic nie restartuje się samo.
/// „Ukryj” obowiązuje do następnej zmiany liczników. Stan tylko z tego uruchomienia programu.
/// </summary>
public sealed class ExplorerBannerViewModel : ObservableObject
{
    private readonly PendingEffects _pending;
    private readonly Func<Task> _restart;
    private readonly Func<bool> _canRestart;
    private int _explorerCount;
    private int _signInCount;
    private bool _hidden;

    public ExplorerBannerViewModel(PendingEffects pending, Func<Task> restart, Func<bool> canRestart)
    {
        _pending = pending ?? throw new ArgumentNullException(nameof(pending));
        _restart = restart ?? throw new ArgumentNullException(nameof(restart));
        _canRestart = canRestart ?? throw new ArgumentNullException(nameof(canRestart));
        RestartCommand = new AsyncRelayCommand(RestartAsync, CanRestart);
        HideCommand = new RelayCommand(Hide);
        Refresh();
    }

    public bool IsVisible => !_hidden && (_explorerCount > 0 || _signInCount > 0);

    /// <summary>Restart Eksploratora ma pierwszeństwo; tekst o logowaniu dopiero, gdy na Eksploratora nic nie czeka.</summary>
    public string Title => ShowRestart ? GuiText.ExplorerRestartTitle : GuiText.SignInTitle;

    public string Text => ShowRestart ? GuiText.ExplorerRestartText(_explorerCount) : GuiText.SignInText(_signInCount);

    public bool ShowRestart => _explorerCount > 0;

    public IAsyncRelayCommand RestartCommand { get; }

    public IRelayCommand HideCommand { get; }

    /// <summary>Po każdym raporcie naniesionym na <see cref="PendingEffects"/>.</summary>
    public void Refresh()
    {
        if (_explorerCount != _pending.ExplorerCount || _signInCount != _pending.SignInCount)
        {
            _explorerCount = _pending.ExplorerCount;
            _signInCount = _pending.SignInCount;
            _hidden = false;
        }

        OnPropertyChanged(nameof(IsVisible));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(ShowRestart));
        RestartCommand.NotifyCanExecuteChanged();
    }

    public void RefreshCanRestart() => RestartCommand.NotifyCanExecuteChanged();

    private bool CanRestart() => ShowRestart && _canRestart();

    // AsyncRelayCommand.Execute nie sprawdza CanExecute, więc warunek jest powtórzony.
    private Task RestartAsync() => CanRestart() ? _restart() : Task.CompletedTask;

    private void Hide()
    {
        _hidden = true;
        OnPropertyChanged(nameof(IsVisible));
    }
}
