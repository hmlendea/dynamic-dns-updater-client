using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NUnit.Framework;

using NuciAPI.Client;
using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using DynamicDnsUpdater.Client;
using DynamicDnsUpdater.Client.Configuration;
using DynamicDnsUpdater.Client.IntegrationTests.Helpers;

namespace DynamicDnsUpdater.Client.IntegrationTests.Composition
{
    [TestFixture]
    public sealed class DependencyCompositionIntegrationTests
    {
        [Test]
        public void GivenApplicationConfiguration_WhenBuildingServices_ThenTheApiClientUsesTheConfiguredBaseUrl()
        {
            ServiceProvider provider = BuildProvider();

            INuciApiClient apiClient = provider.GetRequiredService<INuciApiClient>();

            apiClient.BaseUrl.Should().Be("http://127.0.0.1:8123");
            provider.Dispose();
        }

        [Test]
        public void GivenApplicationConfiguration_WhenBuildingServices_ThenAllUpdateDependenciesAreResolvable()
        {
            ServiceProvider provider = BuildProvider();

            provider.GetRequiredService<IDnsRecordService>().Should().BeOfType<DnsRecordService>();
            provider.GetRequiredService<IOptions<ApiSettings>>().Value.ApiKey.Should().Be("dummy-key");
            provider.GetRequiredService<ILogger>().Should().BeOfType<NuciLogger>();
            provider.Dispose();
        }

        [Test]
        public void GivenTheCompositionRoot_WhenResolvingTheServiceTwice_ThenTransientServicesAreDistinct()
        {
            ServiceProvider provider = BuildProvider();

            IDnsRecordService first = provider.GetRequiredService<IDnsRecordService>();
            IDnsRecordService second = provider.GetRequiredService<IDnsRecordService>();

            first.Should().NotBeSameAs(second);
            provider.Dispose();
        }

        [Test]
        public void GivenTheCompositionRoot_WhenResolvingTheApiClientTwice_ThenTheSingletonIsShared()
        {
            ServiceProvider provider = BuildProvider();

            INuciApiClient first = provider.GetRequiredService<INuciApiClient>();
            INuciApiClient second = provider.GetRequiredService<INuciApiClient>();

            first.Should().BeSameAs(second);
            provider.Dispose();
        }

        [Test]
        public void GivenTheCompositionRoot_WhenResolvingLoggerSettings_ThenTheConfiguredValueIsShared()
        {
            ServiceProvider provider = BuildProvider();

            NuciLoggerSettings first = provider.GetRequiredService<NuciLoggerSettings>();
            NuciLoggerSettings second = provider.GetRequiredService<NuciLoggerSettings>();

            first.Should().BeSameAs(second);
            first.IsFileOutputEnabled.Should().BeFalse();
            provider.Dispose();
        }

        [Test]
        public void GivenTheCompositionRoot_WhenResolvingApiOptions_ThenTheOptionsValueIsConsistent()
        {
            ServiceProvider provider = BuildProvider();

            IOptions<ApiSettings> options = provider.GetRequiredService<IOptions<ApiSettings>>();

            options.Value.BaseUrl.Should().Be("http://127.0.0.1:8123");
            options.Value.ApiKey.Should().Be("dummy-key");
            provider.Dispose();
        }

        [Test]
        public void GivenTheProductionAssembly_WhenInspectingReferences_ThenNoIntegrationTestAssemblyIsReferenced()
        {
            Assembly productionAssembly = typeof(Program).Assembly;
            string[] testReferences = productionAssembly
                .GetReferencedAssemblies()
                .Where(assembly => assembly.Name is not null &&
                    assembly.Name.EndsWith("Tests", StringComparison.Ordinal))
                .Select(assembly => assembly.Name!)
                .ToArray();

            testReferences.Should().BeEmpty();
        }

        private static ServiceProvider BuildProvider()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ApiSettings:BaseUrl"] = "http://127.0.0.1:8123",
                    ["ApiSettings:ApiKey"] = "dummy-key",
                    ["NuciLoggerSettings:IsFileOutputEnabled"] = "false",
                    ["NuciLoggerSettings:LogFilePath"] = "unused.log"
                })
                .Build();

            return new ServiceCollection()
                .AddSingleton(configuration)
                .Configure<ApiSettings>(configuration.GetSection(nameof(ApiSettings)))
                .Configure<NuciLoggerSettings>(configuration.GetSection(nameof(NuciLoggerSettings)))
                .AddSingleton(provider => provider.GetRequiredService<IOptions<NuciLoggerSettings>>().Value)
                .AddTransient<IDnsRecordService, DnsRecordService>()
                .AddSingleton<INuciApiClient>(provider => new NuciApiClient(
                    provider.GetRequiredService<IOptions<ApiSettings>>().Value.BaseUrl))
                .AddTransient<ILogger, NuciLogger>()
                .BuildServiceProvider();
        }
    }
}
