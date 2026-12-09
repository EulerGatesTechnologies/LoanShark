namespace LoanShark.Interfaces
{
    public interface ILendingApiClient
    {
        Task<T> GetAsync<T>(string path);

        Task<T> PostAsync<T>(string path, object payload);
    }
}
