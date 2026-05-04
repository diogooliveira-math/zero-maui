namespace Zero.Application.Interfaces;

/// <summary>
/// Abstracts UI-thread dispatch so ViewModels can be unit-tested headlessly
/// without a MAUI or Android runtime.
/// </summary>
/// <remarks>
/// <para>
/// Defined in the Application layer (alongside <see cref="IShoppingRepository"/>)
/// because it is a platform capability that Presentation depends on, mirroring the
/// pattern used for <c>INavigationService</c> in MAUI Clean Architecture.
/// </para>
/// <para>
/// Production implementation: <c>MauiUiDispatcher</c> in <c>Zero.Mobile</c>
/// wraps <c>Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync</c>.
/// </para>
/// <para>
/// Test implementation: <c>SynchronousUiDispatcher</c> in <c>Zero.Tests</c>
/// executes the action synchronously on the calling thread.
/// </para>
/// </remarks>
public interface IUiDispatcher
{
    /// <summary>
    /// Executes <paramref name="action"/> on the UI thread and returns a
    /// <see cref="Task"/> that completes when the action has finished.
    /// </summary>
    Task InvokeOnMainThreadAsync(Action action);
}
