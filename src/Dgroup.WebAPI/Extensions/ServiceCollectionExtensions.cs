using System.Text.Json.Serialization;
using Dgroup.Application.Interfaces;
using Dgroup.Application.Interfaces.Services;
using Dgroup.Application.Services;
using Dgroup.Application.Tools;
using Dgroup.Infrastructure.Excel;
using Dgroup.Infrastructure.ExchangeRates;
using Dgroup.Infrastructure.LanguageModel;
using Dgroup.Infrastructure.Persistence;
using Dgroup.WebAPI.Background;
using Dgroup.WebAPI.ExceptionHandling;
using Dgroup.WebAPI.Live;
using Dgroup.WebAPI.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Serilog;

namespace Dgroup.WebAPI.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddSerilogLogging(configuration);
        services.AddErrorHandling();
        services.AddSwagger();
        services.AddLiveUpdates();
        services.AddApplicationServices();
        services.AddPersistence(configuration);
        services.AddExcel();
        services.AddExchangeRates();
        services.AddChat(configuration);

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
        services.AddScoped<IDealStore, DealStore>();
        services.AddScoped<IFundingStore, FundingStore>();
        services.AddScoped<IBudgetStore, BudgetStore>();
        services.AddScoped<ICalculationStore, CalculationStore>();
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
        services.AddScoped<ExpenseTools>();
        services.AddScoped<UnitTools>();
        services.AddScoped<SalesTools>();
        services.AddScoped<OverviewTools>();
        services.AddScoped<CalculatorTools>();

        return services;
    }

    public static IServiceCollection AddExcel(this IServiceCollection services)
    {
        services.AddSingleton<IWorkbookReader, XlsxReader>();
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
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "D Group API", Version = "v1" });
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Dgroup.WebAPI.xml"));
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Dgroup.Application.xml"));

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
        services.AddScoped<IDealService, DealService>();
        services.AddScoped<IFundingService, FundingService>();
        services.AddScoped<IBudgetService, BudgetService>();
        services.AddScoped<ICalculationService, CalculationService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<IExportService, ExportService>();

        return services;
    }
}
