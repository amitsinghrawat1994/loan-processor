using LoanProcessor.Entities;

namespace LoanProcessor.Handlers
{
    public record HandlerResult(bool ContinueChain, Entities.LoanStatus? UpdatedStatus = null, string? Reason = null);

    public interface ILoanHandler
    {
        Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default);
    }

    // Optional: implement IOrderedLoanHandler to specify explicit ordering for handler execution
    public interface IOrderedLoanHandler : ILoanHandler
    {
        int Order { get; }
    }
}
