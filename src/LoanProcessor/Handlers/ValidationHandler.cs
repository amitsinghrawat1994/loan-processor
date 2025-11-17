using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class ValidationHandler : BaseLoanHandler, IOrderedLoanHandler
    {
        public int Order => 0;
        public ValidationHandler(LoanDbContext dbContext, ILogger<ValidationHandler> logger) : base(dbContext, logger) { }

        protected override Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(application.ApplicantName) || string.IsNullOrEmpty(application.SSN) || application.Amount <= 0)
            {
                return Task.FromResult(new HandlerResult(false, LoanStatus.Rejected, "Validation failed: missing name, SSN, or invalid amount"));
            }

            return Task.FromResult(new HandlerResult(true, LoanStatus.Validated));
        }
    }
}
