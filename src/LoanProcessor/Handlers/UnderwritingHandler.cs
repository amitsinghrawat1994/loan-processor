using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class UnderwritingHandler : BaseLoanHandler, IOrderedLoanHandler
    {
        public int Order => 5;
        public UnderwritingHandler(LoanDbContext dbContext, ILogger<UnderwritingHandler> logger) : base(dbContext, logger) { }

        protected override Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct = default)
        {
            var score = application.CreditScore ?? 0;
            if (score >= 700 && application.Amount <= 50000)
            {
                return Task.FromResult(new HandlerResult(false, LoanStatus.Approved, "Automated approval"));
            }
            else
            {
                return Task.FromResult(new HandlerResult(false, LoanStatus.UnderReview, "Needs manual underwriting"));
            }
        }
    }
}
