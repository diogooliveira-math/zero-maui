using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Zero.Application.Interfaces;
using Zero.Domain.Entities;

namespace Zero.Presentation.ViewModels;

/// <summary>
/// ViewModel for the main shopping list page.
/// </summary>
/// <remarks>
/// <para>
/// This class lives in <c>Zero.Presentation</c> (targets <c>net9.0</c>), not in
/// <c>Zero.Mobile</c> (targets <c>net9.0-android</c>). This keeps ViewModels fully
/// unit-testable via <c>dotnet test</c> without an Android runtime or emulator.
/// </para>
/// <para>
/// <b>Threading rule:</b> any await that uses <c>ConfigureAwait(false)</c> may
/// resume on a thread-pool thread. Any subsequent write to <see cref="Items"/> or
/// any <c>[ObservableProperty]</c> must be marshalled to the UI thread via
/// <see cref="IUiDispatcher.InvokeOnMainThreadAsync"/>.
/// </para>
/// <para>
/// <b>Lifecycle:</b> <see cref="MainPage"/> calls <see cref="InitializeAsync"/>
/// from <c>OnAppearing</c> and <see cref="Cleanup"/> from <c>OnDisappearing</c>.
/// </para>
/// </remarks>
public partial class MainViewModel : ObservableObject
{
    private readonly IShoppingRepository _repository;
    private readonly IUiDispatcher       _dispatcher;

    /// <summary>Initialises the ViewModel with its required services.</summary>
    public MainViewModel(IShoppingRepository repository, IUiDispatcher dispatcher)
    {
        _repository = repository;
        _dispatcher = dispatcher;
    }

    // ── Observable state ─────────────────────────────────────────────────────

    /// <summary>The live shopping list, bound to the CollectionView in MainPage.</summary>
    public ObservableCollection<ShoppingItem> Items { get; } = [];

    /// <summary>Text the user is currently typing into the "add item" Entry.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddItemCommand))]
    private string _newItemName = string.Empty;

    /// <summary>True while any async repository operation is in progress.</summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>
    /// Non-null when the last operation produced a user-visible error.
    /// Null when there is no error to display.
    /// </summary>
    [ObservableProperty]
    private string? _errorMessage;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    /// <summary>
    /// Loads all items from the repository into <see cref="Items"/>.
    /// Called by <c>MainPage.OnAppearing</c>; the page's <c>CancellationToken</c>
    /// is passed so that navigation away cancels the load.
    /// </summary>
    public async Task InitializeAsync(CancellationToken ct)
    {
        IsBusy       = true;
        ErrorMessage = null;

        try
        {
            IReadOnlyList<ShoppingItem> loaded =
                await _repository.GetAllAsync(ct).ConfigureAwait(false);

            // ConfigureAwait(false) above means we may be on a thread-pool thread here.
            // ObservableCollection drives the UI → must run on the main thread.
            await _dispatcher.InvokeOnMainThreadAsync(() =>
            {
                Items.Clear();
                foreach (ShoppingItem item in loaded)
                    Items.Add(item);
            });
        }
        catch (OperationCanceledException)
        {
            // The page navigated away — silently discard; do not show an error.
        }
        catch (IOException ex)
        {
            ErrorMessage = "Could not load your list. Storage may be unavailable.";
            System.Diagnostics.Debug.WriteLine($"[Zero] InitializeError: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Releases any subscriptions held by this ViewModel.
    /// Called by <c>MainPage.OnDisappearing</c>.
    /// </summary>
    public void Cleanup()
    {
        // No event subscriptions in this ViewModel — nothing to release.
        // If you add a service event subscription later, unsubscribe it here.
    }

    // ── Commands ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Adds the item described by <see cref="NewItemName"/> to the list.
    /// Disabled (CanExecute = false) while <see cref="NewItemName"/> is blank.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAddItem))]
    private async Task AddItemAsync(CancellationToken ct)
    {
        IsBusy       = true;
        ErrorMessage = null;

        try
        {
            ShoppingItem added =
                await _repository.AddAsync(NewItemName, ct).ConfigureAwait(false);

            await _dispatcher.InvokeOnMainThreadAsync(() =>
            {
                Items.Add(added);
                NewItemName = string.Empty;
            });
        }
        catch (OperationCanceledException) { }
        catch (ArgumentException ex)
        {
            // Domain invariant violation — surface the message to the user.
            ErrorMessage = ex.Message;
        }
        catch (IOException ex)
        {
            ErrorMessage = "Could not save the item. Please try again.";
            System.Diagnostics.Debug.WriteLine($"[Zero] AddError: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanAddItem() => !string.IsNullOrWhiteSpace(NewItemName);

    /// <summary>Removes the given item from the list and from storage.</summary>
    [RelayCommand]
    private async Task DeleteItemAsync(ShoppingItem item, CancellationToken ct)
    {
        IsBusy       = true;
        ErrorMessage = null;

        try
        {
            await _repository.DeleteAsync(item.Id, ct).ConfigureAwait(false);

            // Remove from the in-memory collection on the main thread.
            await _dispatcher.InvokeOnMainThreadAsync(() => Items.Remove(item));
        }
        catch (OperationCanceledException) { }
        catch (IOException ex)
        {
            ErrorMessage = "Could not delete the item.";
            System.Diagnostics.Debug.WriteLine($"[Zero] DeleteError: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Toggles the purchased state of the given item.
    /// Persists the change, then updates <see cref="ShoppingItem.IsPurchased"/>
    /// on the main thread so the MAUI DataTrigger (strikethrough) fires via INPC.
    /// </summary>
    [RelayCommand]
    private async Task TogglePurchasedAsync(ShoppingItem item, CancellationToken ct)
    {
        try
        {
            await _repository.TogglePurchasedAsync(item.Id, ct).ConfigureAwait(false);

            // item.TogglePurchased() fires PropertyChanged on ShoppingItem.IsPurchased,
            // which the MAUI DataTrigger listens to — no full list reload needed.
            await _dispatcher.InvokeOnMainThreadAsync(item.TogglePurchased);
        }
        catch (OperationCanceledException) { }
        catch (IOException ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Zero] ToggleError: {ex}");
        }
    }

    /// <summary>
    /// Removes all items currently marked as purchased from the list and from storage.
    /// </summary>
    [RelayCommand]
    private async Task ClearPurchasedAsync(CancellationToken ct)
    {
        IsBusy       = true;
        ErrorMessage = null;

        try
        {
            // Snapshot before async work so the collection isn't mutated mid-loop.
            ShoppingItem[] toRemove = [.. Items.Where(x => x.IsPurchased)];

            foreach (ShoppingItem item in toRemove)
                await _repository.DeleteAsync(item.Id, ct).ConfigureAwait(false);

            await _dispatcher.InvokeOnMainThreadAsync(() =>
            {
                foreach (ShoppingItem item in toRemove)
                    Items.Remove(item);
            });
        }
        catch (OperationCanceledException) { }
        catch (IOException ex)
        {
            ErrorMessage = "Could not clear purchased items.";
            System.Diagnostics.Debug.WriteLine($"[Zero] ClearError: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
