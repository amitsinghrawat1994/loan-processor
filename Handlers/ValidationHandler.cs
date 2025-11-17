using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class ValidationHandler : ILoanHandler, IOrderedLoanHandler
    {
        private readonly LoanDbContext _dbContext;
        private readonly ILogger<ValidationHandler> _logger;
        public int Order => 0;
        public ValidationHandler(LoanDbContext dbContext, ILogger<ValidationHandler> logger) => (_dbContext, _logger) = (dbContext, logger);

        public Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            _logger.LogInformation("ValidationHandler: handling application {ApplicationId}", application.Id);
            if (string.IsNullOrEmpty(application.ApplicantName) || application.Amount <= 0)
            {
                application.Status = LoanStatus.Rejected;
                application.DecisionReason = "Validation failed: missing name or amount";
                application.UpdatedAt = DateTime.UtcNow;
                _dbContext.Update(application);
                _dbContext.SaveChanges();
                _logger.LogInformation("ValidationHandler: rejected application {ApplicationId} (reason: {Reason})", application.Id, application.DecisionReason);
                return Task.FromResult(new HandlerResult(false, LoanStatus.Rejected, application.DecisionReason));
            }

            application.Status = LoanStatus.Validated;
            application.UpdatedAt = DateTime.UtcNow;
            _dbContext.Update(application);
            _dbContext.SaveChanges();
            _logger.LogInformation("ValidationHandler: validated application {ApplicationId}", application.Id);

            return Task.FromResult(new HandlerResult(true));
        }
    }
}
