using Microsoft.EntityFrameworkCore;
using WagerLedger.Api;
using WagerLedger.Application;
using WagerLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var kurrentConnection = config["KurrentDb:ConnectionString"] ?? "esdb://localhost:2113?tls=false";
var rabbitUri = config["RabbitMq:Uri"] ?? "amqp://guest:guest@localhost:5672";
var readModelConnection = config["ReadModel:ConnectionString"]
    ?? "Server=localhost,1433;Database=WagerLedgerReadModel;User Id=sa;" +
       "Password=Your_strong_Pass123;TrustServerCertificate=true;Encrypt=false";

// Write side: event store + publisher + service.
builder.Services.AddSingleton<IEventStore>(_ => new KurrentDbEventStore(kurrentConnection));
builder.Services.AddScoped<WalletRepository>();
builder.Services.AddSingleton<IEventPublisher>(_ => new RabbitMqEventPublisher(rabbitUri));
builder.Services.AddScoped<WalletService>();

// Read side: EF Core read model.
builder.Services.AddDbContext<WalletReadModelDbContext>(options => options.UseSqlServer(readModelConnection));
builder.Services.AddScoped<IWalletReadModel, EfWalletReadModel>();

// Background projector (can be disabled in tests).
if (config.GetValue("Projection:Enabled", true))
{
    builder.Services.AddHostedService(sp =>
        new ReadModelProjectionService(sp.GetRequiredService<IServiceScopeFactory>(), rabbitUri));
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<WalletReadModelDbContext>().Database.EnsureCreated();
}

app.UseMiddleware<ErrorHandlingMiddleware>();

app.MapPost("/wallets/{playerId:guid}/deposit", async (Guid playerId, AmountRequest body, WalletService service) =>
    ApiResults.Ok(new { balance = await service.DepositAsync(playerId, body.Amount) }));

app.MapPost("/wallets/{playerId:guid}/withdraw", async (Guid playerId, AmountRequest body, WalletService service) =>
    ApiResults.Ok(new { balance = await service.WithdrawAsync(playerId, body.Amount) }));

app.MapPost("/wallets/{playerId:guid}/deposit-limit", async (Guid playerId, LimitRequest body, WalletService service) =>
    ApiResults.Ok(new { balance = await service.SetDepositLimitAsync(playerId, body.Limit) }));

app.MapPost("/wallets/{playerId:guid}/bets", async (Guid playerId, StakeRequest body, WalletService service) =>
{
    var betId = Guid.NewGuid();
    var balance = await service.PlaceBetAsync(playerId, betId, body.Stake);
    return ApiResults.Ok(new { betId, balance });
});

app.MapPost("/wallets/{playerId:guid}/bets/{betId:guid}/settle", async (Guid playerId, Guid betId, PayoutRequest body, WalletService service) =>
    ApiResults.Ok(new { balance = await service.SettleBetAsync(playerId, betId, body.Payout) }));

app.MapGet("/wallets/{playerId:guid}/balance", async (Guid playerId, IWalletReadModel readModel) =>
{
    var balance = await readModel.GetBalanceAsync(playerId);
    return balance is null
        ? ApiResults.Error(StatusCodes.Status404NotFound, "not_found", "No wallet found for that player.")
        : ApiResults.Ok(balance);
});

app.MapGet("/wallets/{playerId:guid}/statement", async (Guid playerId, IWalletReadModel readModel) =>
    ApiResults.Ok(await readModel.GetStatementAsync(playerId)));

app.Run();

/// <summary>Exposed so the integration test host (WebApplicationFactory) can reference it.</summary>
public partial class Program;
