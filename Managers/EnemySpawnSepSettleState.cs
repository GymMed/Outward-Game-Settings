using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using global::OutwardGameSettings.Utility.Enemies.Fixers;
using global::OutwardGameSettings.Utility.Enemies.Restore;
using global::OutwardGameSettings.Utility.Enemies.Restore.Gates;
using global::OutwardGameSettings.Utility.Enemies.Restore.Models;
using global::OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using global::OutwardGameSettings.Utility.Logging;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace OutwardGameSettings.Managers
{
            internal sealed class EnemySpawnSepSettleState
        {
            public bool Settled;
            public bool SepDetected;
            public bool SawPendingSepSkill;
            public float Elapsed;
            public float StableSeconds;
            public string Reason = "not-run";
        }
}
