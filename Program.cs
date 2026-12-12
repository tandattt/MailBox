using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Mailbox.Data;
using Mailbox.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Mailbox")
    ?? throw new InvalidOperationException("ConnectionStrings:Mailbox chưa được cấu hình.");
builder.Services.AddControllersWithViews();
builder.Services.AddDbContextFactory<MailboxDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.Name = "mailbox_admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().Build());
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));
builder.Services.Configure<GmailOptions>(builder.Configuration.GetSection("Gmail"));
builder.Services.Configure<AdminBootstrapOptions>(builder.Configuration.GetSection("AdminBootstrap"));
builder.Services.AddSingleton<AdminAuthService>();
builder.Services.AddScoped<GmailWatchService>();
builder.Services.AddScoped<GmailNotificationProcessor>();
builder.Services.AddScoped<WebhookDeliveryProcessor>();
builder.Services.AddSingleton<WebhookSendCancellation>();
builder.Services.AddHttpClient<GmailClient>(client =>
{
    client.BaseAddress = new Uri("https://gmail.googleapis.com/gmail/v1/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<WebhookSender>(client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
if (builder.Configuration.GetValue("MailboxWorker:Enabled", true))
    builder.Services.AddHostedService<MailboxWorker>();

var app = builder.Build();
await DatabaseBootstrap.InitializeAsync(app.Services);

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/gmail/push"))
    {
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GmailPushHttp");
        logger.LogInformation("[HTTP Inbound] {Method} {Path} from {RemoteIp} | UA: {UA}",
            context.Request.Method,
            context.Request.Path,
            context.Connection.RemoteIpAddress,
            context.Request.Headers.UserAgent);
    }
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
