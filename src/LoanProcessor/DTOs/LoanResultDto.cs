using System;

namespace LoanProcessor.DTOs
{
    public record LoanResultDto(Guid Id, string ApplicantName, string? SsnMasked, decimal Amount, decimal? AnnualIncome, Entities.LoanStatus Status, string? DecisionReason, DateTime CreatedAt, DateTime? UpdatedAt);
}
