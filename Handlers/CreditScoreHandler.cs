using LoanProcessor.Data;
using LoanProcessor.Entities;
using LoanProcessor.Services;

namespace LoanProcessor.Handlers
{
    public class CreditScoreHandler : ILoanHandler, IOrderedLoanHandler
    {
        private readonly LoanDbContext _dbContext;
        private readonly ICreditScoreService _creditScoreService;
        private readonly ILogger<CreditScoreHandler> _logger;
        public int Order => 4;

        public CreditScoreHandler(LoanDbContext dbContext, ICreditScoreService creditScoreService, ILogger<CreditScoreHandler> logger)
        {
            _dbContext = dbContext;
            _creditScoreService = creditScoreService;
            _logger = logger;
        }

        public async Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            _logger.LogInformation("CreditScoreHandler: retrieving credit score for application {ApplicationId}", application.Id);
            var score = await _creditScoreService.GetCreditScoreAsync(application.SSN, ct);
            application.CreditScore = score;
            application.UpdatedAt = DateTime.UtcNow;
            _dbContext.Update(application);
            await _dbContext.SaveChangesAsync(ct);

            if (score < 500) // business rule
            {
                application.Status = LoanStatus.Rejected;
                application.DecisionReason = "Credit score too low";
                _dbContext.Update(application);
                await _dbContext.SaveChangesAsync(ct);
                _logger.LogInformation("CreditScoreHandler: rejected application {ApplicationId} (score: {CreditScore})", application.Id, score);
                return new HandlerResult(false, LoanStatus.Rejected, application.DecisionReason);
            }

            _logger.LogInformation("CreditScoreHandler: credit score passed for {ApplicationId} (score: {CreditScore})", application.Id, score);

            return new HandlerResult(true);
        }
    }
}
