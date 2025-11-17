namespace LoanProcessor.Services
{
    public interface ICreditScoreService
    {
        Task<decimal> GetCreditScoreAsync(string ssn, CancellationToken ct = default);
    }

    public class SimulatedCreditScoreService : ICreditScoreService
    {
        public Task<decimal> GetCreditScoreAsync(string ssn, CancellationToken ct = default)
        {
            var rand = ssn.Sum(c => (int)c) % 800 + 200; // score range 200-1000
            return Task.FromResult((decimal)rand);
        }
    }
}
