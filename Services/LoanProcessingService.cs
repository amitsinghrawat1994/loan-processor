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
            _handlers = handlers.ToList();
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
                var result = await handler.HandleAsync(application, ct);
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
