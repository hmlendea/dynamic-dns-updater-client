using System.IO;
using System.Text;

using FluentAssertions;

using NUnit.Framework;

using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using DynamicDnsUpdater.Client.IntegrationTests.Helpers;
using DynamicDnsUpdater.Client.Logging;

namespace DynamicDnsUpdater.Client.IntegrationTests.Logging
{
    [TestFixture]
    public sealed class LoggerSinkIntegrationTests
    {
        [Test]
        public void GivenFileLoggingEnabled_WhenWritingAnInfoEvent_ThenTheConfiguredFileContainsTheEvent()
        {
            using TemporaryDirectory directory = new();
            string logPath = directory.FilePath("application.log");
            NuciLoggerSettings settings = BuildSettings(logPath, isFileOutputEnabled: true);
            NuciLogger logger = new(settings);

            logger.Info(
                MyOperation.UpdateDnsRecord,
                OperationStatus.Success,
                [new(MyLogInfoKey.DomainName, "test.nucilandia.ro")]);

            File.Exists(logPath).Should().BeTrue();
            string contents = File.ReadAllText(logPath, Encoding.UTF8);
            contents.Should().Contain("UpdateDnsRecord");
            contents.Should().Contain("SUCCESS");
            contents.Should().Contain("test.nucilandia.ro");
        }

        [Test]
        public void GivenFileLoggingDisabled_WhenWritingAnInfoEvent_ThenNoLogFileIsCreated()
        {
            using TemporaryDirectory directory = new();
            string logPath = directory.FilePath("application.log");
            NuciLogger logger = new(BuildSettings(logPath, isFileOutputEnabled: false));

            logger.Info(MyOperation.UpdateDnsRecord, OperationStatus.Success);

            File.Exists(logPath).Should().BeFalse();
        }

        [Test]
        public void GivenMinimumLevelError_WhenWritingInfoAndErrorEvents_ThenOnlyTheErrorIsPersisted()
        {
            using TemporaryDirectory directory = new();
            string logPath = directory.FilePath("application.log");
            NuciLoggerSettings settings = BuildSettings(logPath, isFileOutputEnabled: true);
            settings.MinimumLevel = LogLevel.Error;
            NuciLogger logger = new(settings);

            logger.Info(MyOperation.UpdateDnsRecord, OperationStatus.Success);
            logger.Error(MyOperation.UpdateDnsRecord, OperationStatus.Failure);

            string contents = File.ReadAllText(logPath, Encoding.UTF8);
            contents.Should().Contain("ERROR");
            contents.Should().NotContain("INFO");
        }

        [Test]
        public void GivenSensitiveBaseLoggerKey_WhenWritingAValue_ThenTheValueIsObfuscated()
        {
            using TemporaryDirectory directory = new();
            string logPath = directory.FilePath("application.log");
            NuciLogger logger = new(BuildSettings(logPath, isFileOutputEnabled: true));
            SensitiveLogInfoKey key = new("Secret");

            logger.Info(
                MyOperation.UpdateDnsRecord,
                OperationStatus.Success,
                [new(key, "dummy-secret-value")]);

            string contents = File.ReadAllText(logPath, Encoding.UTF8);
            contents.Should().Contain("dumm*****ue");
            contents.Should().NotContain("dummy-secret-value");
        }

        private static NuciLoggerSettings BuildSettings(string logPath, bool isFileOutputEnabled)
            => new()
            {
                LogFilePath = logPath,
                IsFileOutputEnabled = isFileOutputEnabled,
                MinimumLevel = LogLevel.Verbose,
                LogLineFormat = "{2}|{3}"
            };
    }
}
