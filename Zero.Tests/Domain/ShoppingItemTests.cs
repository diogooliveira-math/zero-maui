using FluentAssertions;
using Xunit;
using Zero.Domain.Entities;

namespace Zero.Tests.Domain;

/// <summary>
/// Tests for <see cref="ShoppingItem"/> domain invariants and behaviour.
/// These run purely in-process — no repository, no MAUI runtime.
/// </summary>
public sealed class ShoppingItemTests
{
    // ── ShoppingItem.Create ───────────────────────────────────────────────────

    [Fact]
    public void Create_ValidName_ReturnsItemWithTrimmedName()
    {
        // Arrange / Act
        ShoppingItem item = ShoppingItem.Create("  Milk  ");

        // Assert
        item.Name.Should().Be("Milk");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_InvalidName_ThrowsArgumentException(string? name)
    {
        // Arrange / Act
        Action act = () => ShoppingItem.Create(name!);

        // Assert
        act.Should().Throw<ArgumentException>()
           .WithParameterName("name");
    }

    [Fact]
    public void Create_NewItem_IsNotPurchased()
    {
        // Arrange / Act
        ShoppingItem item = ShoppingItem.Create("Bread");

        // Assert
        item.IsPurchased.Should().BeFalse();
    }

    [Fact]
    public void Create_NewItem_HasNonEmptyId()
    {
        // Arrange / Act
        ShoppingItem item = ShoppingItem.Create("Eggs");

        // Assert
        item.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void Create_CalledTwice_ProducesDistinctIds()
    {
        // Arrange / Act
        ShoppingItem first  = ShoppingItem.Create("Apple");
        ShoppingItem second = ShoppingItem.Create("Apple");

        // Assert
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public void Create_NewItem_HasRecentCreatedAt()
    {
        // Arrange
        DateTime before = DateTime.UtcNow;

        // Act
        ShoppingItem item = ShoppingItem.Create("Orange");

        // Assert
        item.CreatedAt.Should().BeOnOrAfter(before)
            .And.BeOnOrBefore(DateTime.UtcNow);
    }

    // ── Name setter ───────────────────────────────────────────────────────────

    [Fact]
    public void Name_SetToWhitespace_ThrowsArgumentException()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Butter");

        // Act
        Action act = () => item.Name = "   ";

        // Assert
        act.Should().Throw<ArgumentException>()
           .WithParameterName("value");
    }

    [Fact]
    public void Name_SetToValidValue_TrimsAndStores()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Cheese");

        // Act
        item.Name = "  Cheddar  ";

        // Assert
        item.Name.Should().Be("Cheddar");
    }

    // ── TogglePurchased ───────────────────────────────────────────────────────

    [Fact]
    public void TogglePurchased_WhenNotPurchased_SetsToTrue()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Yogurt");

        // Act
        item.TogglePurchased();

        // Assert
        item.IsPurchased.Should().BeTrue();
    }

    [Fact]
    public void TogglePurchased_WhenPurchased_SetsToFalse()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Cream");
        item.TogglePurchased(); // → true

        // Act
        item.TogglePurchased(); // → false

        // Assert
        item.IsPurchased.Should().BeFalse();
    }

    [Fact]
    public void TogglePurchased_RaisesPropertyChangedForIsPurchased()
    {
        // Arrange
        ShoppingItem item = ShoppingItem.Create("Pasta");
        string? raisedPropertyName = null;
        item.PropertyChanged += (_, e) => raisedPropertyName = e.PropertyName;

        // Act
        item.TogglePurchased();

        // Assert
        raisedPropertyName.Should().Be(nameof(ShoppingItem.IsPurchased));
    }

    [Fact]
    public void IsPurchased_SetToSameValue_DoesNotRaisePropertyChanged()
    {
        // Arrange — item starts as not purchased
        ShoppingItem item = ShoppingItem.Create("Rice");
        bool raised = false;
        item.PropertyChanged += (_, _) => raised = true;

        // Act — set to the same value (false → false)
        item.IsPurchased = false;

        // Assert — no unnecessary notification
        raised.Should().BeFalse();
    }
}
