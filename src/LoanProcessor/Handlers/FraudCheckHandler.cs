using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class FraudCheckHandler : BaseLoanHandler, IOrderedLoanHandler
    {
        public int Order => 3;
        public FraudCheckHandler(LoanDbContext dbContext, ILogger<FraudCheckHandler> logger) : base(dbContext, logger) { }

        protected override Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct = default)
        {
            if (application.SSN.Contains("000"))
            {
                return Task.FromResult(new HandlerResult(false, LoanStatus.Rejected, "Fraud suspicion"));
            }

            return Task.FromResult(new HandlerResult(true));
        }
    }
}
