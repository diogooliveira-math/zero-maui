using Zero.Domain.Entities;
using Zero.Presentation.ViewModels;

namespace Zero.Mobile.Views;

/// <summary>
/// Code-behind for <c>MainPage.xaml</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Lifecycle:</b>
/// <list type="bullet">
///   <item><description>
///     <see cref="OnAppearing"/> — creates a fresh <see cref="CancellationTokenSource"/>
///     and calls <see cref="MainViewModel.InitializeAsync"/>. Fires on every navigation
///     to this page including back-navigation, so the list is always up-to-date.
///   </description></item>
///   <item><description>
///     <see cref="OnDisappearing"/> — cancels and disposes the token source,
///     then calls <see cref="MainViewModel.Cleanup"/>. This stops any in-flight
///     load and releases ViewModel event subscriptions.
///   </description></item>
/// </list>
/// </para>
/// <para>
/// <b>Event handlers vs commands:</b>
/// <see cref="OnRowTapped"/> and <see cref="OnDeleteClicked"/> are event handlers
/// (<c>async void</c> is acceptable here per the MAUI MVVM convention) that retrieve
/// the <see cref="ShoppingItem"/> from the sender's <c>BindingContext</c> and delegate
/// to the ViewModel's generated commands. This avoids the compiled-binding complexity
/// of <c>RelativeSource AncestorType</c> inside a <c>DataTemplate</c>.
/// </para>
/// </remarks>
public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    private CancellationTokenSource _cts = new();

    /// <summary>Receives the ViewModel via DI constructor injection.</summary>
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel     = viewModel;
        BindingContext = viewModel;
    }

    // ── Lifecycle ────────────────────────────────────────────────────────────

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Renew the token on every appearance so back-navigation triggers a fresh load.
        _cts = new CancellationTokenSource();
        await _viewModel.InitializeAsync(_cts.Token);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _cts.Cancel();
        _cts.Dispose();
        _viewModel.Cleanup();
    }

    // ── Event handlers ───────────────────────────────────────────────────────

    /// <summary>
    /// Tapping a list row toggles the item's purchased state.
    /// <c>async void</c> is intentional — this is an event handler.
    /// </summary>
    private async void OnRowTapped(object sender, TappedEventArgs e)
    {
        if (sender is VisualElement el && el.BindingContext is ShoppingItem item)
            await _viewModel.TogglePurchasedCommand.ExecuteAsync(item);
    }

    /// <summary>
    /// Tapping the "✕" button deletes the item.
    /// <c>async void</c> is intentional — this is an event handler.
    /// </summary>
    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is ShoppingItem item)
            await _viewModel.DeleteItemCommand.ExecuteAsync(item);
    }
}
