namespace InventoryManagement.UnitTests.Application.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.StockMovements.Commands;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Application.StockMovements.Handlers;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;
using Microsoft.Extensions.Logging;

public class RecordStockMovementHandlerTests
{
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly Mock<IStockMovementRepository> _movementRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ILogger<RecordStockMovementHandler>> _loggerMock;
    private readonly RecordStockMovementHandler _handler;

    public RecordStockMovementHandlerTests()
    {
        _productRepositoryMock = new Mock<IProductRepository>();
        _movementRepositoryMock = new Mock<IStockMovementRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _loggerMock = new Mock<ILogger<RecordStockMovementHandler>>();

        _handler = new RecordStockMovementHandler(
            _productRepositoryMock.Object,
            _movementRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ProductNotFound_ReturnsFailure()
    {
        // Arrange
        _productRepositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
            999, MovementType.In, 10, "Test"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
        _unitOfWorkMock.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_InactiveProduct_ReturnsFailure()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        product.Deactivate();

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
            1, MovementType.In, 10, "Test"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("deactivated");
        _unitOfWorkMock.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_InMovement_Succeeds()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        // Use reflection to set Id since it's private setter
        typeof(Product).GetProperty("Id")!.SetValue(product, 1);

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _movementRepositoryMock.Setup(r => r.GetCurrentStockAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
            1, MovementType.In, 10, "Initial stock"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Quantity.Should().Be(10);
        result.Value.Type.Should().Be(MovementType.In);

        _movementRepositoryMock.Verify(r => r.AddAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()), Times.Once);
        _productRepositoryMock.Verify(r => r.Update(It.IsAny<Product>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_OutMovement_AtExactStock_Succeeds()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        typeof(Product).GetProperty("Id")!.SetValue(product, 1);

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _movementRepositoryMock.Setup(r => r.GetCurrentStockAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
            1, MovementType.Out, 10, "Sell all"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Quantity.Should().Be(10);
        result.Value.Type.Should().Be(MovementType.Out);
    }

    [Fact]
    public async Task Handle_OutMovement_ExceedsStock_ReturnsFailure()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        typeof(Product).GetProperty("Id")!.SetValue(product, 1);

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _movementRepositoryMock.Setup(r => r.GetCurrentStockAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
            1, MovementType.Out, 10, "Too much"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Insufficient stock");
        result.Error.Should().Contain("5 units available");
        result.Error.Should().Contain("10");

        _unitOfWorkMock.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _movementRepositoryMock.Verify(r => r.AddAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_OutMovement_ZeroStock_ReturnsFailure()
    {
        // Arrange
        var product = new Product("TEST-001", "Test Product", null, 5);
        typeof(Product).GetProperty("Id")!.SetValue(product, 1);

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _movementRepositoryMock.Setup(r => r.GetCurrentStockAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
            1, MovementType.Out, 1, "Try to sell"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("0 units available");
    }
}