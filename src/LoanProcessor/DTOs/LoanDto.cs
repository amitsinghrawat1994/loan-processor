namespace LoanProcessor.DTOs
{
    public record LoanDto(string ApplicantName, string SSN, decimal Amount, decimal? AnnualIncome);
}
