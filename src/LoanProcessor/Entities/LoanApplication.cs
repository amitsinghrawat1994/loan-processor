using System;

namespace LoanProcessor.Entities
{
    public enum LoanStatus { Pending, Validated, Rejected, Approved, UnderReview }

    public class LoanApplication
    {
        public Guid Id { get; set; }
        public string ApplicantName { get; set; } = string.Empty;
        public string SSN { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        // Annual income of the applicant — optional but used by IncomeVerificationHandler
        public decimal? AnnualIncome { get; set; }
        public decimal? CreditScore { get; set; }
        public LoanStatus Status { get; set; } = LoanStatus.Pending;
        public string? DecisionReason { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}