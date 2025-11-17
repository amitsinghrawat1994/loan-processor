using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class IncomeVerificationHandler : BaseLoanHandler, IOrderedLoanHandler
    {
        public int Order => 2;
        public IncomeVerificationHandler(LoanDbContext dbContext, ILogger<IncomeVerificationHandler> logger) : base(dbContext, logger) { }

        protected override Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct = default)
        {
            // Example rule: Loan amount should not exceed 50% of annual income
            if (!application.AnnualIncome.HasValue || application.AnnualIncome <= 0 || application.Amount > (application.AnnualIncome.Value * 0.5m))
            {
                return Task.FromResult(new HandlerResult(false, LoanStatus.Rejected, "Insufficient income for requested amount"));
            }

            return Task.FromResult(new HandlerResult(true));
        }
    }
}
