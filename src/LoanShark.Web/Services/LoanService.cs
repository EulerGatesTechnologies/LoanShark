using System.Net.Http.Json;

namespace LoanShark.Web.Services;

public class LoanService
{
    private readonly HttpClient _httpClient;

    public LoanService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<LoanDto>> GetLoansAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<LoanDto>>("/api/loans") ?? new List<LoanDto>();
    }

    public async Task<LoanDto?> GetLoanAsync(Guid id)
    {
        return await _httpClient.GetFromJsonAsync<LoanDto>($"/api/loans/{id}");
    }

    public async Task<bool> CreateLoanAsync(decimal amount, decimal interestRate, int termDays, string region, string purpose)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/loans", new
        {
            Amount = amount,
            InterestRate = interestRate,
            TermDays = termDays,
            Region = region,
            Purpose = purpose
        });
        return response.IsSuccessStatusCode;
    }

    public async Task<List<LendingOfferDto>> GetLendingOffersAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<LendingOfferDto>>("/api/lending-offers") ?? new List<LendingOfferDto>();
    }

    public async Task<bool> CreateLendingOfferAsync(
        decimal amountAvailable,
        decimal maximumAnnualInterestRate,
        int maximumTermDays,
        string region,
        string purpose)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/lending-offers", new
        {
            AmountAvailable = amountAvailable,
            MaximumAnnualInterestRate = maximumAnnualInterestRate,
            MaximumTermDays = maximumTermDays,
            Region = region,
            Purpose = purpose
        });
        return response.IsSuccessStatusCode;
    }

    public async Task<LoanMatchResultsDto?> GetLendingOfferMatchesAsync(Guid offerId)
    {
        return await _httpClient.GetFromJsonAsync<LoanMatchResultsDto>($"/api/lending-offers/{offerId}/matches");
    }

    public async Task<bool> FundLoanAsync(Guid id, decimal amount)
    {
        var response = await _httpClient.PostAsJsonAsync($"/api/loans/{id}/fund", new { Amount = amount });
        return response.IsSuccessStatusCode;
    }
}

public class LoanDto
{
    public Guid Id { get; set; }
    public Guid BorrowerId { get; set; }
    public decimal AmountRequested { get; set; }
    public decimal AmountFunded { get; set; }
    public decimal InterestRate { get; set; }
    public int TermDays { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
}

public sealed class LendingOfferDto
{
    public Guid Id { get; set; }
    public decimal AmountAvailable { get; set; }
    public decimal MaximumAnnualInterestRate { get; set; }
    public int MaximumTermDays { get; set; }
    public string Region { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
}

public sealed class LoanMatchResultsDto
{
    public string Notice { get; set; } = string.Empty;
    public List<LoanMatchDto> Matches { get; set; } = [];
}

public sealed class LoanMatchDto
{
    public Guid LoanRequestId { get; set; }
    public decimal AmountCovered { get; set; }
    public decimal InterestRate { get; set; }
    public int TermDays { get; set; }
    public string Region { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public List<string> ReasonCodes { get; set; } = [];
}
