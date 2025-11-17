using LoanProcessor.Data;
using LoanProcessor.Entities;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessor.Handlers
{
    public class DuplicateCheckHandler : BaseLoanHandler, IOrderedLoanHandler
    {
        public int Order => 1;
        public DuplicateCheckHandler(LoanDbContext dbContext, ILogger<DuplicateCheckHandler> logger) : base(dbContext, logger) { }

        protected override async Task<HandlerResult> HandleCoreAsync(LoanApplication application, CancellationToken ct = default)
        {
            var exists = await _dbContext.LoanApplications
                .AnyAsync(l => l.SSN == application.SSN && l.Id != application.Id, ct);

            if (exists)
            {
                return new HandlerResult(false, LoanStatus.Rejected, "Duplicate application detected");
            }

            return new HandlerResult(true);
        }
    }
}
