using Microsoft.Extensions.Logging;
using Moq;
using Product_API.Services;
using Product_API.Interfaces.Repositories;
using Product_API.Interfaces.Services;
using Xunit;
using Product_API.Models;
using Product_API.DTOs.Responses;
using Product_API.DTOs.Requests;
using Product_API.Exceptions;

namespace Product_API.UnitTests.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _repoMock;
    private readonly Mock<IProductCacheService> _cacheMock;
    private readonly Mock<ILogger<ProductService>> _loggerMock;

    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _repoMock = new Mock<IProductRepository>();
        _cacheMock = new Mock<IProductCacheService>();
        _loggerMock = new Mock<ILogger<ProductService>>();

        _service = new ProductService(
            _repoMock.Object,
            _cacheMock.Object,
            _loggerMock.Object
        );
    }

    [Fact]
    public async Task GetProductByProductIdAsync_WhenProductExists_ReturnsProductResponse()
    {
        // Arrange
        var product = new Product
        {
            ProductId = "2026-0001",
            ProductName = "Laptop",
            Category = "Electronics",
            Quantity = 10,
            Version = 1,
            State = ProductState.Draft
        };

        _repoMock
            .Setup(repo => repo.GetProductByProductIdAsync("2026-0001"))
            .ReturnsAsync(product);

        // Act
        GetProductResponse result =
            await _service.GetProductByProductIdAsync("2026-0001");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("2026-0001", result.ProductId);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("Electronics", result.Category);
        Assert.Equal(10, result.Quantity);

        _repoMock.Verify(
            repo => repo.GetProductByProductIdAsync("2026-0001"),
            Times.Once);
    }

    [Fact]
    public async Task GetProductByProductIdAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        _repoMock
            .Setup(repo => repo.GetProductByProductIdAsync("2026-9999"))
            .ReturnsAsync((Product?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(() => _service.GetProductByProductIdAsync("2026-9999"));

        Assert.Equal("Product 2026-9999 was not found.", exception.Message);


    }

    [Fact]
    public async Task CreateAsync_WhenNoPreviousProductExists_GeneratesFirstProductId()
    {
        // Arrange
        var request = new CreateProductRequest
        {
            ProductName = "Laptop",
            Category = "Electronics",
            Quantity = 10
        };

        _repoMock
            .Setup(repo => repo.GetLatestProductIdAsync(It.IsAny<int>()))
            .ReturnsAsync((string?)null);

        _repoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product product) =>
            {
                product.Id = 1;
                return product;
            });

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.Equal($"{DateTime.UtcNow.Year}-0001", result.ProductId);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("Electronics", result.Category);
        Assert.Equal(10, result.Quantity);
        Assert.Equal(1, result.Version);
        Assert.Equal(ProductState.Draft, result.State);
    }
    [Fact]
    public async Task CreateAsync_WhenPreviousProductExists_GeneratesNextProductId()
    {
        // Arrange
        var request = new CreateProductRequest
        {
            ProductName = "Monitor",
            Category = "Electronics",
            Quantity = 5
        };

        int currentYear = DateTime.UtcNow.Year;

        _repoMock
            .Setup(repo => repo.GetLatestProductIdAsync(currentYear))
            .ReturnsAsync($"{currentYear}-0005");

        _repoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product product) =>
            {
                product.Id = 2;
                return product;
            });

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.Equal($"{currentYear}-0006", result.ProductId);

        _repoMock.Verify(repo =>
        repo.CreateAsync(It.Is<Product>(product =>
            product.ProductId == $"{currentYear}-0006" &&
            product.ProductName == "Monitor" &&
            product.Category == "Electronics" &&
            product.Quantity == 5 &&
            product.Version == 1 &&
            product.State == ProductState.Draft
        )),
        Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductExistsAndIsDraft_UpdatesProduct()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            ProductId = "2026-0001",
            ProductName = "Laptop",
            Category = "Electronics",
            Quantity = 10,
            Version = 1,
            State = ProductState.Draft
        };

        var request = new UpdateProductRequest
        {
            ProductName = "Gaming Laptop",
            Quantity = 15,
            Category = "Computers"
        };

        _repoMock
            .Setup(repo => repo.GetProductByProductIdAsync("2026-0001"))
            .ReturnsAsync(product);

        _repoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.UpdateAsync("2026-0001", request);

        // Assert
        Assert.Equal("Gaming Laptop", result.ProductName);
        Assert.Equal("Computers", result.Category);
        Assert.Equal(15, result.Quantity);

        _repoMock.Verify(
            repo => repo.UpdateAsync(It.IsAny<Product>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _repoMock
            .Setup(repo => repo.GetProductByProductIdAsync("2026-9999"))
            .ReturnsAsync((Product?)null);

        var request = new UpdateProductRequest
        {
            ProductName = "Gaming Laptop"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UpdateAsync("2026-9999", request)
        );

        Assert.Equal("Product 2026-9999 was not found.", exception.Message);

        _repoMock.Verify(
            repo => repo.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductIsNotDraft_ThrowsConflictException()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            ProductId = "2026-0001",
            ProductName = "Laptop",
            Category = "Electronics",
            Quantity = 10,
            Version = 1,
            State = ProductState.Archived
        };

        _repoMock
            .Setup(repo => repo.GetProductByProductIdAsync("2026-0001"))
            .ReturnsAsync(product);

        var request = new UpdateProductRequest
        {
            ProductName = "Gaming Laptop"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ConflictException>(
            () => _service.UpdateAsync("2026-0001", request)
        );

        Assert.Equal("Only products in Draft state can be updated.", exception.Message);

        _repoMock.Verify(
            repo => repo.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenAllFieldsAreNull_ThrowsBadRequestException()
    {
        // Arrange
        var request = new UpdateProductRequest
        {
            ProductName = null,
            Category = null,
            Quantity = null
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<BadRequestException>(
            () => _service.UpdateAsync("2026-0001", request)
        );

        Assert.Equal("At least one field must be provided for update.", exception.Message);

        _repoMock.Verify(
        repo => repo.GetProductByProductIdAsync(It.IsAny<string>()),
        Times.Never);

        _repoMock.Verify(
            repo => repo.UpdateAsync(It.IsAny<Product>()),
            Times.Never);

    }

    [Fact]
    public async Task GetAllProductsAsync_ReturnsAllProducts()
    {
        // Arrange
        var products = new List<Product>
    {
        new Product
        {
            Id = 1,
            ProductId = "2026-0001",
            ProductName = "Laptop",
            Category = "Electronics",
            Quantity = 10
        },
        new Product
        {
            Id = 2,
            ProductId = "2026-0002",
            ProductName = "Monitor",
            Category = "Electronics",
            Quantity = 5
        }
    };

        _repoMock
            .Setup(repo => repo.GetAllProductsAsync())
            .ReturnsAsync(products);

        // Act
        var result = await _service.GetAllProductsAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Laptop", result[0].ProductName);
        Assert.Equal("Monitor", result[1].ProductName);

        _repoMock.Verify(
            repo => repo.GetAllProductsAsync(),
            Times.Once);
    }
    [Fact]
    public async Task SearchProductByNameAsync_ReturnsMatchingProducts()
    {
        // Arrange
        var products = new List<Product>
    {
        new Product
        {
            Id = 1,
            ProductId = "2026-0001",
            ProductName = "Laptop",
            Category = "Electronics",
            Quantity = 10
        }
    };

        _repoMock
            .Setup(repo => repo.SearchProductByNameAsync("Laptop"))
            .ReturnsAsync(products);

        // Act
        var result = await _service.SearchProductByNameAsync("Laptop");

        // Assert
        Assert.Single(result);
        Assert.Equal("Laptop", result[0].ProductName);

        _repoMock.Verify(
            repo => repo.SearchProductByNameAsync("Laptop"),
            Times.Once);
    }
    [Fact]
    public async Task DeleteProductAsync_WhenProductIsDeleted_ReturnsTrue()
    {
        // Arrange
        _repoMock
            .Setup(repo => repo.DeleteProductAsync(1))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteProductAsync(1);

        // Assert
        Assert.True(result);

        _repoMock.Verify(
            repo => repo.DeleteProductAsync(1),
            Times.Once);
    }

    [Fact]
    public async Task DeleteProductAsync_WhenProductIsNotDeleted_ReturnsFalse()
    {
        // Arrange
        _repoMock
            .Setup(repo => repo.DeleteProductAsync(999))
            .ReturnsAsync(false);

        // Act
        var result = await _service.DeleteProductAsync(999);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task GetProductsAsync_ReturnsPagedProducts()
    {
        // Arrange
        var pagedResponse = new PagedResponse<Product>
        {
            TotalCount = 100,
            PageNumber = 1,
            PageSize = 10,
            Data = new List<Product>
            {
                new Product
                {
                    Id = 1,
                    ProductId = "2026-0001",
                    ProductName = "Laptop",
                    Category = "Electronics",
                    Quantity = 10
                },
                new Product
                {
                    Id = 2,
                    ProductId = "2026-0002",
                    ProductName = "Monitor",
                    Category = "Electronics",
                    Quantity = 5
                }
            }
        };

        _repoMock
            .Setup(repo => repo.GetProductsAsync(1, 10, "Electronics"))
            .ReturnsAsync(pagedResponse);

        // Act
        var result = await _service.GetProductsAsync(1, 10, "Electronics");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(100, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(2, result.Data.Count);
        Assert.Equal("Laptop", result.Data[0].ProductName);

        _repoMock.Verify(
            repo => repo.GetProductsAsync(1, 10, "Electronics"),
            Times.Once);
    }

    [Fact]
    public async Task DeleteProduct_WhenCalled_ShouldPassCorrectIdToRepository()
    {
        // Arrange
        int productId = 10;

        _repoMock
            .Setup(repo => repo.DeleteProductAsync(It.IsAny<int>()))
            .ReturnsAsync(true);

        // Act
        await _service.DeleteProductAsync(productId);

        // Assert
        _repoMock.Verify(
            repo => repo.DeleteProductAsync(
                It.Is<int>(id => id == productId)),
            Times.Once);
    }

    [Fact]
    public async Task DeleteProduct_ShouldCaptureProductIdAndHandleRepositoryException()
    {
        // Arrange
        int capturedId = 0;

        _repoMock
            .Setup(repo => repo.DeleteProductAsync(It.IsAny<int>()))
            .Callback<int>(id => capturedId = id)
            .ThrowsAsync(new Exception("Database unavailable"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(
            () => _service.DeleteProductAsync(25));

        Assert.Equal(25, capturedId);
        Assert.Equal("Database unavailable", exception.Message);

        _repoMock.Verify(
            repo => repo.DeleteProductAsync(25),
            Times.Once);
    }
}