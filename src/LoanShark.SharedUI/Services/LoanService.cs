using System.Net.Http.Json;
using LoanShark.SharedUI.Dtos;

namespace LoanShark.SharedUI.Services;

public class LoanService(HttpClient httpClient)
{
    public async Task<List<LoanDto>> GetLoansAsync()
    {
        return await httpClient.GetFromJsonAsync<List<LoanDto>>("/api/loans") ?? new List<LoanDto>();
    }

    public async Task<LoanDto?> GetLoanAsync(Guid id)
    {
        return await httpClient.GetFromJsonAsync<LoanDto>($"/api/loans/{id}");
    }

    public async Task<bool> CreateLoanAsync(decimal amount, decimal interestRate, int termDays)
    {
        var response = await httpClient.PostAsJsonAsync("/api/loans", new { Amount = amount, InterestRate = interestRate, TermDays = termDays });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> FundLoanAsync(Guid id, decimal amount)
    {
        var response = await httpClient.PostAsJsonAsync($"/api/loans/{id}/fund", new { Amount = amount });
        return response.IsSuccessStatusCode;
    }
}


