using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WagerLedger.Api.Tests;

public class WalletApiTests : IClassFixture<WagerLedgerApiFactory>
{
    private readonly HttpClient _client;

    public WalletApiTests(WagerLedgerApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Deposit_then_get_balance_reflects_the_deposit()
    {
        var playerId = Guid.NewGuid();

        var post = await _client.PostAsJsonAsync($"/wallets/{playerId}/deposit", new { amount = 100m });
        post.EnsureSuccessStatusCode();
        Assert.Equal(100m, (await Read(post)).GetProperty("data").GetProperty("balance").GetDecimal());

        var get = await _client.GetAsync($"/wallets/{playerId}/balance");
        get.EnsureSuccessStatusCode();
        var data = (await Read(get)).GetProperty("data");
        Assert.Equal(100m, data.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Place_then_settle_a_bet_builds_a_statement()
    {
        var playerId = Guid.NewGuid();
        await _client.PostAsJsonAsync($"/wallets/{playerId}/deposit", new { amount = 100m });

        var betPost = await _client.PostAsJsonAsync($"/wallets/{playerId}/bets", new { stake = 40m });
        betPost.EnsureSuccessStatusCode();
        var betId = (await Read(betPost)).GetProperty("data").GetProperty("betId").GetGuid();

        var settle = await _client.PostAsJsonAsync($"/wallets/{playerId}/bets/{betId}/settle", new { payout = 90m });
        settle.EnsureSuccessStatusCode();
        Assert.Equal(150m, (await Read(settle)).GetProperty("data").GetProperty("balance").GetDecimal());

        var statement = await _client.GetAsync($"/wallets/{playerId}/statement");
        var lines = (await Read(statement)).GetProperty("data");
        Assert.Equal(3, lines.GetArrayLength());
    }

    [Fact]
    public async Task Withdrawing_more_than_the_balance_returns_400_insufficient_funds()
    {
        var playerId = Guid.NewGuid();
        await _client.PostAsJsonAsync($"/wallets/{playerId}/deposit", new { amount = 50m });

        var response = await _client.PostAsJsonAsync($"/wallets/{playerId}/withdraw", new { amount = 80m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await Read(response);
        Assert.False(body.GetProperty("ok").GetBoolean());
        Assert.Equal("insufficient_funds", body.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_non_positive_deposit_returns_400_invalid_amount()
    {
        var playerId = Guid.NewGuid();

        var response = await _client.PostAsJsonAsync($"/wallets/{playerId}/deposit", new { amount = 0m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_amount",
            (await Read(response)).GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Getting_the_balance_of_an_unknown_player_returns_404()
    {
        var response = await _client.GetAsync($"/wallets/{Guid.NewGuid()}/balance");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("not_found",
            (await Read(response)).GetProperty("error").GetProperty("code").GetString());
    }

    private static async Task<JsonElement> Read(HttpResponseMessage response)
    {
        var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        return document.RootElement.Clone();
    }
}
