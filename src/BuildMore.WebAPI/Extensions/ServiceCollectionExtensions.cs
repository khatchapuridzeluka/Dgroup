using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Services;
using BuildMore.Application.Tools;
using BuildMore.Application.WhatsApp;
using BuildMore.Infrastructure.Documents;
using BuildMore.Infrastructure.Excel;
using BuildMore.Infrastructure.ExchangeRates;
using BuildMore.Infrastructure.LanguageModel;
using BuildMore.Infrastructure.SpeechToText;
using BuildMore.Infrastructure.WhatsApp;
using BuildMore.Infrastructure.Persistence;
using BuildMore.Infrastructure.Pictures;
using BuildMore.WebAPI.Authentication;
using BuildMore.WebAPI.Background;
using BuildMore.WebAPI.ExceptionHandling;
using BuildMore.WebAPI.Live;
using BuildMore.WebAPI.OpenApi;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Serilog;

namespace BuildMore.WebAPI.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddSerilogLogging(configuration);
        services.AddErrorHandling();
        services.AddSwagger();
        services.AddUserAuthentication(configuration);
        services.AddLiveUpdates();
        services.AddApplicationServices();
        services.AddPersistence(configuration);
        services.AddExcel();
        services.AddExchangeRates();
        services.AddChat(configuration);

        return services;
    }

    public static IServiceCollection AddUserAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<UserAccessOptions>(configuration.GetSection(UserAccessOptions.SectionName));

        var dataProtection = services.AddDataProtection();
        var keysFolder = configuration["DataProtection:KeysFolder"];
        if (!string.IsNullOrWhiteSpace(keysFolder))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysFolder));
        }

        var authentication = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = UserAuthentication.SessionCookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(30);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = async context =>
                {
                    var access = context.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<UserAccessOptions>>().CurrentValue;
                    if (!access.IsAllowed(context.Principal))
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    }
                };
            });

        if (configuration["Google:ClientId"] is { Length: > 0 } clientId
            && configuration["Google:ClientSecret"] is { Length: > 0 } clientSecret)
        {
            authentication.AddOAuth(UserAuthentication.GoogleScheme, options =>
            {
                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                options.CallbackPath = UserAuthentication.CallbackPath;
                options.AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
                options.TokenEndpoint = "https://oauth2.googleapis.com/token";
                options.UserInformationEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";
                options.UsePkce = true;
                options.SaveTokens = false;
                options.Scope.Add("openid");
                options.Scope.Add("email");
                options.Scope.Add("profile");
                options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "sub");
                options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
                options.ClaimActions.MapJsonKey(UserAuthentication.EmailVerifiedClaim, "email_verified");
                options.ClaimActions.MapJsonKey(ClaimTypes.Name, "name");
                options.ClaimActions.MapJsonKey(UserAuthentication.PictureClaim, "picture");
                options.Events.OnCreatingTicket = async context =>
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
                    using var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
                    response.EnsureSuccessStatusCode();
                    using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));
                    context.RunClaimActions(user.RootElement);
                };
                options.Events.OnTicketReceived = context =>
                {
                    var access = context.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<UserAccessOptions>>().CurrentValue;
                    if (!access.IsAllowed(context.Principal))
                    {
                        context.Response.Redirect($"{UserAuthentication.SignInPage}?error=not-allowed");
                        context.HandleResponse();
                    }

                    return Task.CompletedTask;
                };
                options.Events.OnRemoteFailure = context =>
                {
                    context.Response.Redirect($"{UserAuthentication.SignInPage}?error=failed");
                    context.HandleResponse();
                    return Task.CompletedTask;
                };
            });
        }

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ActivityInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(configuration.GetConnectionString("Postgres"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<ActivityInterceptor>()));
        services.AddScoped<IProjectStore, ProjectStore>();
        services.AddScoped<IExpenseStore, ExpenseStore>();
        services.AddScoped<IExpenseCategoryStore, ExpenseCategoryStore>();
        services.AddScoped<IUnitStore, UnitStore>();
        services.AddScoped<IUnitPlanStore, UnitPlanStore>();
        services.AddScoped<IDocumentGroupStore, DocumentGroupStore>();
        services.AddScoped<IDocumentStore, DocumentStore>();
        services.Configure<DocumentFilesOptions>(configuration.GetSection(DocumentFilesOptions.SectionName));
        services.AddSingleton<IDocumentFiles>(sp => new DiskDocumentFiles(
            sp.GetRequiredService<IOptions<DocumentFilesOptions>>(), sp.GetRequiredService<IHostEnvironment>().ContentRootPath));
        services.AddScoped<IDealStore, DealStore>();
        services.AddScoped<IActivityStore, ActivityStore>();
        services.AddScoped<IRecordStore, RecordStore>();
        services.AddScoped<IImportStore, ImportStore>();

        return services;
    }

    public static IServiceCollection AddExchangeRates(this IServiceCollection services)
    {
        services.AddScoped<IExchangeRateStore, ExchangeRateStore>();
        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddHttpClient<IExchangeRateSource, NationalBankRates>(client =>
        {
            client.BaseAddress = new Uri("https://nbg.gov.ge/");
            client.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddHostedService<ExchangeRateUpdates>();

        return services;
    }

    public static IServiceCollection AddChat(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AnthropicOptions.SectionName).Get<AnthropicOptions>() ?? new AnthropicOptions();
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            options.ApiKey = configuration["ANTHROPIC_API_KEY"];
        }

        services.AddSingleton(options);
        services.AddSingleton<ILanguageModel, ClaudeLanguageModel>();
        services.AddScoped<IChatStore, ChatStore>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<ChatContext>();
        services.AddScoped<IExpenseDraftStore, ExpenseDraftStore>();
        services.AddScoped<IExpenseDraftService, ExpenseDraftService>();

        var whatsApp = configuration.GetSection(WhatsAppSettings.SectionName).Get<WhatsAppSettings>() ?? new WhatsAppSettings();
        services.AddSingleton(whatsApp);
        services.AddSingleton<WhatsAppWebhook>();
        services.AddSingleton<WhatsAppQueue>();
        services.AddMemoryCache();
        services.AddHttpClient<IWhatsAppSender, WhatsAppCloudSender>(client =>
        {
            client.BaseAddress = new Uri(whatsApp.ApiUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        var elevenLabs = configuration.GetSection(ElevenLabsOptions.SectionName).Get<ElevenLabsOptions>() ?? new ElevenLabsOptions();
        services.AddSingleton(elevenLabs);
        services.AddHttpClient<ISpeechToText, ElevenLabsSpeechToText>(client =>
        {
            client.BaseAddress = new Uri(elevenLabs.ApiUrl);
            client.Timeout = TimeSpan.FromSeconds(60);
        });
        services.AddScoped<IWhatsAppService, WhatsAppService>();
        services.AddHostedService<WhatsAppReplies>();
        services.AddScoped<ExpenseTools>();
        services.AddScoped<UnitTools>();
        services.AddScoped<SalesTools>();
        services.AddScoped<OverviewTools>();
        services.AddScoped<CalculatorTools>();
        services.AddScoped<CashFlowTools>();
        services.AddScoped<DraftTools>();

        return services;
    }

    public static IServiceCollection AddExcel(this IServiceCollection services)
    {
        services.AddSingleton<IWorkbookReader, XlsxReader>();
        services.AddSingleton<IPictureReader, SkiaPictureReader>();
        services.AddSingleton<IWorkbookWriter, XlsxWriter>();

        return services;
    }

    public static IServiceCollection AddSerilogLogging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSerilog((sp, logger) => logger
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(sp)
            .Enrich.FromLogContext());

        return services;
    }

    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<ApplicationExceptionHandler>();

        return services;
    }

    public static IServiceCollection AddSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "BuildMore API", Version = "v1" });
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "BuildMore.WebAPI.xml"));
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "BuildMore.Application.xml"));

            options.SupportNonNullableReferenceTypes();
            options.NonNullableReferenceTypesAsRequired();
            options.UseAllOfToExtendReferenceSchemas();
            options.DescribeAllParametersInCamelCase();
            options.DocumentFilter<ExtraSchemasFilter>();
        });

        return services;
    }

    public static IServiceCollection AddLiveUpdates(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSignalR()
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddSingleton<IChangeNotifier, LiveChangeNotifier>();

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IExpenseCategoryService, ExpenseCategoryService>();
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<IUnitPlanService, UnitPlanService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IDealService, DealService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<IExportService, ExportService>();

        return services;
    }
}
