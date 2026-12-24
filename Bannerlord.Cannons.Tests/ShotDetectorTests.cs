using Bannerlord.Cannons.BattleMechanics.Artillery.Components;
using FluentAssertions;
using Xunit;

namespace Bannerlord.Cannons.Tests;

public class ShotDetectorTests
{
    [Fact]
    public void HasJustFired_WeaponNotShooting_ReturnsFalse()
    {
        var shotDetector = new ShotDetector();

        shotDetector.HasJustFired(isShooting: false).Should().BeFalse();
    }

    [Fact]
    public void HasJustFired_WeaponStartsShooting_ReturnsTrue()
    {
        var shotDetector = new ShotDetector();
        shotDetector.HasJustFired(isShooting: false);

        shotDetector.HasJustFired(isShooting: true).Should().BeTrue();
    }

    [Fact]
    public void HasJustFired_WeaponStillShooting_ReturnsTrueOnlyOnce()
    {
        var shotDetector = new ShotDetector();
        shotDetector.HasJustFired(isShooting: true);

        shotDetector.HasJustFired(isShooting: true).Should().BeFalse();
    }

    [Fact]
    public void HasJustFired_WeaponShootsAgainAfterReloading_ReturnsTrueAgain()
    {
        var shotDetector = new ShotDetector();
        shotDetector.HasJustFired(isShooting: true);
        shotDetector.HasJustFired(isShooting: false);

        shotDetector.HasJustFired(isShooting: true).Should().BeTrue();
    }
}
