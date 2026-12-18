
using Xunit;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.Net.Http.Json;
using Product_API.DTOs.Responses;

namespace Product_API.UnitTests.IntegrationTests;

public class ProductApiTests : IClassFixture<ProductApiFactory>
{
    private readonly HttpClient _client;

    public ProductApiTests(ProductApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static string GenerateJwtToken()
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                "ThisIsATestSecretKeyThatIsLongEnoughForHmacSha256!"
            )
        );

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256
        );

        var token = new JwtSecurityToken(
            issuer: "ProductApiTests",
            audience: "ProductApiTestClients",
            claims: new[]
            {
            new Claim(ClaimTypes.Name, "TestUser")
            },
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task GetAllProducts_WithoutToken_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/product");

        // Assert
        Assert.Equal(
            System.Net.HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAllProducts_WithValidToken_ReturnsOk()
    {
        // Arrange
        var token = GenerateJwtToken();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/product");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidProductRequests))]
    public async Task CreateProduct_WithInvalidData_ReturnsBadRequest(
    string productName,
    string category,
    int quantity)
    {
        // Arrange
        var token = GenerateJwtToken();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var request = new
        {
            ProductName = productName,
            Category = category,
            Quantity = quantity
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/product",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    public static IEnumerable<object[]> InvalidProductRequests()
    {
        yield return new object[] { "", "Electronics", 10 };
        yield return new object[] { "Laptop", "", 10 };
        yield return new object[] { "Laptop", "Electronics", -1 };
        yield return new object[] { new string('A', 201), "Electronics", 10 };
        yield return new object[] { "Laptop", new string('A', 101), 10 };
    }

    [Fact]
    public async Task CreateProduct_WithValidData_ReturnsCreated()
    {
        // Arrange
        var token = GenerateJwtToken();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var request = new
        {
            ProductName = "Test Laptop",
            Category = "Electronics",
            Quantity = 10
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/product",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdProduct =
            await response.Content.ReadFromJsonAsync<CreateProductResponse>();

        Assert.NotNull(createdProduct);
        Assert.Equal("Test Laptop", createdProduct.ProductName);
        Assert.Equal("Electronics", createdProduct.Category);
        Assert.Equal(10, createdProduct.Quantity);

        Assert.NotNull(response.Headers.Location);

        // Retrieve the created product using the Location header
        var getResponse = await _client.GetAsync(response.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var retrievedProduct =
            await getResponse.Content.ReadFromJsonAsync<GetProductResponse>();

        Assert.NotNull(retrievedProduct);
        Assert.Equal("Test Laptop", retrievedProduct.ProductName);
        Assert.Equal("Electronics", retrievedProduct.Category);
        Assert.Equal(10, retrievedProduct.Quantity);
    }
}
