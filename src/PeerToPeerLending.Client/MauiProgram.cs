using Microsoft.Extensions.Logging;
using Microsoft.FluentUI.AspNetCore.Components;

namespace PeerToPeerLending.Client;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();
		builder.Services.AddFluentUIComponents();
		builder.Services.AddSingleton<EntraAuthService>();
		builder.Services.AddSingleton<PeerToPeerLending.UI.IAuthenticationService>(services =>
			services.GetRequiredService<EntraAuthService>());
		builder.Services.AddSingleton<LendingApiClient>();
		builder.Services.AddSingleton<OfflineLendingService>();
		builder.Services.AddSingleton<PeerToPeerLending.UI.ILendingWorkspace>(services =>
			services.GetRequiredService<OfflineLendingService>());

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
