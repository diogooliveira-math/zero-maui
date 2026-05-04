using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Zero.Domain.Entities;

/// <summary>
/// Represents a single item on the shopping list.
/// </summary>
/// <remarks>
/// <para>
/// Invariants enforced by this class:
/// <list type="bullet">
///   <item><description><see cref="Name"/> is never null, empty, or whitespace.</description></item>
///   <item><description><see cref="Name"/> is always stored trimmed.</description></item>
///   <item><description>A new item is always unpurchased.</description></item>
/// </list>
/// </para>
/// <para>
/// Implements <see cref="INotifyPropertyChanged"/> for <see cref="IsPurchased"/> so that
/// MAUI DataTriggers update the UI when the purchased state is toggled — without needing
/// to reload the entire list from storage.
/// <c>System.ComponentModel</c> is a BCL namespace: no NuGet package is introduced.
/// </para>
/// </remarks>
public sealed class ShoppingItem : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private bool _isPurchased;

    /// <summary>
    /// Parameterless constructor required by <c>System.Text.Json</c> for deserialisation.
    /// Use <see cref="Create"/> for all normal construction — it enforces the invariants.
    /// </summary>
    public ShoppingItem() { }

    // ── Identity ────────────────────────────────────────────────────────────

    /// <summary>Gets the unique identifier assigned at creation.</summary>
    public Guid Id { get; init; }

    /// <summary>Gets the UTC timestamp when this item was added to the list.</summary>
    public DateTime CreatedAt { get; init; }

    // ── State ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Gets or sets the display name.
    /// Always trimmed. Setting to null, empty, or whitespace throws
    /// <see cref="ArgumentException"/>.
    /// </summary>
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Item name cannot be null, empty, or whitespace.", nameof(value));

            _name = value.Trim();
        }
    }

    /// <summary>
    /// Gets or sets whether this item has been placed in the basket.
    /// Raises <see cref="PropertyChanged"/> when the value changes so that
    /// MAUI bindings (e.g. strikethrough DataTriggers) update automatically.
    /// </summary>
    public bool IsPurchased
    {
        get => _isPurchased;
        set
        {
            if (_isPurchased == value) return;
            _isPurchased = value;
            OnPropertyChanged();
        }
    }

    // ── Behaviour ────────────────────────────────────────────────────────────

    /// <summary>Toggles the purchased state.</summary>
    public void TogglePurchased() => IsPurchased = !IsPurchased;

    // ── Factory ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a valid new <see cref="ShoppingItem"/> with a generated <see cref="Id"/>
    /// and a <see cref="CreatedAt"/> of <see cref="DateTime.UtcNow"/>.
    /// </summary>
    /// <param name="name">
    /// Display name for the item. Must not be null, empty, or whitespace.
    /// Leading and trailing whitespace is trimmed automatically.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="name"/> is null, empty, or whitespace.
    /// </exception>
    public static ShoppingItem Create(string name)
    {
        // Validate before constructing — invariant enforced at the boundary.
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Item name cannot be null, empty, or whitespace.", nameof(name));

        return new ShoppingItem
        {
            Id        = Guid.NewGuid(),
            Name      = name,           // property setter trims
            CreatedAt = DateTime.UtcNow,
            // IsPurchased defaults to false — new items are never purchased
        };
    }

    // ── INotifyPropertyChanged ───────────────────────────────────────────────

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
