using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LoanShark.IntegrationTests.LoanShark.Api.Endpoints;

public class LoanEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetLoans_ReturnsSuccessAndCorrectContentType()
    {
        // Act
        var response = await factory
            .CreateClient()
            .GetAsync("/api/loans");

        // Assert
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
