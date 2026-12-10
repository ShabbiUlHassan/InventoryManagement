namespace InventoryManagement.UnitTests.Application.Validators;

using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.Validators;
using FluentAssertions;
using Xunit;
using InventoryManagement.Application.StockMovements.DTOs;

public class CreateProductRequestValidatorTests
{
    private readonly CreateProductRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_Passes()
    {
        // Arrange
        var request = new CreateProductRequest("TEST-001", "Test Product", "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_EmptySku_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("", "Test Product", "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("SKU is required"));
    }

    [Fact]
    public void Validate_WhitespaceSku_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("   ", "Test Product", "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("SKU is required"));
    }

    [Fact]
    public void Validate_SkuTooLong_Fails()
    {
        // Arrange
        var request = new CreateProductRequest(new string('A', 51), "Test Product", "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("50 characters"));
    }

    [Fact]
    public void Validate_SkuInvalidCharacters_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("test-001", "Test Product", "Description", 5); // lowercase

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("uppercase letters, numbers, and hyphens"));
    }

    [Fact]
    public void Validate_SkuWithSpecialChars_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("TEST@001", "Test Product", "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("uppercase letters, numbers, and hyphens"));
    }

    [Fact]
    public void Validate_ValidSkuPatterns_Pass()
    {
        // Arrange
        var validSkus = new[] { "ABC", "ABC-123", "A1B2C3", "TEST-001-A" };

        // Act & Assert
        foreach (var sku in validSkus)
        {
            var request = new CreateProductRequest(sku, "Test Product", "Description", 5);
            var result = _validator.Validate(request);
            result.IsValid.Should().BeTrue($"SKU '{sku}' should be valid");
        }
    }

    [Fact]
    public void Validate_EmptyName_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("TEST-001", "", "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Name is required"));
    }

    [Fact]
    public void Validate_NameTooLong_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("TEST-001", new string('A', 201), "Description", 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("200 characters"));
    }

    [Fact]
    public void Validate_DescriptionTooLong_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("TEST-001", "Test Product", new string('A', 1001), 5);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("1000 characters"));
    }

    [Fact]
    public void Validate_NegativeReorderLevel_Fails()
    {
        // Arrange
        var request = new CreateProductRequest("TEST-001", "Test Product", "Description", -1);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("cannot be negative"));
    }

    [Fact]
    public void Validate_ZeroReorderLevel_Passes()
    {
        // Arrange
        var request = new CreateProductRequest("TEST-001", "Test Product", "Description", 0);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}

public class UpdateProductRequestValidatorTests
{
    private readonly UpdateProductRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_Passes()
    {
        // Arrange
        var request = new UpdateProductRequest(1, "Test Product", "Description", 5, true, new byte[] { 1, 2, 3 });

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ZeroId_Fails()
    {
        // Arrange
        var request = new UpdateProductRequest(0, "Test Product", "Description", 5, true, new byte[] { 1, 2, 3 });

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Invalid product ID"));
    }

    [Fact]
    public void Validate_NegativeId_Fails()
    {
        // Arrange
        var request = new UpdateProductRequest(-1, "Test Product", "Description", 5, true, new byte[] { 1, 2, 3 });

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Invalid product ID"));
    }

    [Fact]
    public void Validate_EmptyName_Fails()
    {
        // Arrange
        var request = new UpdateProductRequest(1, "", "Description", 5, true, new byte[] { 1, 2, 3 });

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Name is required"));
    }

    [Fact]
    public void Validate_NullRowVersion_Fails()
    {
        // Arrange
        var request = new UpdateProductRequest(1, "Test Product", "Description", 5, true, null!);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Concurrency token is required"));
    }
}

public class RecordStockMovementRequestValidatorTests
{
    private readonly RecordStockMovementRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidInRequest_Passes()
    {
        // Arrange
        var request = new RecordStockMovementRequest(1, InventoryManagement.Domain.Enums.MovementType.In, 10, "Note");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ValidOutRequest_Passes()
    {
        // Arrange
        var request = new RecordStockMovementRequest(1, InventoryManagement.Domain.Enums.MovementType.Out, 5, "Note");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ZeroProductId_Fails()
    {
        // Arrange
        var request = new RecordStockMovementRequest(0, InventoryManagement.Domain.Enums.MovementType.In, 10, "Note");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Invalid product ID"));
    }

    [Fact]
    public void Validate_ZeroQuantity_Fails()
    {
        // Arrange
        var request = new RecordStockMovementRequest(1, InventoryManagement.Domain.Enums.MovementType.In, 0, "Note");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("positive integer"));
    }

    [Fact]
    public void Validate_NegativeQuantity_Fails()
    {
        // Arrange
        var request = new RecordStockMovementRequest(1, InventoryManagement.Domain.Enums.MovementType.In, -1, "Note");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("positive integer"));
    }

    [Fact]
    public void Validate_NoteTooLong_Fails()
    {
        // Arrange
        var request = new RecordStockMovementRequest(1, InventoryManagement.Domain.Enums.MovementType.In, 10, new string('A', 501));

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("500 characters"));
    }

    [Fact]
    public void Validate_InvalidMovementType_Fails()
    {
        // Arrange
        var request = new RecordStockMovementRequest(1, (InventoryManagement.Domain.Enums.MovementType)99, 10, "Note");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Invalid movement type"));
    }
}