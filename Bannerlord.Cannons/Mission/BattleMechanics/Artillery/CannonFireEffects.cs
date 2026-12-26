using System.Linq;
using System.Reflection;
using Bannerlord.Cannons.BattleMechanics.Artillery.Components;
using Bannerlord.Cannons.DI;
using Bannerlord.Cannons.Infrastructure.Registry;
using Microsoft.Extensions.Logging;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.Cannons.BattleMechanics.Artillery
{
    /// <summary>
    /// Makes another ranged siege weapon fire like a cannon from cannons.xml. Put it on the entity that holds the
    /// weapon's own script, such as a native ballista or a DLC ship ballista, and name the cannon. Each shot then
    /// plays one of that cannon's fire sounds in place of the weapon's own, and bursts its smoke at the muzzle.
    /// </summary>
    public class CannonFireEffects : ScriptComponentBehavior
    {
        // RangedSiegeWeapon plays this protected index when it fires
        private static readonly FieldInfo? FireSoundIndexField =
            typeof(RangedSiegeWeapon).GetField("FireSoundIndex", BindingFlags.NonPublic | BindingFlags.Instance);

        public string CannonId = "";

        private readonly ShotDetector _shotDetector = new();
        private RangedSiegeWeapon? _weapon;
        private int[] _fireSoundIndices = new int[0];
        private string _muzzleEffectName = "";
        private bool _isInitialised;

        public override TickRequirement GetTickRequirement() => TickRequirement.Tick | base.GetTickRequirement();

        protected override void OnTick(float dt)
        {
            // Not done in OnInit: the weapon sets its own fire sound there, and may do so after this script
            if (!_isInitialised)
            {
                Initialise();
            }

            if (_weapon == null || !_shotDetector.HasJustFired(_weapon.State == RangedSiegeWeapon.WeaponState.Shooting))
            {
                return;
            }

            PlayMuzzleSmoke();
            SetNextFireSound();
        }

        private void Initialise()
        {
            _isInitialised = true;
            _weapon = GameEntity.GetFirstScriptOfType<RangedSiegeWeapon>();
            var shotEffects = CannonsRuntimeServices.GetRequiredService<ICannonRegistry>().GetCannon(CannonId)?.MissionShotEffects;

            if (shotEffects == null)
            {
                CannonsRuntimeServices.GetRequiredService<ILoggerFactory>().CreateLogger<CannonFireEffects>().LogWarning(
                    "Cannon '{CannonId}' has no MissionShotEffects in cannons.xml: '{Entity}' keeps its own fire sound.",
                    CannonId,
                    GameEntity.Name);
                return;
            }

            _fireSoundIndices = shotEffects.FireSoundIds
                .Select(SoundEvent.GetEventIdFromString)
                .Where(soundIndex => soundIndex >= 0)
                .ToArray();
            _muzzleEffectName = shotEffects.MuzzleEffectName;

            SetNextFireSound();
        }

        private void SetNextFireSound()
        {
            if (_weapon == null || FireSoundIndexField == null || _fireSoundIndices.Length == 0)
            {
                return;
            }

            int fireSoundIndex = _fireSoundIndices[MBRandom.RandomInt(_fireSoundIndices.Length)];
            FireSoundIndexField.SetValue(_weapon, fireSoundIndex);
        }

        private void PlayMuzzleSmoke()
        {
            if (string.IsNullOrEmpty(_muzzleEffectName))
            {
                return;
            }

            var muzzle = GameEntity.CollectChildrenEntitiesWithTag(RangedSiegeWeapon.ProjectileTag).FirstOrDefault();

            if (!muzzle.IsValid)
            {
                return;
            }

#if IS_MULTIPLAYER_BUILD
            Mission.Current.AddParticleSystemBurstByName(_muzzleEffectName, muzzle.GetGlobalFrame(), true);
#else
            Mission.Current.AddParticleSystemBurstByName(_muzzleEffectName, muzzle.GetGlobalFrame(), false);
#endif
        }
    }
}
