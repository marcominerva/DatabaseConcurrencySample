using DatabaseConcurrencySample.Data;
using DatabaseConcurrencySample.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TinyHelpers.AspNetCore.Extensions;
using TinyHelpers.AspNetCore.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddSqlServer<ApplicationDbContext>(builder.Configuration.GetConnectionString("SqlConnection"), optionsAction: options =>
{
    options.EnableSensitiveDataLogging();

    options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
});

builder.Services.AddValidation();

builder.Services.AddDefaultProblemDetails();
builder.Services.AddDefaultExceptionHandler();

builder.Services.AddOpenApi(options =>
{
    options.AddDefaultProblemDetailsResponse();
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapSwaggerUI(setupAction: options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", app.Environment.ApplicationName);
});

app.MapPost("/api/accounts/{accountNumber}/deposits", async Task<IResult> (string accountNumber, DepositTransaction transaction, ApplicationDbContext dbContext, TimeProvider timeProvider, CancellationToken cancellationToken) =>
{
    var account = await dbContext.Accounts.FirstOrDefaultAsync(a => a.Number == accountNumber, cancellationToken);

    if (account is null)
    {
        return TypedResults.NotFound();
    }

    account.Amount += transaction.Amount;
    account.LastUpdate = timeProvider.GetLocalNow();

    await dbContext.SaveChangesAsync(cancellationToken);

    return TypedResults.NoContent();
})
.Produces(StatusCodes.Status204NoContent)
.ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

app.MapPost("/api/accounts/{accountNumber}/withdrawals", async Task<IResult> (string accountNumber, WithdrawalTransaction transaction, ApplicationDbContext dbContext, TimeProvider timeProvider, CancellationToken cancellationToken) =>
{
    //using var dbTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

    var account = await dbContext.Accounts.FirstOrDefaultAsync(a => a.Number == accountNumber, cancellationToken);
    //var account = await GetAccountAsync(dbContext, accountNumber, cancellationToken); // Pessimistic concurrency.

    if (account is null)
    {
        return TypedResults.NotFound();
    }

    await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);

    if (account.Amount < transaction.Amount)
    {
        return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest,
            title: "Insufficient funds",
            detail: $"The account with number {accountNumber} has insufficient funds to complete the withdrawal.");
    }

    account.Amount -= transaction.Amount;
    account.LastUpdate = timeProvider.GetLocalNow();

    await dbContext.SaveChangesAsync(cancellationToken);
    //await dbTransaction.CommitAsync(cancellationToken);

    return TypedResults.NoContent();
})
.Produces(StatusCodes.Status204NoContent)
.ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

app.Run();

//static Task<Account?> GetAccountAsync(ApplicationDbContext dbContext, string accountNumber, CancellationToken cancellationToken)
//{
//    // Pessimistic concurrency: locks the selected row until the end of the transaction, preventing other transactions from reading or modifying it.
//    return dbContext.Accounts.FromSqlInterpolated($"""
//        SELECT * FROM Accounts WITH (UPDLOCK, HOLDLOCK) WHERE Number = {accountNumber}
//        """).FirstOrDefaultAsync(cancellationToken);
//}