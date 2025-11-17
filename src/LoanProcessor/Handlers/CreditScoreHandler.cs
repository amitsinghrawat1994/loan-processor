using LoanProcessor.Data;
using LoanProcessor.Entities;
using LoanProcessor.Services;

namespace LoanProcessor.Handlers
{
    public class CreditScoreHandler : BaseLoanHandler, IOrderedLoanHandler
    {
        public int Order => 4;
        private readonly ICreditScoreService _creditScoreService;

        public CreditScoreHandler(LoanDbContext dbContext, ICreditScoreService creditScoreService, ILogger<CreditScoreHandler> logger) : base(dbContext, logger)
        {
            _creditScoreService = creditScoreService;
        }

        protected override async Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct = default)
        {
            var score = await _creditScoreService.GetCreditScoreAsync(application.SSN, ct);
            application.CreditScore = score;

            if (score < 500) // business rule
            {
                return new HandlerResult(false, LoanStatus.Rejected, "Credit score too low");
            }

            return new HandlerResult(true);
        }
    }
}
