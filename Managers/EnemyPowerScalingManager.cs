using SideLoader;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.Managers
{
    public class EnemyPowerScalingManager
    {
        private static EnemyPowerScalingManager _instance;

        private EnemyPowerScalingManager()
        {
        }

        public static EnemyPowerScalingManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new EnemyPowerScalingManager();

                return _instance;
            }
        }

        public void Init()
        {
            SL.OnSceneLoaded += () =>
            {
                _ = AISceneManager.Instance;
            };
        }
    }
}
