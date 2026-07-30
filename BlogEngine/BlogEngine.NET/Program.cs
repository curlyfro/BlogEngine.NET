using System.Globalization;
using BlogEngine.Core;
using BlogEngine.Core.Data;
using BlogEngine.Core.Data.Contracts;
using BlogEngine.NET.Components;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------

// Blazor Server (modern .NET 8+ pattern)
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ASP.NET Core MVC controllers (API controllers already ported in Phase 2)
builder.Services.AddControllers();

// Authentication — replaces FormsAuthentication from web.config
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });

builder.Services.AddAuthorization();

// Localization — replaces App_GlobalResources pattern with IStringLocalizer<T>
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// HttpContext accessor for components/services that need ambient context
builder.Services.AddHttpContextAccessor();

// Session (legacy session usage in BlogEngine)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// ---------------------------------------------------------------------------
// Dependency Injection — replaces SimpleInjector container from BlogEngineConfig
// ---------------------------------------------------------------------------
builder.Services.AddTransient<ISettingsRepository, SettingsRepository>();
builder.Services.AddTransient<IPostRepository, PostRepository>();
builder.Services.AddTransient<IPageRepository, PageRepository>();
builder.Services.AddTransient<IBlogRepository, BlogRepository>();
builder.Services.AddTransient<IStatsRepository, StatsRepository>();
builder.Services.AddTransient<IPackageRepository, PackageRepository>();
builder.Services.AddTransient<ILookupsRepository, LookupsRepository>();
builder.Services.AddTransient<ICommentsRepository, CommentsRepository>();
builder.Services.AddTransient<ITrashRepository, TrashRepository>();
builder.Services.AddTransient<ITagRepository, TagRepository>();
builder.Services.AddTransient<ICategoryRepository, CategoryRepository>();
builder.Services.AddTransient<ICustomFieldRepository, CustomFieldRepository>();
builder.Services.AddTransient<IUsersRepository, UsersRepository>();
builder.Services.AddTransient<IRolesRepository, RolesRepository>();
builder.Services.AddTransient<IFileManagerRepository, FileManagerRepository>();
builder.Services.AddTransient<ICommentFilterRepository, CommentFilterRepository>();
builder.Services.AddTransient<IDashboardRepository, DashboardRepository>();
builder.Services.AddTransient<IWidgetsRepository, WidgetsRepository>();

var app = builder.Build();

// ---------------------------------------------------------------------------
// Middleware Pipeline
// ---------------------------------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Static files — serves Content/, Scripts/, admin/, fonts/ from wwwroot
app.UseStaticFiles();

// Request localization — replaces BlogEngineConfig.SetCulture
var supportedCultures = new[] { "en-US" }; // [PORT-TODO: populate from BlogSettings.Instance.Culture and 35+ .resx languages]
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);
app.UseRequestLocalization(localizationOptions);

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseSession();

app.UseAntiforgery();

// ---------------------------------------------------------------------------
// BlogEngine Core extensions initialization
// Replaces BlogEngineConfig.Initialize → Utils.LoadExtensions()
// ---------------------------------------------------------------------------
Utils.LoadExtensions();

// ---------------------------------------------------------------------------
// Endpoints
// ---------------------------------------------------------------------------

// Map API controllers (already migrated to ASP.NET Core ControllerBase)
app.MapControllers();

// Blazor Server component hosting (modern .NET 8+ — not MapBlazorHub)
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
