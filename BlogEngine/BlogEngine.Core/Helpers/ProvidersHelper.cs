using System;
using System.Configuration;
using System.Configuration.Provider;

namespace BlogEngine.Core.Helpers
{
    /// <summary>
    /// Replacement for System.Web.Configuration.ProvidersHelper which is not available in .NET Core.
    /// Instantiates providers from configuration settings.
    /// </summary>
    public static class ProvidersHelper
    {
        /// <summary>
        /// Instantiates providers defined in the configuration and adds them to the provider collection.
        /// </summary>
        /// <param name="configProviders">The provider settings collection from configuration.</param>
        /// <param name="providers">The provider collection to populate.</param>
        /// <param name="providerType">The expected base type of the providers.</param>
        public static void InstantiateProviders(ProviderSettingsCollection configProviders, ProviderCollection providers, Type providerType)
        {
            if (configProviders == null)
                throw new ArgumentNullException(nameof(configProviders));
            if (providers == null)
                throw new ArgumentNullException(nameof(providers));

            foreach (ProviderSettings settings in configProviders)
            {
                Type type = Type.GetType(settings.Type);
                if (type == null)
                    throw new ConfigurationErrorsException($"Could not load type '{settings.Type}' for provider '{settings.Name}'.");

                if (!providerType.IsAssignableFrom(type))
                    throw new ConfigurationErrorsException($"Provider type '{type.FullName}' is not assignable to '{providerType.FullName}'.");

                var provider = (ProviderBase)Activator.CreateInstance(type);
                provider.Initialize(settings.Name, settings.Parameters);
                providers.Add(provider);
            }
        }
    }
}
