using System.Security.Claims;
using System.Threading.Tasks;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic; // Make sure this is included

namespace SafeVault.Client.Providers;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly ILocalStorageService _localStorageService;
    private readonly HttpClient _httpClient;

    public CustomAuthStateProvider(ILocalStorageService localStorageService, HttpClient httpClient)
    {
        _localStorageService = localStorageService;
        _httpClient = httpClient;
    }

    // ... (GetAuthenticationStateAsync, NotifyUserAuthentication, NotifyUserLogout methods remain the same) ...
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _localStorageService.GetItemAsync<string>("authToken");
        var identity = new ClaimsIdentity();
        _httpClient.DefaultRequestHeaders.Authorization = null;

        if (!string.IsNullOrEmpty(token))
        {
            identity = new ClaimsIdentity(ParseClaimsFromJwt(token), "jwtAuthType");
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var user = new ClaimsPrincipal(identity);
        return new AuthenticationState(user);
    }
    
    public void NotifyUserAuthentication(string token)
    {
        var authenticatedUser = new ClaimsPrincipal(new ClaimsIdentity(ParseClaimsFromJwt(token), "jwtAuthType"));
        var authState = Task.FromResult(new AuthenticationState(authenticatedUser));
        NotifyAuthenticationStateChanged(authState);
    }

    public void NotifyUserLogout()
    {
        var anonymousUser = new ClaimsPrincipal(new ClaimsIdentity());
        var authState = Task.FromResult(new AuthenticationState(anonymousUser));
        NotifyAuthenticationStateChanged(authState);
    }

    private static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var claims = new List<Claim>();
        var payload = jwt.Split('.')[1];
        var jsonBytes = ParseBase64WithoutPadding(payload);
        var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);

        ExtractClaims(claims, keyValuePairs);

        return claims;
    }

    private static void ExtractClaims(List<Claim> claims, Dictionary<string, object> keyValuePairs)
    {
        // Standard JWT names that map to ClaimTypes.Name
        var nameClaimKeys = new[] { "sub", "name", "unique_name", ClaimTypes.Name };

        foreach (var key in nameClaimKeys)
        {
            if (keyValuePairs.TryGetValue(key, out object value))
            {
                // We add the claim if found, but DO NOT return from the method yet.
                claims.AddRange(ExtractClaimsFromObject(value, ClaimTypes.Name));
                // We don't break/return here either, in case other name claims exist, 
                // but generally only the first one is used as the 'Name'.
            }
        }
        
        // This block will now run correctly because the 'return' was removed from the loop above.
        var roleClaimKeys = new[] { "role", ClaimTypes.Role };
        foreach (var key in roleClaimKeys)
        {
            if (keyValuePairs.TryGetValue(key, out object value))
            {
                // Use helper method to correctly parse single values or arrays
                claims.AddRange(ExtractClaimsFromObject(value, ClaimTypes.Role));
            }
        }
        
        // Add other miscellaneous claims
        if (keyValuePairs.TryGetValue("FullName", out object fullName))
        {
            claims.Add(new Claim("FullName", fullName.ToString()));
        }
        if (keyValuePairs.TryGetValue(ClaimTypes.Email, out object email) || keyValuePairs.TryGetValue("email", out email))
        {
            claims.Add(new Claim(ClaimTypes.Email, email.ToString()));
        }
    }

    // Helper method to deal with JWT claims sometimes being a single string or a JSON array
    private static IEnumerable<Claim> ExtractClaimsFromObject(object value, string claimType)
    {
        if (value is JsonElement element && element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray()
                .Select(x => new Claim(claimType, x.ToString()));
        }
        else if (value != null)
        {
            return new[] { new Claim(claimType, value.ToString()) };
        }
        return Enumerable.Empty<Claim>();
    }

    private static byte[] ParseBase64WithoutPadding(string base64)
    {
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }
}