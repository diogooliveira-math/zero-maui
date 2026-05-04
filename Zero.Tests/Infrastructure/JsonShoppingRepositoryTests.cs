using FluentAssertions;
using Xunit;
using Zero.Domain.Entities;
using Zero.Infrastructure.Persistence;

namespace Zero.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="JsonShoppingRepository"/>.
/// Each test uses a temporary file that is deleted in <see cref="Dispose"/>.
/// No mocks needed — this tests the real file-based implementation.
/// </summary>
public sealed class JsonShoppingRepositoryTests : IDisposable
{
    private readonly string _tempFile;
    private readonly JsonShoppingRepository _sut;

    public JsonShoppingRepositoryTests()
    {
        // Use a unique temp file per test instance so tests do not share state.
        _tempFile = Path.GetTempFileName();
        _sut      = new JsonShoppingRepository(_tempFile);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_FileDoesNotExist_ReturnsEmptyList()
    {
        // Arrange — delete the temp file to simulate first launch
        File.Delete(_tempFile);

        // Act
        IReadOnlyList<ShoppingItem> result = await _sut.GetAllAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_AfterAddingItems_ReturnsAllItems()
    {
        // Arrange
        await _sut.AddAsync("Milk");
        await _sut.AddAsync("Bread");

        // Act
        IReadOnlyList<ShoppingItem> result = await _sut.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        Func<Task> act = () => _sut.GetAllAsync(cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    // ── AddAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_ValidName_ReturnsItemWithTrimmedName()
    {
        // Arrange / Act
        ShoppingItem item = await _sut.AddAsync("  Butter  ");

        // Assert
        item.Name.Should().Be("Butter");
    }

    [Fact]
    public async Task AddAsync_ValidName_ItemPersistedAcrossInstances()
    {
        // Arrange — add via one instance
        await _sut.AddAsync("Eggs");

        // Act — read via a fresh instance pointing to the same file
        JsonShoppingRepository fresh = new(_tempFile);
        IReadOnlyList<ShoppingItem> result = await fresh.GetAllAsync();

        // Assert — data survived the instance boundary (it's really in the file)
        result.Should().ContainSingle(x => x.Name == "Eggs");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddAsync_InvalidName_ThrowsArgumentException(string? name)
    {
        // Arrange / Act
        Func<Task> act = () => _sut.AddAsync(name!);

        // Assert — domain invariant propagated through the repository
        await act.Should().ThrowAsync<ArgumentException>()
                 .WithParameterName("name");
    }

    [Fact]
    public async Task AddAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        Func<Task> act = () => _sut.AddAsync("Test", cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingId_ItemRemovedFromStore()
    {
        // Arrange
        ShoppingItem item = await _sut.AddAsync("Cheese");

        // Act
        await _sut.DeleteAsync(item.Id);

        // Assert
        IReadOnlyList<ShoppingItem> result = await _sut.GetAllAsync();
        result.Should().NotContain(x => x.Id == item.Id);
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_IsIdempotent()
    {
        // Arrange
        await _sut.AddAsync("Yogurt");

        // Act / Assert — should not throw for an unknown id
        await _sut.Awaiting(r => r.DeleteAsync(Guid.NewGuid()))
                  .Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_DoesNotRemoveOtherItems()
    {
        // Arrange
        ShoppingItem item = await _sut.AddAsync("Cream");

        // Act
        await _sut.DeleteAsync(Guid.NewGuid());

        // Assert
        IReadOnlyList<ShoppingItem> result = await _sut.GetAllAsync();
        result.Should().ContainSingle(x => x.Id == item.Id);
    }

    // ── TogglePurchasedAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task TogglePurchasedAsync_NotPurchased_SetsToPurchased()
    {
        // Arrange
        ShoppingItem item = await _sut.AddAsync("Pasta");

        // Act
        await _sut.TogglePurchasedAsync(item.Id);

        // Assert
        IReadOnlyList<ShoppingItem> result = await _sut.GetAllAsync();
        result.Single(x => x.Id == item.Id).IsPurchased.Should().BeTrue();
    }

    [Fact]
    public async Task TogglePurchasedAsync_AlreadyPurchased_SetsToUnpurchased()
    {
        // Arrange
        ShoppingItem item = await _sut.AddAsync("Rice");
        await _sut.TogglePurchasedAsync(item.Id); // → purchased

        // Act
        await _sut.TogglePurchasedAsync(item.Id); // → unpurchased

        // Assert
        IReadOnlyList<ShoppingItem> result = await _sut.GetAllAsync();
        result.Single(x => x.Id == item.Id).IsPurchased.Should().BeFalse();
    }

    [Fact]
    public async Task TogglePurchasedAsync_UnknownId_IsIdempotent()
    {
        // Arrange / Act / Assert — unknown id should not throw
        await _sut.Awaiting(r => r.TogglePurchasedAsync(Guid.NewGuid()))
                  .Should().NotThrowAsync();
    }
}
