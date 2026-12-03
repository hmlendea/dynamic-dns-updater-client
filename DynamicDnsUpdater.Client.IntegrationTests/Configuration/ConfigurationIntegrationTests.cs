using System.Collections.Generic;
using System.IO;
using System.Text;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NUnit.Framework;

using NuciLog.Configuration;

using DynamicDnsUpdater.Client.Configuration;
using DynamicDnsUpdater.Client.IntegrationTests.Helpers;

namespace DynamicDnsUpdater.Client.IntegrationTests.Configuration
{
    [TestFixture]
    public sealed class ConfigurationIntegrationTests
    {
        [Test]
        public void GivenJsonConfiguration_WhenBindingApiSettings_ThenApiValuesAreAvailableThroughOptions()
        {
            using TemporaryDirectory directory = new();
            string configurationPath = directory.FilePath("settings.json");
            File.WriteAllText(
                configurationPath,
                "{\"apiSettings\":{\"baseUrl\":\"https://example.test/api\",\"apiKey\":\"dummy-key\"}}",
                Encoding.UTF8);

            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile(configurationPath, optional: false)
                .Build();
            ServiceProvider provider = new ServiceCollection()
                .AddSingleton(configuration)
                .Configure<ApiSettings>(configuration.GetSection(nameof(ApiSettings)))
                .BuildServiceProvider();

            ApiSettings settings = provider.GetRequiredService<IOptions<ApiSettings>>().Value;

            settings.BaseUrl.Should().Be("https://example.test/api");
            settings.ApiKey.Should().Be("dummy-key");
            provider.Dispose();
        }

        [Test]
        public void GivenJsonConfiguration_WhenBindingLoggerSettings_ThenLoggerValuesAreAvailableThroughOptions()
        {
            using TemporaryDirectory directory = new();
            string configurationPath = directory.FilePath("settings.json");
            File.WriteAllText(
                configurationPath,
                "{\"nuciLoggerSettings\":{\"logFilePath\":\"log.txt\",\"isFileOutputEnabled\":false}}",
                Encoding.UTF8);

            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile(configurationPath, optional: false)
                .Build();
            ServiceProvider provider = new ServiceCollection()
                .AddSingleton(configuration)
                .Configure<NuciLoggerSettings>(configuration.GetSection(nameof(NuciLoggerSettings)))
                .BuildServiceProvider();

            NuciLoggerSettings settings = provider.GetRequiredService<IOptions<NuciLoggerSettings>>().Value;

            settings.LogFilePath.Should().Be("log.txt");
            settings.IsFileOutputEnabled.Should().BeFalse();
            provider.Dispose();
        }

        [Test]
        public void GivenMissingOptionalJsonConfiguration_WhenBuildingConfiguration_ThenTheBuilderRemainsUsable()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile("missing-settings.json", optional: true)
                .Build();

            configuration.AsEnumerable().Should().BeEmpty();
        }

        [Test]
        public void GivenMalformedJsonConfiguration_WhenBuildingConfiguration_ThenAFormatExceptionIsThrown()
        {
            using TemporaryDirectory directory = new();
            string configurationPath = directory.FilePath("settings.json");
            File.WriteAllText(configurationPath, "{\"apiSettings\":", Encoding.UTF8);

            System.Action action = () => new ConfigurationBuilder()
                .AddJsonFile(configurationPath, optional: false)
                .Build()
                .AsEnumerable();

            action.Should().Throw<System.IO.InvalidDataException>();
        }

        [Test]
        public void GivenCaseInsensitiveJsonKeys_WhenBindingApiSettings_ThenPropertiesArePopulated()
        {
            using TemporaryDirectory directory = new();
            string configurationPath = directory.FilePath("settings.json");
            File.WriteAllText(
                configurationPath,
                "{\"ApiSettings\":{\"BASEURL\":\"https://example.test\",\"APIKEY\":\"dummy-key\"}}",
                Encoding.UTF8);

            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile(configurationPath, optional: false)
                .Build();
            ApiSettings settings = new();
            configuration.GetSection(nameof(ApiSettings)).Bind(settings);

            settings.BaseUrl.Should().Be("https://example.test");
            settings.ApiKey.Should().Be("dummy-key");
        }

        [Test]
        public void GivenLaterConfigurationSource_WhenBindingSettings_ThenLaterValuesOverrideEarlierValues()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ApiSettings:BaseUrl"] = "https://example.test/first",
                    ["ApiSettings:ApiKey"] = "first-key"
                })
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ApiSettings:BaseUrl"] = "https://example.test/second"
                })
                .Build();
            ApiSettings settings = new();
            configuration.GetSection(nameof(ApiSettings)).Bind(settings);

            settings.BaseUrl.Should().Be("https://example.test/second");
            settings.ApiKey.Should().Be("first-key");
        }
    }
}
