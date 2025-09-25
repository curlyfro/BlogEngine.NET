
using BlogEngine.NET.App_Start;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Threading.Tasks;
using BlogEngine.NET.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Add logging
builder.Services.AddLogging();

// Add session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(builder.Configuration.GetValue<int>("Authentication:ExpireTimeInMinutes", 129600));
    options.Cookie.Name = builder.Configuration.GetValue<string>("Authentication:CookieName", ".AUXBLOGENGINE");
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = builder.Configuration.GetValue<string>("Authentication:CookieName", ".AUXBLOGENGINE");
    options.ExpireTimeSpan = TimeSpan.FromMinutes(builder.Configuration.GetValue<int>("Authentication:ExpireTimeInMinutes", 129600));
    options.SlidingExpiration = builder.Configuration.GetValue<bool>("Authentication:SlidingExpiration", true);
    options.LoginPath = builder.Configuration.GetValue<string>("Authentication:LoginPath", "/Account/login");
});

// Add data protection using machine key from configuration
builder.Services.AddDataProtection()
    .SetApplicationName("BlogEngine");

// Add Newtonsoft.Json for compatibility
builder.Services.AddControllers().AddNewtonsoftJson(options =>
{
    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Middleware to initialize BlogEngineConfig (equivalent to Application_BeginRequest)
app.Use(async (context, next) =>
{
    BlogEngineConfig.Initialize(context);
    await next();
});

// Middleware to set culture (equivalent to Application_PreRequestHandlerExecute)
app.Use(async (context, next) =>
{
    BlogEngineConfig.SetCulture(null, EventArgs.Empty);
    await next();
});

// Configure cookie policy to set SameSite=Strict by default
app.UseCookiePolicy(new CookiePolicyOptions
{
    MinimumSameSitePolicy = SameSiteMode.Strict,
    HttpOnly = Microsoft.AspNetCore.CookiePolicy.HttpOnlyPolicy.None,
    Secure = CookieSecurePolicy.None
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
