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
}
