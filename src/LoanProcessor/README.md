# Loan Processor Sample (Chain of Responsibility pattern)

This is a tiny sample demonstrating the Chain of Responsibility design pattern using ASP.NET Core 9 and EF Core (SQLite). It runs a loan application through a pipeline of handlers:

- Validation
- Duplicate check
- Income verification
- Fraud check
- Credit score
- Underwriting

## Run the app

Ensure `dotnet 9` SDK is installed or switch to the latest stable version and change `TargetFramework` in `.csproj` accordingly if needed.

From `sample/loan-processor`:

```powershell
# restore
dotnet restore

# run migrations
# Using dotnet-ef tool if installed. If not installed: dotnet tool install --global dotnet-ef
# Create a migration and update (for demo simply use SQLite DB with EF migrations or let EF create the DB automatically in dev mode)

# run app
dotnet run --project LoanProcessor.csproj
```

POST a sample loan application:

See `loan-requests.http` for sample requests and how to execute them.

## API Requests (curl)

All example curl commands are collected in `loan-requests.http` at the project root. Use them to quickly exercise the API endpoints. The file contains sample POST payloads and a GET request template for checking status after you create an application.

If you prefer using the `REST Client` VS Code extension, you can run the sample `loan-requests.http` directly (it includes both curl and REST Client request formats).

## Notes
- This is a minimal demo; production code should include better error handling, logging, authentication and authorization, and database resiliency.
- For a real credit score check, replace `SimulatedCreditScoreService` with an implementation that calls a secure external credit bureau API.

---

If you'd like, I can add a CI workflow to run unit/integration tests and create EF migrations as part of the sample.

## How you can verify the changes locally ✅

Follow these steps to verify the Income Verification handler and the overall pipeline locally:

1. Open a terminal in `sample/loan-processor` and restore dependencies:

```powershell
cd sample/loan-processor
dotnet restore
```

2. Run the application (default to SQLite for the sample):

```powershell
dotnet run --project LoanProcessor.csproj
```

Note: For convenience during development and for this sample, the app will create the SQLite database and tables automatically at startup if they don't exist (`LoanDbContext.Database.EnsureCreated()`). If you're running a production-like scenario, please use EF migrations instead (`dotnet ef migrations add` / `dotnet ef database update`).

## Handler Order & Logging

- Handlers implement `ILoanHandler` and can optionally implement `IOrderedLoanHandler` to specify an explicit `Order` value. `LoanProcessingService` will sort handlers by this `Order` value, falling back to the DI registration order for handlers without `Order`.
- The `LoanProcessingService` sorts the resolved handlers by their `Order` (and falls back to DI registration order for ties) before executing the pipeline.
- Each handler logs start/end and status changes using the ASP.NET Core logging framework. You will see a log of the resolved handlers at startup and logs for each handler when they are invoked.

To change a handler order, implement `IOrderedLoanHandler` and set the `Order` property in your handler class to the desired priority (lower runs earlier). The `LoanProcessingService` sorts handlers by `Order` and then by registration order where necessary. For example:

```csharp
public class ValidationHandler : ILoanHandler, IOrderedLoanHandler
{
	public int Order => 0; // runs first
	...
}
```
Alternatively, use the centralized registration helper `AddOrderedLoanHandlers(...)` in `Program.cs` to control the order in which handlers are registered and executed, without modifying handler classes themselves. The helper registers the handlers in the order you pass them to the method.

Example in `Program.cs`:

```csharp
builder.Services.AddOrderedLoanHandlers(
	typeof(ValidationHandler),
	typeof(DuplicateCheckHandler),
	typeof(IncomeVerificationHandler),
	typeof(FraudCheckHandler),
	typeof(CreditScoreHandler),
	typeof(UnderwritingHandler)
);
```

You can confirm the runtime order by running the app and reviewing logs in the console.

3. (Optional) Create and apply migrations if you want the DB schema persisted across runs:

```powershell
# install dotnet-ef if you don't have it
dotnet tool install --global dotnet-ef

dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet ef migrations add InitialCreate
dotnet ef database update
```

4. Test the API with curl or an HTTP client. Verify the behavior of the new handler by sending both a "reject" and an "accept" case:

```powershell
# Expected to be accepted (sufficient income)
curl -X POST "https://localhost:5001/api/loan/apply" -H "Content-Type: application/json" -d '{"applicantName":"Alice","ssn":"111-22-3333","amount":10000, "annualIncome":50000}'

# Expected to be rejected by IncomeVerificationHandler (insufficient income) — loan amount greater than 50% of annual income
curl -X POST "https://localhost:5001/api/loan/apply" -H "Content-Type: application/json" -d '{"applicantName":"Bob","ssn":"444-55-6666","amount":90000, "annualIncome":30000}'
```

5. Use the created `id` in a GET request to confirm the `Status` and `DecisionReason`:

```powershell
curl "https://localhost:5001/api/loan/{id}"
```

If you're using PowerShell, you can use `Invoke-RestMethod` which returns structured JSON objects and can make extracting the returned `id` easier. Example:

```powershell
# Create and capture the response as a PowerShell object (then grab the id)
$app = Invoke-RestMethod -Uri "https://localhost:5001/api/loan/apply" -Method Post -ContentType "application/json" -Body '{"ApplicantName":"Alice","SSN":"111-22-3333","Amount":10000,"AnnualIncome":50000}'
$id = $app.id
# Use the id in a GET request
Invoke-RestMethod -Uri "https://localhost:5001/api/loan/$id" -Method Get
```

6. Run unit tests (from `sample/loan-processor`):

```powershell
cd sample/loan-processor/tests/LoanProcessor.UnitTests
dotnet test
```

7. (Optional) Add integration tests with `WebApplicationFactory<TEntryPoint>` or an in-memory SQLite DB to exercise the pipeline end-to-end.

If you see unexpected behavior, check the server logs, verify the requests and DTOs include `AnnualIncome`, and ensure the DI registration order is as expected (Income Verification registered before credit score and underwriting).
