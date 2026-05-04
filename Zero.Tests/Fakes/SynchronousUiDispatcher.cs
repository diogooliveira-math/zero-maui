using Zero.Application.Interfaces;

namespace Zero.Tests.Fakes;

/// <summary>
/// Synchronous implementation of <see cref="IUiDispatcher"/> for headless unit tests.
/// </summary>
/// <remarks>
/// Executes the action immediately on the calling thread — no MAUI runtime needed.
/// This means tests do not need to configure a SynchronizationContext.
/// </remarks>
internal sealed class SynchronousUiDispatcher : IUiDispatcher
{
    public Task InvokeOnMainThreadAsync(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
