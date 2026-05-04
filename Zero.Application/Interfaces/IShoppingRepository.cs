using Zero.Domain.Entities;

namespace Zero.Application.Interfaces;

/// <summary>
/// Contract for loading and persisting the shopping list.
/// </summary>
/// <remarks>
/// Defined in the Application layer so that both Presentation (ViewModels)
/// and Infrastructure (JsonShoppingRepository) depend on the abstraction,
/// never on each other.
/// </remarks>
public interface IShoppingRepository
{
    /// <summary>
    /// Returns all items ordered by <see cref="ShoppingItem.CreatedAt"/> ascending
    /// (oldest first).
    /// </summary>
    /// <param name="ct">Token used to cancel the operation.</param>
    Task<IReadOnlyList<ShoppingItem>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Creates, persists, and returns a new <see cref="ShoppingItem"/>.
    /// </summary>
    /// <param name="name">
    /// Display name. Must not be null, empty, or whitespace —
    /// the domain factory enforces this invariant.
    /// </param>
    /// <param name="ct">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentException">
    /// Propagated from <see cref="ShoppingItem.Create"/> when
    /// <paramref name="name"/> violates the domain invariant.
    /// </exception>
    Task<ShoppingItem> AddAsync(string name, CancellationToken ct = default);

    /// <summary>
    /// Deletes the item with the given <paramref name="id"/>.
    /// No-op — does not throw — when the id is not found.
    /// </summary>
    /// <param name="id">The <see cref="ShoppingItem.Id"/> to delete.</param>
    /// <param name="ct">Token used to cancel the operation.</param>
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Toggles the <see cref="ShoppingItem.IsPurchased"/> state of the item with
    /// the given <paramref name="id"/>.
    /// No-op — does not throw — when the id is not found.
    /// </summary>
    /// <param name="id">The <see cref="ShoppingItem.Id"/> to toggle.</param>
    /// <param name="ct">Token used to cancel the operation.</param>
    Task TogglePurchasedAsync(Guid id, CancellationToken ct = default);
}
