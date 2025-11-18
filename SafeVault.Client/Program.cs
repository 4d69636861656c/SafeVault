using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SafeVault.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Blazored.LocalStorage;
using SafeVault.Client.Providers;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddBlazoredLocalStorage();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthStateProvider>();

builder.Services.AddScoped(sp => sp.GetRequiredService<HttpClient>());

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Add authentication services
builder.Services.AddOptions();
builder.Services.AddAuthorizationCore();

builder.Services.Configure<System.Text.Json.JsonSerializerOptions>(options =>
{
    options.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve; 
});

// For standard OIDC (like with Individual Accounts template)
builder.Services.AddOidcAuthentication(options =>
{
    // Configuration for your Identity Provider goes here
    // This is typically done by the project template if you chose authentication
    builder.Configuration.Bind("Authentication", options.ProviderOptions);
});

await builder.Build().RunAsync();
