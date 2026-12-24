using System.Linq;
using System.Reflection;
using Bannerlord.Cannons.BattleMechanics.Artillery.Components;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.Cannons.BattleMechanics.Artillery
{
    /// <summary>
    /// Makes another ranged siege weapon fire like a cannon. Put it on the entity that holds the weapon's own
    /// script, such as a native ballista or a DLC ship ballista. Each shot then plays a cannon report in place
    /// of the weapon's own fire sound, and bursts smoke at the muzzle.
    /// </summary>
    public class CannonFireEffects : ScriptComponentBehavior
    {
        // RangedSiegeWeapon plays this protected index when it fires
        private static readonly FieldInfo? FireSoundIndexField =
            typeof(RangedSiegeWeapon).GetField("FireSoundIndex", BindingFlags.NonPublic | BindingFlags.Instance);

        public string FireSoundID = "mortar_shot_1";
        public string FireSoundID2 = "mortar_shot_2";
        public string CannonShotExplosionEffect = "";

        private readonly ShotDetector _shotDetector = new();
        private RangedSiegeWeapon? _weapon;
        private int[] _fireSoundIndices = new int[0];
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
            _fireSoundIndices = new[] { FireSoundID, FireSoundID2 }
                .Where(soundId => !string.IsNullOrEmpty(soundId))
                .Select(SoundEvent.GetEventIdFromString)
                .Where(soundIndex => soundIndex >= 0)
                .ToArray();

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
            if (string.IsNullOrEmpty(CannonShotExplosionEffect))
            {
                return;
            }

            var muzzle = GameEntity.CollectChildrenEntitiesWithTag(RangedSiegeWeapon.ProjectileTag).FirstOrDefault();

            if (!muzzle.IsValid)
            {
                return;
            }

#if IS_MULTIPLAYER_BUILD
            Mission.Current.AddParticleSystemBurstByName(CannonShotExplosionEffect, muzzle.GetGlobalFrame(), true);
#else
            Mission.Current.AddParticleSystemBurstByName(CannonShotExplosionEffect, muzzle.GetGlobalFrame(), false);
#endif
        }
    }
}
