using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class UnderwritingHandler : ILoanHandler, IOrderedLoanHandler
    {
        private readonly LoanDbContext _dbContext;
        private readonly ILogger<UnderwritingHandler> _logger;
        public int Order => 5;
        public UnderwritingHandler(LoanDbContext dbContext, ILogger<UnderwritingHandler> logger) => (_dbContext, _logger) = (dbContext, logger);

        public Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            _logger.LogInformation("UnderwritingHandler: assessing application {ApplicationId}", application.Id);
            var score = application.CreditScore ?? 0;
            if (score >= 700 && application.Amount <= 50000)
            {
                application.Status = LoanStatus.Approved;
                application.DecisionReason = "Automated approval";
            }
            else
            {
                application.Status = LoanStatus.UnderReview;
                application.DecisionReason = "Needs manual underwriting";
            }

            application.UpdatedAt = DateTime.UtcNow;
            _dbContext.Update(application);
            _dbContext.SaveChanges();
            _logger.LogInformation("UnderwritingHandler: set status {Status} for application {ApplicationId}", application.Status, application.Id);

            return Task.FromResult(new HandlerResult(false, application.Status, application.DecisionReason));
        }
    }
}
