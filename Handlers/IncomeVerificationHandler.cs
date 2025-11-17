using LoanProcessor.Data;
using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public class IncomeVerificationHandler : ILoanHandler, IOrderedLoanHandler
    {
        private readonly LoanDbContext _dbContext;
        private readonly ILogger<IncomeVerificationHandler> _logger;
        public int Order => 2;
        public IncomeVerificationHandler(LoanDbContext dbContext, ILogger<IncomeVerificationHandler> logger) => (_dbContext, _logger) = (dbContext, logger);

        public Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
        {
            _logger.LogInformation("IncomeVerificationHandler: handling application {ApplicationId}", application.Id);
            // Example rule: Loan amount should not exceed 50% of annual income
            if (!application.AnnualIncome.HasValue || application.AnnualIncome <= 0 || application.Amount > (application.AnnualIncome.Value * 0.5m))
            {
                application.Status = LoanStatus.Rejected;
                application.DecisionReason = "Insufficient income for requested amount";
                application.UpdatedAt = DateTime.UtcNow;
                _dbContext.Update(application);
                _dbContext.SaveChanges();
                _logger.LogInformation("IncomeVerificationHandler: rejected application {ApplicationId} (reason: {Reason})", application.Id, application.DecisionReason);
                return Task.FromResult(new HandlerResult(false, LoanStatus.Rejected, application.DecisionReason));
            }

            _logger.LogInformation("IncomeVerificationHandler: passed verification for application {ApplicationId}", application.Id);

            return Task.FromResult(new HandlerResult(true));
        }
    }
}
