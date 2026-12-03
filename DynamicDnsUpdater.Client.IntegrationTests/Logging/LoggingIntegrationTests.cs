using System;
using System.Linq;

using FluentAssertions;

using NUnit.Framework;

using NuciLog.Core;

using DynamicDnsUpdater.Client.IntegrationTests.Helpers;
using DynamicDnsUpdater.Client.Logging;

namespace DynamicDnsUpdater.Client.IntegrationTests.Logging
{
    [TestFixture]
    public sealed class LoggingIntegrationTests
    {
        [Test]
        public void GivenStartedAndSuccessEvents_WhenLogged_ThenTheOperationAndStatusesAreWritten()
        {
            RecordingLogger logger = new();

            logger.Info(MyOperation.UpdateDnsRecord, OperationStatus.Started);
            logger.Info(MyOperation.UpdateDnsRecord, OperationStatus.Success);

            logger.Entries.Should().HaveCount(2);
            logger.Entries[0].Level.Should().Be(LogLevel.Info);
            logger.Entries[0].Message.Should().Contain("UpdateDnsRecord");
            logger.Entries[0].Message.Should().Contain("STARTED");
            logger.Entries[1].Message.Should().Contain("SUCCESS");
        }

        [Test]
        public void GivenFailureWithException_WhenLogged_ThenExceptionMetadataIsIncluded()
        {
            RecordingLogger logger = new();
            InvalidOperationException exception = new("The request failed.");

            logger.Error(
                MyOperation.UpdateDnsRecord,
                OperationStatus.Failure,
                exception,
                [new(MyLogInfoKey.DomainName, "test.nucilandia.ro")]);

            logger.Entries.Should().ContainSingle();
            logger.Entries[0].Level.Should().Be(LogLevel.Error);
            logger.Entries[0].Message.Should().Contain("FAILURE");
            logger.Entries[0].Message.Should().Contain("The request failed.");
            logger.Entries[0].Message.Should().Contain("test.nucilandia.ro");
        }

        [Test]
        public void GivenRepeatedKeys_WhenLogged_ThenTheLastValueIsRetained()
        {
            RecordingLogger logger = new();

            logger.Info(
                MyOperation.UpdateDnsRecord,
                OperationStatus.Success,
                [
                    new(MyLogInfoKey.Provider, "cloudflare"),
                    new(MyLogInfoKey.Provider, "route53")
                ]);

            logger.Entries.Single().Message.Should().Contain("Provider＝route53");
            logger.Entries.Single().Message.Should().NotContain("Provider＝cloudflare");
        }

        [Test]
        public void GivenMultilineLogData_WhenLogged_ThenNewlinesAreSanitised()
        {
            RecordingLogger logger = new();

            logger.Info(
                MyOperation.UpdateDnsRecord,
                OperationStatus.Started,
                [new(MyLogInfoKey.DomainName, "line-one\nline-two")]);

            logger.Entries.Single().Message.Should().Contain("line-one\\nline-two");
            logger.Entries.Single().Message.Should().NotContain("line-one\nline-two");
        }

        [Test]
        public void GivenAReusableCustomKey_WhenLogged_ThenItsNameIsPresentInTheMessage()
        {
            RecordingLogger logger = new();
            LogInfoKey customKey = new TestLogInfoKey("RequestValue");

            logger.Info(
                MyOperation.UpdateDnsRecord,
                OperationStatus.InProgress,
                [new(customKey, "192.0.2.42")]);

            logger.Entries.Single().Message.Should().Contain("RequestValue＝192.0.2.42");
        }
    }
}
