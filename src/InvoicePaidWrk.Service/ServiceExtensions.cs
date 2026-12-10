using Amazon.SecurityToken;
using Amazon.SQS;
using NLog;
using NLog.Config;
using NLog.Targets;
using Oracle.ManagedDataAccess.Client;

namespace InvoicePaidWrk.Service;

public static class ServiceExtensions
{
    public static void ConfigureServices(this HostApplicationBuilder builder)
    {
        AddConfiguration(builder.Services, builder.Configuration);
        builder.Services.AddAWSService<IAmazonSQS>();
        builder.Services.AddAWSService<IAmazonSecurityTokenService>(); // needed for IRSA web identity credentials
        // SDK resolves credentials when the client is built; lazy lets the DB query run locally without AWS creds
        builder.Services.AddTransient(sp => new Lazy<IAmazonSQS>(() => sp.GetRequiredService<IAmazonSQS>()));

        builder.Services.AddHostedService<InvoicePaidWorker>();
        builder.Services.AddTransient<IAwsSqsClient, AwsSqsClient>();
        builder.Services.AddTransient<IInvoicePaidRepository, InvoicePaidRepository>();
        builder.Services.AddTransient<IInvoicePaidManager, InvoicePaidManager>();
    }

    private static void AddConfiguration(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WorkerSettings>(configuration.GetRequiredConfig<WorkerSettings>(nameof(WorkerSettings)).configurationSection);
        services.Configure<DatabaseOptions>(configuration.GetRequiredConfig<DatabaseOptions>(nameof(DatabaseOptions)).configurationSection);
        services.Configure<AwsSqsSettings>(configuration.GetRequiredConfig<AwsSqsSettings>(nameof(AwsSqsSettings)).configurationSection);

        var databaseOptions = configuration.GetRequiredConfig<DatabaseOptions>(nameof(DatabaseOptions)).config;
        if (!string.IsNullOrWhiteSpace(databaseOptions.TnsAdmin))
            OracleConfiguration.TnsAdmin = databaseOptions.TnsAdmin;

        var config = new LoggingConfiguration();
        config.AddRule(NLog.LogLevel.Trace, NLog.LogLevel.Fatal, new ConsoleTarget());

        LogManager.Configuration = config;

        services.AddSingleton<ILogger>(sp => LogManager.GetCurrentClassLogger());
    }
}
