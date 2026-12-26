using System.Collections.Generic;

namespace Bannerlord.Cannons.Domain
{
    /// <summary>
    /// What a cannon plays each time it fires in a mission: one of the fire sounds, picked at random, and a
    /// particle effect at the muzzle.
    /// </summary>
    public record ShotEffects(IReadOnlyList<string> FireSoundIds, string MuzzleEffectName);
}
