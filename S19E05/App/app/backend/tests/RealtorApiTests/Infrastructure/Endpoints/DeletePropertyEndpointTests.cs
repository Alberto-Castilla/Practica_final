using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RealtorApi.Domain.Properties;
using RealtorApi.Infrastructure.Persistence;
using RealtorApiTests.Infrastructure;

namespace RealtorApiTests.Infrastructure.Endpoints;

public sealed class DeletePropertyEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public DeletePropertyEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Delete_Returns204WithoutBody_AndRemovesPropertyFromCatalog()
    {
        var property = await AddPropertyAsync();

        var response = await _client.DeleteAsync($"/api/properties/{property.Id:D}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        var detailResponse = await _client.GetAsync($"/api/properties/{property.Id:D}");
        Assert.Equal(HttpStatusCode.NotFound, detailResponse.StatusCode);

        var listResponse = await _client.GetAsync("/api/properties?page=1&pageSize=100");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        using var listPayload = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        var items = listPayload.RootElement.GetProperty("items");
        Assert.DoesNotContain(items.EnumerateArray(), item => item.GetProperty("id").GetGuid() == property.Id);
    }

    [Fact]
    public async Task Delete_Returns404_WhenPropertyDoesNotExist()
    {
        var response = await _client.DeleteAsync($"/api/properties/{Guid.NewGuid():D}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Delete_Returns400_WhenIdIsInvalid()
    {
        var response = await _client.DeleteAsync("/api/properties/not-a-uuid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Delete_Returns404_WhenPropertyWasAlreadyDeleted()
    {
        var property = await AddPropertyAsync();

        var firstResponse = await _client.DeleteAsync($"/api/properties/{property.Id:D}");
        var secondResponse = await _client.DeleteAsync($"/api/properties/{property.Id:D}");

        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_LeavesOtherPropertiesUnchanged()
    {
        var propertyToDelete = await AddPropertyAsync();
        var propertyToKeep = await AddPropertyAsync();

        var deleteResponse = await _client.DeleteAsync($"/api/properties/{propertyToDelete.Id:D}");
        var retainedResponse = await _client.GetAsync($"/api/properties/{propertyToKeep.Id:D}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retainedResponse.StatusCode);

        using var retainedPayload = JsonDocument.Parse(await retainedResponse.Content.ReadAsStringAsync());
        Assert.Equal(propertyToKeep.Title, retainedPayload.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Delete_ConcurrentRequests_ReturnAtMostOneSuccessAndOneNotFound()
    {
        var property = await AddPropertyAsync();
        using var secondClient = _factory.CreateClient();

        var firstDelete = _client.DeleteAsync($"/api/properties/{property.Id:D}");
        var secondDelete = secondClient.DeleteAsync($"/api/properties/{property.Id:D}");
        var responses = await Task.WhenAll(firstDelete, secondDelete);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NotFound);
    }

    private async Task<Property> AddPropertyAsync()
    {
        var property = new Property
        {
            Id = Guid.NewGuid(),
            Title = $"Delete test {Guid.NewGuid():N}",
            Description = "Property created for delete endpoint testing.",
            Address = "100 Test Avenue",
            Price = 125000,
            Status = PropertyStatusValue.Available,
            BedroomCount = 2,
            BathroomCount = 1,
            AreaSquareMeters = 90,
            ImageUrl = "/assets/properties/delete-test.jpg",
            CreatedAt = DateTimeOffset.UtcNow
        };

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Properties.Add(property);
        await dbContext.SaveChangesAsync();

        return property;
    }
}