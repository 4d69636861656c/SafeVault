using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Components.WebAssembly.Server; // Required for UseBlazorFrameworkFiles options
using Microsoft.EntityFrameworkCore;
using SafeVault.Server.Infrastructure;
using Microsoft.AspNetCore.Identity;

internal class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

        builder.Services.AddHttpContextAccessor(); // Needed if you use Data Protection API in services
        builder.Services.AddDataProtection(); // Registers the encryption services
        // --- CORRECTED REGISTRATION ---
        // Map the interface IPasswordHasher<User> to the concrete implementation PasswordHasher<User>
        builder.Services.AddScoped<IPasswordHasher<SafeVault.Shared.Models.User>, PasswordHasher<SafeVault.Shared.Models.User>>();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwtOptions =>
            {
                // ... (Your JWT Configuration is fine here) ...
                jwtOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Api:Key"])),
                    ValidAudience = builder.Configuration.GetSection("Api:Audience").Get<string>(),
                    ValidIssuer = builder.Configuration.GetSection("Api:Issuer").Get<string>()
                };

                jwtOptions.MapInboundClaims = false;
            });

        builder.Services.AddAuthorization(); 
        builder.Services.AddControllersWithViews(); 
        builder.Services.AddRazorPages();

        builder.Services.AddControllers().AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve);

        // --- REMOVALS FOR PURE WASM ---
        // Remove 'using SafeVault.Server.Components;' if App.razor components aren't used here.
        // Remove builder.Services.AddRazorComponents().AddInteractiveServerComponents();

        var app = builder.Build();

        // --- MIDDLEWARE PIPELINE (Order matters greatly) ---

        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            DataSeeder.Initialize(services);
        }

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();

        // 1. MUST come first in the static files section
        app.UseBlazorFrameworkFiles();

        // 2. MUST come after UseBlazorFrameworkFiles to serve index.html and other static content (including _content assets)
        app.UseStaticFiles();

        // 3. Routing (Handles the URL matching)
        app.UseRouting();

        // 4. Authentication and Authorization (MUST be between UseRouting and Map/UseEndpoints)
        app.UseAuthentication();
        app.UseAuthorization();
        
        // 5. Map server endpoints (API Controllers and Razor Pages)
        // app.MapStaticAssets(); // Remove this line unless it's a custom extension method

        app.MapControllers();
        app.MapRazorPages();

        // 6. The Fallback MUST be the LAST piece of middleware
        app.MapFallbackToFile("index.html");
        
        // Remove app.MapRazorComponents if you removed the service registration above

        app.Run();
    }
}