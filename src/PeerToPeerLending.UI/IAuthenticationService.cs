namespace PeerToPeerLending.UI;

public sealed record DeviceCodePrompt(string Message, string VerificationUrl, string UserCode);

public interface IAuthenticationService
{
    bool IsConfigured { get; }
    bool IsSignedIn { get; }
    string GetCacheIdentity();
    Task InitializeAsync();
    Task<string?> GetAccessTokenAsync();
    Task SignInAsync(Func<DeviceCodePrompt, Task> showDeviceCode);
    Task SignOutAsync();
}
