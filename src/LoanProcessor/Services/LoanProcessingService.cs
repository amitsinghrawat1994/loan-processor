using LoanProcessor.Data;
using LoanProcessor.Entities;
using LoanProcessor.Handlers;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessor.Services
{
    public class LoanProcessingService
    {
        private readonly IList<ILoanHandler> _handlers;
        private readonly LoanDbContext _dbContext;

        public LoanProcessingService(IEnumerable<ILoanHandler> handlers, LoanDbContext dbContext, ILogger<LoanProcessingService> logger)
        {
            // If handlers implement IOrderedLoanHandler, respect Order; otherwise use registration order. Lower Order runs earlier.
            _handlers = handlers
                .OrderBy(h => (h as IOrderedLoanHandler)?.Order ?? int.MaxValue)
                .ThenBy(h => handlers.ToList().IndexOf(h))
                .ToList();
            _logger = logger;
            _dbContext = dbContext;
        }

        private readonly ILogger<LoanProcessingService> _logger;

        public async Task<LoanApplication?> ProcessAsync(Guid applicationId, CancellationToken ct = default)
        {
            var application = await _dbContext.LoanApplications.FindAsync(new object[] { applicationId }, ct);
            if (application == null) return null;

            _logger.LogInformation("Processing application {ApplicationId} through {HandlerCount} handlers", applicationId, _handlers.Count);
            foreach (var handler in _handlers)
            {
                _logger.LogInformation("Invoking handler {HandlerType} for application {ApplicationId}", handler.GetType().Name, applicationId);
                HandlerResult result;
                try
                {
                    result = await handler.HandleAsync(application, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Handler {HandlerType} threw an exception for {ApplicationId}", handler.GetType().Name, applicationId);
                    // In case of exception, mark application Rejected and return
                    application.Status = LoanStatus.Rejected;
                    application.DecisionReason = "Handler exception: " + ex.Message;
                    application.UpdatedAt = DateTime.UtcNow;
                    await _dbContext.SaveChangesAsync(ct);
                    return application;
                }
                if (!result.ContinueChain)
                {
                    _logger.LogInformation("Handler {HandlerType} stopped the chain for {ApplicationId} with status {Status} and reason {Reason}", handler.GetType().Name, applicationId, result.UpdatedStatus, result.Reason);
                    return application;
                }
            }

            return application;
        }
    }
}
