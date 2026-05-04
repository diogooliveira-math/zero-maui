using Zero.Application.Interfaces;

namespace Zero.Mobile.Dispatching;

/// <summary>
/// Production implementation of <see cref="IUiDispatcher"/>.
/// Delegates to <c>Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync</c>.
/// </summary>
/// <remarks>
/// Registered as a singleton in <c>MauiProgram.cs</c>.
/// In unit tests, replaced by <c>SynchronousUiDispatcher</c> so tests
/// do not require a MAUI runtime.
/// </remarks>
internal sealed class MauiUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public Task InvokeOnMainThreadAsync(Action action)
        => MainThread.InvokeOnMainThreadAsync(action);
}
