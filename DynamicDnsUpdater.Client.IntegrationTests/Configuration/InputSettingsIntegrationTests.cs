using System;

using FluentAssertions;

using NUnit.Framework;

using DynamicDnsUpdater.Client.Configuration;

namespace DynamicDnsUpdater.Client.IntegrationTests.Configuration
{
    [TestFixture]
    public sealed class InputSettingsIntegrationTests
    {
        [TestCase("--d", "--p")]
        [TestCase("--dn", "--pn")]
        [TestCase("--domain", "--provider")]
        [TestCase("--domain-name", "--provider-name")]
        public void GivenCanonicalOptions_WhenParsing_ThenBothValuesReachTheSettingsModel(
            string domainOption,
            string providerOption)
        {
            InputSettings settings = new([domainOption, "test.nucilandia.ro", providerOption, "cloudflare"]);

            settings.DomainName.Should().Be("test.nucilandia.ro");
            settings.ProviderName.Should().Be("cloudflare");
        }

        [Test]
        public void GivenOptionsInReverseOrder_WhenParsing_ThenBothValuesRemainAssociatedWithTheirOption()
        {
            InputSettings settings = new(["--provider", "route53", "--domain", "test.nucilandia.ro"]);

            settings.DomainName.Should().Be("test.nucilandia.ro");
            settings.ProviderName.Should().Be("route53");
        }

        [Test]
        public void GivenNoOptions_WhenParsing_ThenTheSettingsModelUsesEmptyDefaults()
        {
            InputSettings settings = new([]);

            settings.DomainName.Should().BeEmpty();
            settings.ProviderName.Should().BeEmpty();
        }

        [Test]
        public void GivenBlankValues_WhenParsing_ThenTheSettingsModelUsesEmptyValues()
        {
            InputSettings settings = new(["--domain", " ", "--provider-name", "\t"]);

            settings.DomainName.Should().BeEmpty();
            settings.ProviderName.Should().BeEmpty();
        }

        [Test]
        public void GivenDuplicateAliases_WhenParsing_ThenThePreferredAliasWinsAcrossOrdering()
        {
            InputSettings settings = new([
                "--domain-name", "preferred.example",
                "--domain", "other.example",
                "--provider-name", "cloudflare",
                "--provider", "route53"]);

            settings.DomainName.Should().Be("other.example");
            settings.ProviderName.Should().Be("route53");
        }

        [TestCase("--unknown")]
        [TestCase("--Domain")]
        [TestCase("--domain_name")]
        [TestCase("-domain")]
        [TestCase("domain")]
        public void GivenUnsupportedOptionSyntax_WhenParsing_ThenAnArgumentExceptionIsThrown(string option)
        {
            Action action = () => new InputSettings([option, "value"]);

            action.Should().Throw<ArgumentException>();
        }

        [TestCase("--domain")]
        [TestCase("--provider")]
        public void GivenAnOptionWithoutAValue_WhenParsing_ThenAnArgumentNullExceptionIsThrown(string option)
        {
            Action action = () => new InputSettings([option]);

            action.Should().Throw<ArgumentNullException>();
        }

        [Test]
        public void GivenAValueContainingSpaces_WhenParsing_ThenTheValueIsPreserved()
        {
            InputSettings settings = new(["--provider", "Yes Man"]);

            settings.ProviderName.Should().Be("Yes Man");
        }
    }
}
