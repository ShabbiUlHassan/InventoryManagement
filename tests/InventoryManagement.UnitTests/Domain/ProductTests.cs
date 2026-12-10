namespace InventoryManagement.UnitTests.Domain;

using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using InventoryManagement.Domain.Exceptions;
using FluentAssertions;
using Xunit;

public class ProductTests
{
    [Fact]
    public void Create_ValidInput_Succeeds()
    {
        // Act
        var product = new Product("TEST-001", "Test Product", "Description", 5);

        // Assert
        product.Should().NotBeNull();
        product.Sku.Should().Be("TEST-001");
        product.Name.Should().Be("Test Product");
        product.Description.Should().Be("Description");
        product.ReorderLevel.Should().Be(5);
        product.IsActive.Should().BeTrue();
        product.StockRevision.Should().Be(1);
        product.CreatedUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        product.UpdatedUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Create_EmptySku_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => new Product("", "Test Product", null, 0);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*SKU is required*");
    }

    [Fact]
    public void Create_WhitespaceSku_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => new Product("   ", "Test Product", null, 0);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*SKU is required*");
    }

    [Fact]
    public void Create_EmptyName_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => new Product("TEST-001", "", null, 0);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Name is required*");
    }

    [Fact]
    public void Create_WhitespaceName_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => new Product("TEST-001", "   ", null, 0);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Name is required*");
    }

    [Fact]
    public void Create_NegativeReorderLevel_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => new Product("TEST-001", "Test Product", null, -1);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Reorder level cannot be negative*");
    }

    [Fact]
    public void Create_NormalizesSku_TrimsAndUppercases()
    {
        // Act
        var product = new Product("  test-001  ", "Test Product", null, 0);

        // Assert
        product.Sku.Should().Be("TEST-001");
    }

    [Fact]
    public void UpdateDetails_ValidInput_Succeeds()
    {
        // Arrange
        var product = new Product("TEST-001", "Original Name", "Original Description", 5);
        var originalUpdatedUtc = product.UpdatedUtc;

        // Act
        Task.Delay(10).Wait(); // Ensure timestamp difference
        product.UpdateDetails("Updated Name", "Updated Description", 10);

        // Assert
        product.Name.Should().Be("Updated Name");
        product.Description.Should().Be("Updated Description");
        product.ReorderLevel.Should().Be(10);
        product.UpdatedUtc.Should().BeAfter(originalUpdatedUtc);
    }

    [Fact]
    public void UpdateDetails_EmptyName_ThrowsArgumentException()
    {
        // Arrange
        var product = new Product("TEST-001", "Original Name", null, 5);

        // Act & Assert
        var act = () => product.UpdateDetails("", "Description", 5);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Name is required*");
    }

    [Fact]
    public void UpdateDetails_NegativeReorderLevel_ThrowsArgumentException()
    {
        // Arrange
        var product = new Product("TEST-001", "Original Name", null, 5);

        // Act & Assert
        var act = () => product.UpdateDetails("Name", "Description", -1);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Reorder level cannot be negative*");
    }

    [Fact]
    public void UpdateDetails_DeactivatedProduct_ThrowsInvalidOperationException()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        product.Deactivate();

        // Act & Assert
        var act = () => product.UpdateDetails("Name", "Description", 5);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot update a deactivated product*");
    }

    [Fact]
    public void Deactivate_ActiveProduct_Succeeds()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        var originalUpdatedUtc = product.UpdatedUtc;

        // Act
        Task.Delay(10).Wait();
        product.Deactivate();

        // Assert
        product.IsActive.Should().BeFalse();
        product.UpdatedUtc.Should().BeAfter(originalUpdatedUtc);
    }

    [Fact]
    public void Deactivate_AlreadyDeactivated_ThrowsInvalidOperationException()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        product.Deactivate();

        // Act & Assert
        var act = () => product.Deactivate();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Product is already deactivated*");
    }

    [Fact]
    public void Activate_DeactivatedProduct_Succeeds()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        product.Deactivate();
        var originalUpdatedUtc = product.UpdatedUtc;

        // Act
        Task.Delay(10).Wait();
        product.Activate();

        // Assert
        product.IsActive.Should().BeTrue();
        product.UpdatedUtc.Should().BeAfter(originalUpdatedUtc);
    }

    [Fact]
    public void Activate_AlreadyActive_ThrowsInvalidOperationException()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);

        // Act & Assert
        var act = () => product.Activate();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Product is already active*");
    }

    [Fact]
    public void IncrementStockRevision_Increments()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        var originalRevision = product.StockRevision;
        var originalUpdatedUtc = product.UpdatedUtc;

        // Act
        Task.Delay(10).Wait();
        product.IncrementStockRevision();

        // Assert
        product.StockRevision.Should().Be(originalRevision + 1);
        product.UpdatedUtc.Should().BeAfter(originalUpdatedUtc);
    }

    [Fact]
    public void SkuEquals_CaseInsensitiveMatch_ReturnsTrue()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);

        // Act & Assert
        product.SkuEquals("test-001").Should().BeTrue();
        product.SkuEquals("Test-001").Should().BeTrue();
        product.SkuEquals("TEST-001").Should().BeTrue();
    }

    [Fact]
    public void SkuEquals_DifferentSku_ReturnsFalse()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);

        // Act & Assert
        product.SkuEquals("OTHER-001").Should().BeFalse();
    }

    [Fact]
    public void IsBelowReorderLevel_StockBelow_ReturnsTrue()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 10);

        // Act & Assert
        product.IsBelowReorderLevel(5).Should().BeTrue();
    }

    [Fact]
    public void IsBelowReorderLevel_StockAtReorder_ReturnsTrue()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 10);

        // Act & Assert
        product.IsBelowReorderLevel(10).Should().BeTrue();
    }

    [Fact]
    public void IsBelowReorderLevel_StockAbove_ReturnsFalse()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 10);

        // Act & Assert
        product.IsBelowReorderLevel(15).Should().BeFalse();
    }
}

public class StockMovementTests
{
    [Fact]
    public void Create_ValidInput_Succeeds()
    {
        // Act
        var movement = StockMovement.Create(1, MovementType.In, 10, "Initial stock");

        // Assert
        movement.Should().NotBeNull();
        movement.ProductId.Should().Be(1);
        movement.Type.Should().Be(MovementType.In);
        movement.Quantity.Should().Be(10);
        movement.Note.Should().Be("Initial stock");
        movement.CreatedUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Create_ZeroQuantity_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => StockMovement.Create(1, MovementType.In, 0, "Note");
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    [Fact]
    public void Create_NegativeQuantity_ThrowsArgumentException()
    {
        // Act & Assert
        var act = () => StockMovement.Create(1, MovementType.In, -1, "Note");
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    [Fact]
    public void Create_TrimsNote()
    {
        // Act
        var movement = StockMovement.Create(1, MovementType.In, 10, "  Note with spaces  ");

        // Assert
        movement.Note.Should().Be("Note with spaces");
    }

    [Fact]
    public void Create_NullNote_StaysNull()
    {
        // Act
        var movement = StockMovement.Create(1, MovementType.In, 10, null);

        // Assert
        movement.Note.Should().BeNull();
    }

    [Fact]
    public void IsIn_MovementTypeIn_ReturnsTrue()
    {
        // Arrange
        var movement = StockMovement.Create(1, MovementType.In, 10, null);

        // Assert
        movement.IsIn.Should().BeTrue();
        movement.IsOut.Should().BeFalse();
    }

    [Fact]
    public void IsOut_MovementTypeOut_ReturnsTrue()
    {
        // Arrange
        var movement = StockMovement.Create(1, MovementType.Out, 10, null);

        // Assert
        movement.IsOut.Should().BeTrue();
        movement.IsIn.Should().BeFalse();
    }

    [Fact]
    public void StockDelta_InMovement_ReturnsPositive()
    {
        // Arrange
        var movement = StockMovement.Create(1, MovementType.In, 10, null);

        // Assert
        movement.StockDelta.Should().Be(10);
    }

    [Fact]
    public void StockDelta_OutMovement_ReturnsNegative()
    {
        // Arrange
        var movement = StockMovement.Create(1, MovementType.Out, 10, null);

        // Assert
        movement.StockDelta.Should().Be(-10);
    }
}

public class MovementTypeTests
{
    [Fact]
    public void Values_AreCorrect()
    {
        // Assert
        ((byte)MovementType.In).Should().Be(1);
        ((byte)MovementType.Out).Should().Be(2);
    }

    [Fact]
    public void CanConvertToByte()
    {
        // Arrange
        MovementType type = MovementType.In;

        // Act
        byte value = (byte)type;

        // Assert
        value.Should().Be(1);
    }
}