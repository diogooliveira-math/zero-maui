using FluentAssertions;
using Moq;
using Xunit;
using Zero.Application.Interfaces;
using Zero.Domain.Entities;
using Zero.Presentation.ViewModels;
using Zero.Tests.Fakes;

namespace Zero.Tests.Presentation;

/// <summary>
/// Tests for <see cref="MainViewModel"/>.
/// </summary>
/// <remarks>
/// <para>
/// All tests run headlessly via <c>dotnet test</c> on desktop.
/// <see cref="IShoppingRepository"/> is mocked with Moq.
/// <see cref="IUiDispatcher"/> is replaced by <see cref="SynchronousUiDispatcher"/>
/// so that <c>InvokeOnMainThreadAsync</c> runs inline — no MAUI or Android runtime needed.
/// </para>
/// </remarks>
public sealed class MainViewModelTests
{
    private readonly Mock<IShoppingRepository> _repo;
    private readonly IUiDispatcher             _dispatcher;
    private readonly MainViewModel             _sut;

    public MainViewModelTests()
    {
        _repo       = new Mock<IShoppingRepository>(MockBehavior.Strict);
        _dispatcher = new SynchronousUiDispatcher();
        _sut        = new MainViewModel(_repo.Object, _dispatcher);
    }

    // ── InitializeAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task InitializeAsync_RepositoryReturnsItems_PopulatesItemsCollection()
    {
        // Arrange
        ShoppingItem[] stored = [ShoppingItem.Create("Milk"), ShoppingItem.Create("Bread")];
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync(stored);

        // Act
        await _sut.InitializeAsync(CancellationToken.None);

        // Assert
        _sut.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task InitializeAsync_CalledTwice_ReplacesItemsNotDuplicates()
    {
        // Arrange — second call returns a different list
        _repo.SetupSequence(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([ShoppingItem.Create("Milk")])
             .ReturnsAsync([ShoppingItem.Create("Bread")]);

        // Act
        await _sut.InitializeAsync(CancellationToken.None);
        await _sut.InitializeAsync(CancellationToken.None);

        // Assert — only the second call's items remain
        _sut.Items.Should().ContainSingle(x => x.Name == "Bread");
    }

    [Fact]
    public async Task InitializeAsync_OnCancellation_DoesNotSetErrorMessage()
    {
        // Arrange
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ThrowsAsync(new OperationCanceledException());

        // Act
        await _sut.InitializeAsync(CancellationToken.None);

        // Assert — cancelled load is silent
        _sut.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task InitializeAsync_OnIoException_SetsErrorMessage()
    {
        // Arrange
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ThrowsAsync(new IOException("disk unavailable"));

        // Act
        await _sut.InitializeAsync(CancellationToken.None);

        // Assert
        _sut.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task InitializeAsync_OnIoException_DoesNotLeaveIsBusyTrue()
    {
        // Arrange
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ThrowsAsync(new IOException("disk unavailable"));

        // Act
        await _sut.InitializeAsync(CancellationToken.None);

        // Assert — finally block must clear the flag
        _sut.IsBusy.Should().BeFalse();
    }

    // ── AddItemCommand ────────────────────────────────────────────────────────

    [Fact]
    public void AddItemCommand_WhenNewItemNameIsEmpty_CannotExecute()
    {
        // Arrange
        _sut.NewItemName = string.Empty;

        // Act / Assert
        _sut.AddItemCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void AddItemCommand_WhenNewItemNameIsWhitespace_CannotExecute()
    {
        // Arrange
        _sut.NewItemName = "   ";

        // Act / Assert
        _sut.AddItemCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void AddItemCommand_WhenNewItemNameIsNotEmpty_CanExecute()
    {
        // Arrange
        _sut.NewItemName = "Eggs";

        // Act / Assert
        _sut.AddItemCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task AddItemCommand_ValidName_AddsItemToCollection()
    {
        // Arrange
        ShoppingItem created = ShoppingItem.Create("Eggs");
        _repo.Setup(r => r.AddAsync("Eggs", It.IsAny<CancellationToken>()))
             .ReturnsAsync(created);
        _sut.NewItemName = "Eggs";

        // Act
        await _sut.AddItemCommand.ExecuteAsync(null);

        // Assert
        _sut.Items.Should().ContainSingle(x => x.Id == created.Id);
    }

    [Fact]
    public async Task AddItemCommand_ValidName_ClearsNewItemNameAfterAdd()
    {
        // Arrange
        _repo.Setup(r => r.AddAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(ShoppingItem.Create("Test"));
        _sut.NewItemName = "Test";

        // Act
        await _sut.AddItemCommand.ExecuteAsync(null);

        // Assert
        _sut.NewItemName.Should().BeEmpty();
    }

    [Fact]
    public async Task AddItemCommand_OnDomainException_SetsErrorMessage()
    {
        // Arrange — repository propagates the domain ArgumentException
        _repo.Setup(r => r.AddAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ArgumentException("Item name cannot be empty.", "name"));
        _sut.NewItemName = "x"; // CanExecute passes, but domain throws

        // Act
        await _sut.AddItemCommand.ExecuteAsync(null);

        // Assert
        _sut.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    // ── DeleteItemCommand ─────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteItemCommand_ExistingItem_RemovesFromCollection()
    {
        // Arrange — seed the collection via InitializeAsync
        ShoppingItem item = ShoppingItem.Create("Cheese");
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([item]);
        _repo.Setup(r => r.DeleteAsync(item.Id, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        await _sut.InitializeAsync(CancellationToken.None);

        // Act
        await _sut.DeleteItemCommand.ExecuteAsync(item);

        // Assert
        _sut.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteItemCommand_ExistingItem_CallsRepositoryDelete()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Cream");
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([item]);
        _repo.Setup(r => r.DeleteAsync(item.Id, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        await _sut.InitializeAsync(CancellationToken.None);

        // Act
        await _sut.DeleteItemCommand.ExecuteAsync(item);

        // Assert
        _repo.Verify(r => r.DeleteAsync(item.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── TogglePurchasedCommand ────────────────────────────────────────────────

    [Fact]
    public async Task TogglePurchasedCommand_UnpurchasedItem_TogglesIsPurchasedToTrue()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Apple");
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([item]);
        _repo.Setup(r => r.TogglePurchasedAsync(item.Id, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        await _sut.InitializeAsync(CancellationToken.None);

        // Act
        await _sut.TogglePurchasedCommand.ExecuteAsync(item);

        // Assert — the local item is updated via item.TogglePurchased()
        item.IsPurchased.Should().BeTrue();
    }

    [Fact]
    public async Task TogglePurchasedCommand_Item_CallsRepositoryToggle()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Pear");
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([item]);
        _repo.Setup(r => r.TogglePurchasedAsync(item.Id, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        await _sut.InitializeAsync(CancellationToken.None);

        // Act
        await _sut.TogglePurchasedCommand.ExecuteAsync(item);

        // Assert
        _repo.Verify(r => r.TogglePurchasedAsync(item.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── ClearPurchasedCommand ─────────────────────────────────────────────────

    [Fact]
    public async Task ClearPurchasedCommand_RemovesPurchasedItems_LeavesUnpurchased()
    {
        // Arrange
        ShoppingItem purchased = ShoppingItem.Create("Bread");
        purchased.TogglePurchased();                         // → IsPurchased = true
        ShoppingItem pending = ShoppingItem.Create("Milk"); // → IsPurchased = false

        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([purchased, pending]);
        _repo.Setup(r => r.DeleteAsync(purchased.Id, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        await _sut.InitializeAsync(CancellationToken.None);

        // Act
        await _sut.ClearPurchasedCommand.ExecuteAsync(null);

        // Assert
        _sut.Items.Should().ContainSingle(x => x.Id == pending.Id);
    }

    [Fact]
    public async Task ClearPurchasedCommand_OnlyCallsDeleteForPurchasedItems()
    {
        // Arrange
        ShoppingItem purchased = ShoppingItem.Create("Butter");
        purchased.TogglePurchased();
        ShoppingItem pending = ShoppingItem.Create("Flour");

        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([purchased, pending]);
        _repo.Setup(r => r.DeleteAsync(purchased.Id, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        await _sut.InitializeAsync(CancellationToken.None);

        // Act
        await _sut.ClearPurchasedCommand.ExecuteAsync(null);

        // Assert — pending item must NOT be deleted
        _repo.Verify(r => r.DeleteAsync(pending.Id, It.IsAny<CancellationToken>()), Times.Never);
        _repo.Verify(r => r.DeleteAsync(purchased.Id, It.IsAny<CancellationToken>()), Times.Once);
    }
}
