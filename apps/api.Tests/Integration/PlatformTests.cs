using System.Net;
using GroceryList.Api.Tests.Infrastructure;

namespace GroceryList.Api.Tests.Integration;

/// <summary>Health checks and the X-Request-Id middleware.</summary>
public class PlatformTests(ApiFixture api) : ApiTest(api)
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_checks_are_healthy(string path)
    {
        var response = await Api.AnonymousClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task A_safe_incoming_request_id_is_echoed()
    {
        var response = await SendWithRequestIdAsync("/health/live", "bff-1234.abc:def_ghi");

        Assert.Equal("bff-1234.abc:def_ghi", RequestIdOf(response));
    }

    [Theory]
    [InlineData("has spaces")]
    [InlineData("semi;colon")]
    [InlineData("")]
    public async Task An_unsafe_or_empty_incoming_request_id_is_replaced_with_a_guid(string incoming)
    {
        var response = await SendWithRequestIdAsync("/health/live", incoming);

        Assert.True(Guid.TryParse(RequestIdOf(response), out _));
    }

    [Fact]
    public async Task An_incoming_request_id_over_128_characters_is_replaced()
    {
        var response = await SendWithRequestIdAsync("/health/live", new string('a', 129));

        Assert.True(Guid.TryParse(RequestIdOf(response), out _));
    }

    [Fact]
    public async Task A_request_without_an_id_gets_one()
    {
        var response = await Api.AnonymousClient().GetAsync("/health/live", Ct);

        Assert.True(Guid.TryParse(RequestIdOf(response), out _));
    }

    [Fact]
    public async Task A_404_keeps_the_request_id()
    {
        var (userId, _) = await NewUserAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, $"/lists/{Guid.CreateVersion7()}");
        request.Headers.Add(RequestId.Header, "req-404");

        var response = await Api.ClientFor(userId).SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("req-404", RequestIdOf(response));
    }

    [Fact]
    public async Task A_500_keeps_the_request_id()
    {
        // UseExceptionHandler clears headers before writing the 500 body (fixed in PR #3).
        var response = await SendWithRequestIdAsync(TestEndpoints.Throw, "req-500");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("req-500", RequestIdOf(response));
    }

    private Task<HttpResponseMessage> SendWithRequestIdAsync(string path, string requestId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation(RequestId.Header, requestId);
        return Api.AnonymousClient().SendAsync(request, Ct);
    }

    private static string? RequestIdOf(HttpResponseMessage response) =>
        response.Headers.TryGetValues(RequestId.Header, out var values) ? values.Single() : null;
}
