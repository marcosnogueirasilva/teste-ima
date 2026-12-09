using NLog.Web;

var builder = Host.CreateApplicationBuilder(args);

builder.ConfigureServices();

builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.UseNLog();

var host = builder.Build();

await host.RunAsync();
