namespace PeerToPeerLending.UI;

public sealed record DeviceCodePrompt(string Message, string VerificationUrl, string UserCode);

//TODO-MK: Do we need to implement this ? Why not use already existng
// tools like Entra
public interface IAuthenticationService
{
    bool IsConfigured { get; }
    bool IsSignedIn { get; }
    Task InitializeAsync();
    Task<string?> GetAccessTokenAsync();
    Task SignInAsync(Func<DeviceCodePrompt, Task> showDeviceCode);
    Task SignOutAsync();
}
