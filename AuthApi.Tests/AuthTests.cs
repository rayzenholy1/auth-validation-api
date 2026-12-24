using System.Net.Http.Json;
using System.Text.Json;
using AuthApi;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class AuthTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly HttpClient client;
    private readonly string name = "test_" + Guid.NewGuid().ToString("N")[..10];
    private const string Password = "Testing123";
    private string Email => name + "@example.org";

    public AuthTests(WebApplicationFactory<Program> server)
    {
        client = server.WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Auth", $"Data Source={name}.db")).CreateClient();
        client.BaseAddress = new Uri("http://localhost/api/auth/");
    }

    public void Dispose() => client.Dispose();

    private Task<HttpResponseMessage> Register() => client.PostAsJsonAsync("register",
        new { email = Email, userName = name, age = 19, password = Password, confirmPassword = Password });

    private static async Task Problem(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, json.GetProperty("status").GetInt32());
        foreach (var key in new[] { "traceId", "title", "instance", "type" })
            Assert.False(string.IsNullOrEmpty(json.GetProperty(key).GetString()));
    }

    [Theory]
    [InlineData("invalid", Password, Password, 19, "guest")]
    [InlineData("a@test.org", "short", "short", 19, "guest")]
    [InlineData("a@test.org", Password, "different", 19, "guest")]
    [InlineData("a@test.org", Password, Password, 12, "guest")]
    [InlineData("a@test.org", Password, Password, 121, "guest")]
    [InlineData("a@test.org", Password, Password, 18, "bad name")]
    public async Task InvalidRegistration(string email, string password, string confirmPassword, int age, string userName)
    {
        await Problem(await client.PostAsJsonAsync("register", new { email, password, confirmPassword, age, userName }), 400);
    }

    [Fact]
    public async Task DuplicateAndWrongPassword()
    {
        var response = await Register();
        Assert.Equal(201, (int)response.StatusCode);
        var account = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(name, account.GetProperty("userName").GetString());
        Assert.Equal(Email, account.GetProperty("email").GetString());
        Assert.True(account.TryGetProperty("id", out _));
        await Problem(await Register(), 409);
        await Problem(await client.PostAsJsonAsync("login", new { email = Email, password = "wrong" }), 401);
    }

    private async Task<TokenPair> Login()
    {
        var response = await client.PostAsJsonAsync("login", new { email = Email, password = Password });
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<TokenPair>())!;
    }

    private Task<HttpResponseMessage> Refresh(TokenPair pair) =>
        client.PostAsJsonAsync("refresh", new { pair.RefreshToken });

    [Fact]
    public async Task ProfileAndSingleUseRefresh()
    {
        var spec = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        Assert.Equal(6, spec.GetProperty("paths").EnumerateObject().Count());
        await Problem(await client.GetAsync("me"), 401);
        (await Register()).EnsureSuccessStatusCode();
        var pair = await Login();
        Assert.Equal(3600, pair.ExpiresIn);
        client.DefaultRequestHeaders.Authorization = new("Bearer", pair.AccessToken);
        var profile = await client.GetFromJsonAsync<JsonElement>("me");
        Assert.Equal(Email, profile.GetProperty("email").GetString());
        var next = await (await Refresh(pair)).Content.ReadFromJsonAsync<TokenPair>();
        Assert.NotEqual(pair.RefreshToken, next!.RefreshToken);
        await Problem(await Refresh(pair), 401);
        (await client.PostAsJsonAsync("revoke", new { next.RefreshToken })).EnsureSuccessStatusCode();
        await Problem(await Refresh(next), 401);
        await Problem(await client.PostAsJsonAsync("revoke", new { next.RefreshToken }), 404);
    }

    [Fact]
    public async Task RevokeAllEndsBothSessions()
    {
        (await Register()).EnsureSuccessStatusCode();
        var first = await Login();
        var second = await Login();
        client.DefaultRequestHeaders.Authorization = new("Bearer", first.AccessToken);
        (await client.PostAsync("revoke-all", null)).EnsureSuccessStatusCode();
        await Problem(await Refresh(first), 401);
        await Problem(await Refresh(second), 401);
    }
}
