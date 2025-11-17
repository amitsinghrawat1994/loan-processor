using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public abstract class BaseLoanHandler : ILoanHandler
    {
        protected readonly LoanDbContext _dbContext;
        protected readonly ILogger _logger;

        protected BaseLoanHandler(LoanDbContext dbContext, ILogger logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            _logger.LogInformation("{HandlerName}: handling application {ApplicationId}", GetType().Name, application.Id);
            var result = await HandleCoreAsync(application, ct);
            if (result.UpdatedStatus.HasValue)
            {
                application.Status = result.UpdatedStatus.Value;
                application.DecisionReason = result.Reason;
                application.UpdatedAt = DateTime.UtcNow;
                _dbContext.Update(application);
                await _dbContext.SaveChangesAsync(ct);
            }
            _logger.LogInformation("{HandlerName}: completed for {ApplicationId} with status {Status}", GetType().Name, application.Id, result.UpdatedStatus);
            return result;
        }

        protected abstract Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct);
    }
}