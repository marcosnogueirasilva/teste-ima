using System.Diagnostics.CodeAnalysis;

namespace InvoicePaidWrk.Service.Configurations
{
    [ExcludeFromCodeCoverage]
    public static class ConfigurationExtensions
    {
        public static (T config, IConfigurationSection configurationSection) GetRequiredConfig<T>(this IConfiguration configuration, string key) where T : class
        {
            var configurationSection = configuration.GetSection(key);
            var config = configurationSection.Get<T>();

            return config == null
                ? throw new InfrastructureException($"Configuração necessaria não encontrada: {key}")
                : (config, configurationSection);
        }
    }
}