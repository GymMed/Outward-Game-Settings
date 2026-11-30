using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enemies.Waves;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.Utility.Enums
{
    public enum EnemiesWaveTypes
    {
        Bandits,
        Troglodytes,
        Skeletons,
        Ghosts,
#if DEBUG
        Dummies,
        ArcherBandits,
        ArcherSkeletons,
        GunnerBandits,
        GunnerSkeletons
#endif
    }

    public static class EnemiesWaveTypesHelper
    {
        private static readonly Dictionary<EnemiesWaveTypes, EnemiesWave> _enemiesWaves = CreateWaves();

        public static Dictionary<EnemiesWaveTypes, EnemiesWave> EnemiesWaves => _enemiesWaves;

        private static Dictionary<EnemiesWaveTypes, EnemiesWave> CreateWaves()
        {
            Dictionary<EnemiesWaveTypes, EnemiesWave> waves = new Dictionary<EnemiesWaveTypes, EnemiesWave>
            {
                { EnemiesWaveTypes.Bandits, CreateWave(EnemiesWaveTypes.Bandits, new BanditsWave()) },
                { EnemiesWaveTypes.Troglodytes, CreateWave(EnemiesWaveTypes.Troglodytes, new TroglodytesWave()) },
                { EnemiesWaveTypes.Skeletons, CreateWave(EnemiesWaveTypes.Skeletons, new SkeletonsWave()) },
                { EnemiesWaveTypes.Ghosts, CreateWave(EnemiesWaveTypes.Ghosts, new GhostsWave()) },
#if DEBUG
                { EnemiesWaveTypes.Dummies, CreateWave(EnemiesWaveTypes.Dummies, new DummiesWave()) },
                { EnemiesWaveTypes.ArcherBandits, CreateSpecializedWave(EnemiesWaveTypes.ArcherBandits, EnemiesWaveTypes.Bandits, Weapon.WeaponType.Bow) },
                { EnemiesWaveTypes.ArcherSkeletons, CreateSpecializedWave(EnemiesWaveTypes.ArcherSkeletons, EnemiesWaveTypes.Skeletons, Weapon.WeaponType.Bow) },
                { EnemiesWaveTypes.GunnerBandits, CreateSpecializedWave(EnemiesWaveTypes.GunnerBandits, EnemiesWaveTypes.Bandits, Weapon.WeaponType.Pistol_OH) },
                { EnemiesWaveTypes.GunnerSkeletons, CreateSpecializedWave(EnemiesWaveTypes.GunnerSkeletons, EnemiesWaveTypes.Skeletons, Weapon.WeaponType.Pistol_OH) }
#endif
            };

            return waves;
        }

        private static T CreateWave<T>(EnemiesWaveTypes waveType, T wave) where T : EnemiesWave
        {
            wave.WaveType = waveType;
            return wave;
        }

        /// <summary>
        /// Normalizes serialized wave names. Debug-only specialized waves are mapped back to their
        /// base wave when the current build does not contain that enum value.
        /// </summary>
        public static bool TryNormalizeWaveTypeName(string waveTypeName, out string normalizedWaveTypeName)
        {
            normalizedWaveTypeName = waveTypeName ?? string.Empty;

            if (string.IsNullOrWhiteSpace(normalizedWaveTypeName))
                return false;

            if (Enum.TryParse(normalizedWaveTypeName, true, out EnemiesWaveTypes _))
                return true;

            if (normalizedWaveTypeName.IndexOf("GunnerBandits", StringComparison.OrdinalIgnoreCase) >= 0
                || normalizedWaveTypeName.IndexOf("ArcherBandits", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                normalizedWaveTypeName = EnemiesWaveTypes.Bandits.ToString();
                return true;
            }

            if (normalizedWaveTypeName.IndexOf("GunnerSkeletons", StringComparison.OrdinalIgnoreCase) >= 0
                || normalizedWaveTypeName.IndexOf("ArcherSkeletons", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                normalizedWaveTypeName = EnemiesWaveTypes.Skeletons.ToString();
                return true;
            }

            return false;
        }

        public static EnemiesWave CreateSpecializedWave(EnemiesWaveTypes specializedWaveType, EnemiesWaveTypes baseWaveType, Weapon.WeaponType weaponType)
        {
            AnyWeaponWave wave = null;

            switch(baseWaveType)
            {
                case EnemiesWaveTypes.Bandits:
                    {
                        wave = new BanditsWave();
                        break;
                    }
                case EnemiesWaveTypes.Skeletons:
                    {
                        wave = new SkeletonsWave();
                        break;
                    }
                case EnemiesWaveTypes.Troglodytes:
                default:
                    {
                        EnemiesWave fallback = new DummiesWave();
                        fallback.WaveType = specializedWaveType;
                        return fallback;
                    }                   
            }

            wave.WeaponTypes.Add(weaponType);
            wave.WaveType = specializedWaveType;

            return wave;
        }
    }
}
