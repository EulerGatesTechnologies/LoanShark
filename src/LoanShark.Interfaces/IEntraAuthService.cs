namespace LoanShark.Interfaces
{
    public interface IEntraAuthService
    {
        Task<string?> GetAccessTokenAsync();
    }
}
