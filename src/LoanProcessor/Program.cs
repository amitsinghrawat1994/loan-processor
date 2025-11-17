using LoanProcessor.Data;
using LoanProcessor.Services;
using Microsoft.EntityFrameworkCore;
using LoanProcessor.Handlers;
using LoanProcessor.DTOs;
using LoanProcessor.Entities;

var builder = WebApplication.CreateBuilder(args);

// default to SQLite for sample
var conn = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=loan.db";

builder.Services.AddDbContext<LoanDbContext>(o => o.UseSqlite(conn));

// service registrations
builder.Services.AddScoped<ICreditScoreService, SimulatedCreditScoreService>();

// handlers: use AddOrderedLoanHandlers helper to register and centralize the pipeline order
builder.Services.AddOrderedLoanHandlers(
    typeof(ValidationHandler),
    typeof(DuplicateCheckHandler),
    // Register income verification before credit score to fail early when income is insufficient
    typeof(IncomeVerificationHandler),
    typeof(FraudCheckHandler),
    typeof(CreditScoreHandler),
    typeof(UnderwritingHandler)
);

builder.Services.AddScoped<LoanProcessingService>();

var app = builder.Build();

// Ensure DB exists for the sample. For a production app, prefer Migrations (Database.Migrate)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LoanDbContext>();
    // Create the DB and tables if they don't exist (simple approach for a sample app)
    db.Database.EnsureCreated();
}

// NOTE: handler registration order is configured in Program.cs via AddOrderedLoanHandlers

app.MapPost("/api/loan/apply", async (LoanDto dto, LoanDbContext db, LoanProcessingService processor) =>
{
    var entity = new LoanApplication
    {
        Id = Guid.NewGuid(),
        ApplicantName = dto.ApplicantName,
        SSN = dto.SSN,
        Amount = dto.Amount,
        AnnualIncome = dto.AnnualIncome,
        CreatedAt = DateTime.UtcNow,
        Status = LoanStatus.Pending
    };

    db.LoanApplications.Add(entity);
    await db.SaveChangesAsync();

    var processed = await processor.ProcessAsync(entity.Id);
    // Return a sanitized DTO so we don't leak SSN or CreditScore to API consumers by default
    var response = new LoanResultDto(
        processed.Id,
        processed.ApplicantName,
        processed.SSN is null ? null : MaskSsn(processed.SSN),
        processed.Amount,
        processed.AnnualIncome,
        processed.Status,
        processed.DecisionReason,
        processed.CreatedAt,
        processed.UpdatedAt
    );
    return Results.Created($"/api/loan/{entity.Id}", response);
});

app.MapGet("/api/loan/{id}", async (Guid id, LoanDbContext db) =>
{
    var loan = await db.LoanApplications.FindAsync(id);
    if (loan is null) return Results.NotFound();
    var response = new LoanResultDto(
        loan.Id,
        loan.ApplicantName,
        loan.SSN is null ? null : MaskSsn(loan.SSN),
        loan.Amount,
        loan.AnnualIncome,
        loan.Status,
        loan.DecisionReason,
        loan.CreatedAt,
        loan.UpdatedAt
    );
    return Results.Ok(response);
});

app.Run();

string MaskSsn(string ssn)
{
    if (string.IsNullOrEmpty(ssn)) return ssn;
    // Try to preserve last 4 digits if formatted as NNN-NN-NNNN; otherwise mask all but last 4
    var digits = new string(ssn.Where(char.IsDigit).ToArray());
    if (digits.Length >= 4)
    {
        var suffix = digits.Substring(digits.Length - 4);
        return "***-**-" + suffix;
    }
    return "****";
}
