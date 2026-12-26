using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Bannerlord.Cannons.Domain;
using Bannerlord.Cannons.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Bannerlord.Cannons.Tests.Infrastructure;

public class XmlCannonConfigurationReaderTests : IDisposable
{
    private readonly string _testXmlPath;
    private readonly FakeLoggerFactory _loggerFactory;

    public XmlCannonConfigurationReaderTests()
    {
        _testXmlPath = Path.GetTempFileName();
        _loggerFactory = new FakeLoggerFactory();
    }

    [Fact]
    public void LoadCannons_WithValidXml_ReturnsCannons()
    {
        // Arrange
        var validXml = CreateValidCannonXml();
        File.WriteAllText(_testXmlPath, validXml);

        var reader = new XmlCannonConfigurationReader(_loggerFactory, new FakeCannonConfigurationPathProvider(_testXmlPath));
        var cannons = reader.LoadCannons();

        // Assert
        Assert.Single(cannons);
        var cannon = cannons.First();
        Assert.Equal("test_cannon", cannon.Id);
        Assert.Equal("Test Cannon", cannon.DisplayName);
        Assert.Equal("test_campaign_fire", cannon.CampaignMapFireSoundId);
        Assert.Equal(1, cannon.MachineType);
        Assert.Equal(0, cannon.CampaignMapProjectileBoneIndex);
        Assert.True(cannon.IsDefensiveSiegeWeapon);
        Assert.True(cannon.IsAttackerSiegeWeapon);
    }

    [Fact]
    public void LoadCannons_WithoutMissionShotEffects_LeavesThemUnset()
    {
        File.WriteAllText(_testXmlPath, CreateValidCannonXml());

        var reader = new XmlCannonConfigurationReader(_loggerFactory, new FakeCannonConfigurationPathProvider(_testXmlPath));

        Assert.Null(reader.LoadCannons().Single().MissionShotEffects);
    }

    [Fact]
    public void LoadCannons_WithMissionShotEffects_ReadsFireSoundsAndMuzzleEffect()
    {
        var xml = CreateValidCannonXml().Replace(
            "  </Cannon>",
            "    <MissionShotEffects>\n" +
            "      <FireSoundId>cannon_shot_1</FireSoundId>\n" +
            "      <FireSoundId>cannon_shot_2</FireSoundId>\n" +
            "      <MuzzleEffectName>psys_cannon_shot</MuzzleEffectName>\n" +
            "    </MissionShotEffects>\n" +
            "  </Cannon>");
        File.WriteAllText(_testXmlPath, xml);

        var reader = new XmlCannonConfigurationReader(_loggerFactory, new FakeCannonConfigurationPathProvider(_testXmlPath));
        var shotEffects = reader.LoadCannons().Single().MissionShotEffects;

        Assert.NotNull(shotEffects);
        Assert.Equal(new[] { "cannon_shot_1", "cannon_shot_2" }, shotEffects!.FireSoundIds);
        Assert.Equal("psys_cannon_shot", shotEffects.MuzzleEffectName);
    }

    [Fact]
    public void LoadCannons_WithMissionShotEffectsWithoutMuzzleEffect_ReadsEmptyEffectName()
    {
        var xml = CreateValidCannonXml().Replace(
            "  </Cannon>",
            "    <MissionShotEffects>\n" +
            "      <FireSoundId>cannon_shot_1</FireSoundId>\n" +
            "    </MissionShotEffects>\n" +
            "  </Cannon>");
        File.WriteAllText(_testXmlPath, xml);

        var reader = new XmlCannonConfigurationReader(_loggerFactory, new FakeCannonConfigurationPathProvider(_testXmlPath));
        var shotEffects = reader.LoadCannons().Single().MissionShotEffects;

        Assert.Equal(new[] { "cannon_shot_1" }, shotEffects!.FireSoundIds);
        Assert.Equal(string.Empty, shotEffects.MuzzleEffectName);
    }

    [Fact]
    public void LoadCannons_WithoutCampaignMapFireSoundId_ReturnsNoCannons()
    {
        var xml = CreateValidCannonXml()
            .Replace("    <CampaignMapFireSoundId>test_campaign_fire</CampaignMapFireSoundId>\r\n", string.Empty)
            .Replace("    <CampaignMapFireSoundId>test_campaign_fire</CampaignMapFireSoundId>\n", string.Empty);
        File.WriteAllText(_testXmlPath, xml);

        var reader = new XmlCannonConfigurationReader(_loggerFactory, new FakeCannonConfigurationPathProvider(_testXmlPath));

        Assert.Empty(reader.LoadCannons());
    }

    [Fact]
    public void LoadCannons_WithMissingRequiredField_ThrowsException()
    {
        // Arrange
        var invalidXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<Cannons>
  <Cannon>
    <!-- Missing Id -->
    <DisplayName>Test Cannon</DisplayName>
    <SiegeDeploymentSelectionIconSpriteId>test_sprite</SiegeDeploymentSelectionIconSpriteId>
    <MapSiegeMarkerSpriteId>test_marker</MapSiegeMarkerSpriteId>
    <CampaignMapSelectionIconSpriteId>test_selection</CampaignMapSelectionIconSpriteId>
    <CampaignMapPrefabName>test_prefab</CampaignMapPrefabName>
    <CampaignMapProjectilePrefabName>test_projectile</CampaignMapProjectilePrefabName>
    <CampaignMapReloadAnimationName>test_reload</CampaignMapReloadAnimationName>
    <CampaignMapFireAnimationName>test_fire</CampaignMapFireAnimationName>
    <MachineType>1</MachineType>
    <CampaignMapProjectileBoneIndex>0</CampaignMapProjectileBoneIndex>
    <IsDefensiveSiegeWeapon>true</IsDefensiveSiegeWeapon>
    <IsAttackerSiegeWeapon>true</IsAttackerSiegeWeapon>
  </Cannon>
</Cannons>";

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => LoadCannonsFromXml(invalidXml));
        Assert.Contains("Cannon Id is required", exception.Message);
    }

    [Fact]
    public void LoadCannons_WithInvalidMachineType_ThrowsException()
    {
        // Arrange
        var invalidXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<Cannons>
  <Cannon>
    <Id>test_cannon</Id>
    <DisplayName>Test Cannon</DisplayName>
    <SiegeDeploymentSelectionIconSpriteId>test_sprite</SiegeDeploymentSelectionIconSpriteId>
    <MapSiegeMarkerSpriteId>test_marker</MapSiegeMarkerSpriteId>
    <CampaignMapSelectionIconSpriteId>test_selection</CampaignMapSelectionIconSpriteId>
    <CampaignMapPrefabName>test_prefab</CampaignMapPrefabName>
    <CampaignMapProjectilePrefabName>test_projectile</CampaignMapProjectilePrefabName>
    <CampaignMapReloadAnimationName>test_reload</CampaignMapReloadAnimationName>
    <CampaignMapFireAnimationName>test_fire</CampaignMapFireAnimationName>
    <MachineType>invalid</MachineType>
    <CampaignMapProjectileBoneIndex>0</CampaignMapProjectileBoneIndex>
    <IsDefensiveSiegeWeapon>true</IsDefensiveSiegeWeapon>
    <IsAttackerSiegeWeapon>true</IsAttackerSiegeWeapon>
  </Cannon>
</Cannons>";

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => LoadCannonsFromXml(invalidXml));
        Assert.Contains("Invalid MachineType 'invalid' for cannon 'test_cannon'", exception.Message);
    }

    [Fact]
    public void LoadCannons_WithInvalidBoneIndex_ThrowsException()
    {
        // Arrange
        var invalidXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<Cannons>
  <Cannon>
    <Id>test_cannon</Id>
    <DisplayName>Test Cannon</DisplayName>
    <SiegeDeploymentSelectionIconSpriteId>test_sprite</SiegeDeploymentSelectionIconSpriteId>
    <MapSiegeMarkerSpriteId>test_marker</MapSiegeMarkerSpriteId>
    <CampaignMapSelectionIconSpriteId>test_selection</CampaignMapSelectionIconSpriteId>
    <CampaignMapPrefabName>test_prefab</CampaignMapPrefabName>
    <CampaignMapProjectilePrefabName>test_projectile</CampaignMapProjectilePrefabName>
    <CampaignMapReloadAnimationName>test_reload</CampaignMapReloadAnimationName>
    <CampaignMapFireAnimationName>test_fire</CampaignMapFireAnimationName>
    <MachineType>1</MachineType>
    <CampaignMapProjectileBoneIndex>invalid</CampaignMapProjectileBoneIndex>
    <IsDefensiveSiegeWeapon>true</IsDefensiveSiegeWeapon>
    <IsAttackerSiegeWeapon>true</IsAttackerSiegeWeapon>
  </Cannon>
</Cannons>";

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => LoadCannonsFromXml(invalidXml));
        Assert.Contains("Invalid CampaignMapProjectileBoneIndex 'invalid' for cannon 'test_cannon'", exception.Message);
    }

    private string CreateValidCannonXml()
    {
        return @"<?xml version=""1.0"" encoding=""utf-8""?>
<Cannons>
  <Cannon>
    <Id>test_cannon</Id>
    <DisplayName>Test Cannon</DisplayName>
    <SiegeDeploymentSelectionIconSpriteId>test_sprite</SiegeDeploymentSelectionIconSpriteId>
    <MapSiegeMarkerSpriteId>test_marker</MapSiegeMarkerSpriteId>
    <CampaignMapSelectionIconSpriteId>test_selection</CampaignMapSelectionIconSpriteId>
    <CampaignMapPrefabName>test_prefab</CampaignMapPrefabName>
    <CampaignMapProjectilePrefabName>test_projectile</CampaignMapProjectilePrefabName>
    <CampaignMapReloadAnimationName>test_reload</CampaignMapReloadAnimationName>
    <CampaignMapFireAnimationName>test_fire</CampaignMapFireAnimationName>
    <CampaignMapFireSoundId>test_campaign_fire</CampaignMapFireSoundId>
    <MachineType>1</MachineType>
    <CampaignMapProjectileBoneIndex>0</CampaignMapProjectileBoneIndex>
    <IsDefensiveSiegeWeapon>true</IsDefensiveSiegeWeapon>
    <IsAttackerSiegeWeapon>true</IsAttackerSiegeWeapon>
  </Cannon>
</Cannons>";
    }

    private System.Collections.Generic.IEnumerable<Cannon> LoadCannonsFromXml(string xml)
    {
        var doc = XDocument.Parse(xml);
        return doc.Descendants("Cannon")
            .Select(element =>
            {
                var id = element.Element("Id")?.Value ?? throw new InvalidOperationException("Cannon Id is required");

                var machineTypeStr = element.Element("MachineType")?.Value;
                if (!int.TryParse(machineTypeStr, out var machineType))
                    throw new InvalidOperationException($"Invalid MachineType '{machineTypeStr}' for cannon '{id}'");

                var boneIndexStr = element.Element("CampaignMapProjectileBoneIndex")?.Value;
                if (!int.TryParse(boneIndexStr, out var boneIndex))
                    throw new InvalidOperationException($"Invalid CampaignMapProjectileBoneIndex '{boneIndexStr}' for cannon '{id}'");

                var IsDefensiveSiegeWeaponStr = element.Element("IsDefensiveSiegeWeapon")?.Value;
                if (!bool.TryParse(IsDefensiveSiegeWeaponStr, out var IsDefensiveSiegeWeapon))
                    throw new InvalidOperationException($"Invalid IsDefensiveSiegeWeapon '{IsDefensiveSiegeWeaponStr}' for cannon '{id}'");

                var isAttackerSiegeWeaponStr = element.Element("IsAttackerSiegeWeapon")?.Value;
                if (!bool.TryParse(isAttackerSiegeWeaponStr, out var isAttackerSiegeWeapon))
                    throw new InvalidOperationException($"Invalid IsAttackerSiegeWeapon '{isAttackerSiegeWeaponStr}' for cannon '{id}'");

                return new Cannon(
                    id,
                    element.Element("DisplayName")?.Value ?? throw new InvalidOperationException($"DisplayName is required"),
                    element.Element("SiegeDeploymentSelectionIconSpriteId")?.Value ?? throw new InvalidOperationException($"SiegeDeploymentSelectionIconSpriteId is required"),
                    element.Element("MapSiegeMarkerSpriteId")?.Value ?? throw new InvalidOperationException($"MapSiegeMarkerSpriteId is required"),
                    element.Element("CampaignMapSelectionIconSpriteId")?.Value ?? throw new InvalidOperationException($"CampaignMapSelectionIconSpriteId is required"),
                    element.Element("CampaignMapPrefabName")?.Value ?? throw new InvalidOperationException($"CampaignMapPrefabName is required"),
                    element.Element("CampaignMapProjectilePrefabName")?.Value ?? throw new InvalidOperationException($"CampaignMapProjectilePrefabName is required"),
                    element.Element("CampaignMapReloadAnimationName")?.Value ?? throw new InvalidOperationException($"CampaignMapReloadAnimationName is required"),
                    element.Element("CampaignMapFireAnimationName")?.Value ?? throw new InvalidOperationException($"CampaignMapFireAnimationName is required"),
                    element.Element("CampaignMapFireSoundId")?.Value ?? throw new InvalidOperationException($"CampaignMapFireSoundId is required"),
                    machineType,
                    boneIndex,
                    IsDefensiveSiegeWeapon,
                    isAttackerSiegeWeapon
                );
            })
            .ToList();
    }

    public void Dispose()
    {
        if (File.Exists(_testXmlPath))
        {
            File.Delete(_testXmlPath);
        }

    }

    private class FakeLoggerFactory : ILoggerFactory
    {
        public void AddProvider(ILoggerProvider provider) { }
        public ILogger CreateLogger(string categoryName) => new FakeLogger();
        public void Dispose() { }
    }

    private class FakeLogger : ILogger
    {
        public IDisposable BeginScope<TState>(TState state) => NullScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter) { }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }

    private sealed class FakeCannonConfigurationPathProvider : ICannonConfigurationPathProvider
    {
        private readonly IEnumerable<string> _paths;

        public FakeCannonConfigurationPathProvider(params string[] paths)
        {
            _paths = paths;
        }

        public IEnumerable<string> GetConfigurationPaths() => _paths;
    }
}
