namespace Bannerlord.Cannons.BattleMechanics.Artillery.Components
{
    /// <summary>
    /// Tells the tick on which a siege weapon starts shooting, from whether it is shooting tick by tick.
    /// </summary>
    public class ShotDetector
    {
        private bool _wasShooting;

        public bool HasJustFired(bool isShooting)
        {
            bool hasJustFired = isShooting && !_wasShooting;
            _wasShooting = isShooting;

            return hasJustFired;
        }
    }
}
