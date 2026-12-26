namespace Bannerlord.Cannons.Domain
{
public record Cannon(
    string Id,
    string DisplayName,
    string SiegeDeploymentSelectionIconSpriteId,
    string MapSiegeMarkerSpriteId,
        string CampaignMapSelectionIconSpriteId,
        string CampaignMapPrefabName,
        string CampaignMapProjectilePrefabName,
    string CampaignMapReloadAnimationName,
    string CampaignMapFireAnimationName,
    string CampaignMapFireSoundId,
    int MachineType,
    int CampaignMapProjectileBoneIndex,
    bool IsDefensiveSiegeWeapon,
    bool IsAttackerSiegeWeapon
)
{
    public ShotEffects? MissionShotEffects { get; init; }
}
}
