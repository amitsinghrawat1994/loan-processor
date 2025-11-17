using LoanProcessor.Data;
using LoanProcessor.Entities;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessor.Handlers
{
    public class DuplicateCheckHandler : ILoanHandler, IOrderedLoanHandler
    {
        private readonly LoanDbContext _dbContext;
        private readonly ILogger<DuplicateCheckHandler> _logger;
        public int Order => 1;
        public DuplicateCheckHandler(LoanDbContext dbContext, ILogger<DuplicateCheckHandler> logger) => (_dbContext, _logger) = (dbContext, logger);

        public async Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            var exists = await _dbContext.LoanApplications
                .AnyAsync(l => l.SSN == application.SSN && l.Id != application.Id, ct);

            if (exists)
            {
                application.Status = LoanStatus.Rejected;
                application.DecisionReason = "Duplicate application detected";
                application.UpdatedAt = DateTime.UtcNow;
                _dbContext.Update(application);
                await _dbContext.SaveChangesAsync(ct);
                _logger.LogInformation("DuplicateCheckHandler: rejected application {ApplicationId} (reason: {Reason})", application.Id, application.DecisionReason);
                return new HandlerResult(false, LoanStatus.Rejected, application.DecisionReason);
            }

            return new HandlerResult(true);
        }
    }
}
