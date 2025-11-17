using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class FraudCheckHandler : ILoanHandler, IOrderedLoanHandler
    {
        private readonly LoanDbContext _dbContext;
        private readonly ILogger<FraudCheckHandler> _logger;
        public int Order => 3;
        public FraudCheckHandler(LoanDbContext dbContext, ILogger<FraudCheckHandler> logger) => (_dbContext, _logger) = (dbContext, logger);

        public Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            if (application.SSN.Contains("000"))
            {
                application.Status = LoanStatus.Rejected;
                application.DecisionReason = "Fraud suspicion";
                application.UpdatedAt = DateTime.UtcNow;
                _dbContext.Update(application);
                _dbContext.SaveChanges();
                _logger.LogInformation("FraudCheckHandler: rejected application {ApplicationId} (reason: {Reason})", application.Id, application.DecisionReason);
                return Task.FromResult(new HandlerResult(false, LoanStatus.Rejected, application.DecisionReason));
            }

            return Task.FromResult(new HandlerResult(true));
        }
    }
}
