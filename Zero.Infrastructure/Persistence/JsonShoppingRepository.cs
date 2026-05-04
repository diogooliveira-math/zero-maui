using System.Text.Json;
using Zero.Application.Interfaces;
using Zero.Domain.Entities;

namespace Zero.Infrastructure.Persistence;

/// <summary>
/// Persists the shopping list as a JSON file in the app's local data directory.
/// </summary>
/// <remarks>
/// <para>
/// <b>Storage location on Android:</b><br/>
/// <c>Environment.SpecialFolder.LocalApplicationData</c> maps to
/// <c>/data/data/com.zero.app/files/</c> — private to the app, writable without
/// permissions, and survives app updates (but not uninstalls).
/// </para>
/// <para>
/// <c>System.Text.Json</c> is in-box in .NET 9; no extra NuGet package is needed.
/// </para>
/// </remarks>
public sealed class JsonShoppingRepository : IShoppingRepository
{
    private readonly string _filePath;

    // WriteIndented = false keeps the file compact; the list is never large enough
    // to warrant a human-readable format at runtime.
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    /// <summary>
    /// Initialises the repository with the full path to the backing JSON file.
    /// The file is created on the first write if it does not exist.
    /// </summary>
    /// <param name="filePath">
    /// Absolute path to the JSON file.
    /// On Android: combine <c>Environment.SpecialFolder.LocalApplicationData</c>
    /// with a filename, e.g. <c>zero_list.json</c>.
    /// </param>
    public JsonShoppingRepository(string filePath)
    {
        _filePath = filePath;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ShoppingItem>> GetAllAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!File.Exists(_filePath))
            return [];

        string json = await File.ReadAllTextAsync(_filePath, ct).ConfigureAwait(false);
        return JsonSerializer.Deserialize<List<ShoppingItem>>(json, JsonOptions) ?? [];
    }

    /// <inheritdoc />
    public async Task<ShoppingItem> AddAsync(string name, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        List<ShoppingItem> items = await LoadMutableListAsync(ct).ConfigureAwait(false);

        // ShoppingItem.Create enforces the domain invariant (non-empty name).
        // If the name is invalid, ArgumentException propagates to the caller.
        ShoppingItem item = ShoppingItem.Create(name);
        items.Add(item);

        await PersistAsync(items, ct).ConfigureAwait(false);
        return item;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        List<ShoppingItem> items = await LoadMutableListAsync(ct).ConfigureAwait(false);
        int removed = items.RemoveAll(x => x.Id == id);

        // Only write back to disk if something actually changed.
        if (removed > 0)
            await PersistAsync(items, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task TogglePurchasedAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        List<ShoppingItem> items = await LoadMutableListAsync(ct).ConfigureAwait(false);
        ShoppingItem? item = items.FirstOrDefault(x => x.Id == id);

        if (item is null) return;    // no-op per interface contract

        // TogglePurchased() is a domain method — it encapsulates the state change.
        item.TogglePurchased();
        await PersistAsync(items, ct).ConfigureAwait(false);
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private async Task<List<ShoppingItem>> LoadMutableListAsync(CancellationToken ct)
    {
        if (!File.Exists(_filePath))
            return [];

        string json = await File.ReadAllTextAsync(_filePath, ct).ConfigureAwait(false);

        // Guard against empty files (e.g. created by Path.GetTempFileName() in tests,
        // or truncated by an interrupted write). JsonSerializer throws on empty input in .NET 10.
        if (string.IsNullOrWhiteSpace(json))
            return [];

        return JsonSerializer.Deserialize<List<ShoppingItem>>(json, JsonOptions) ?? [];
    }

    private async Task PersistAsync(List<ShoppingItem> items, CancellationToken ct)
    {
        string json = JsonSerializer.Serialize(items, JsonOptions);
        await File.WriteAllTextAsync(_filePath, json, ct).ConfigureAwait(false);
    }
}
