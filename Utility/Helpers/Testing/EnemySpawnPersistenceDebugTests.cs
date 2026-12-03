#if DEBUG
using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enums;
using System;
using System.IO;

namespace OutwardGameSettings.Utility.Helpers.Testing
{
    public static class EnemySpawnPersistenceDebugTests
    {
        public static void Run()
        {
            int passed = 0;
            int failed = 0;

            RunTest("EnemySpawnSaveData XML round-trip preserves records + document SaveVersion", () =>
            {
                string tempPath = Path.Combine(Path.GetTempPath(), $"ogs_enemy_spawns_{Guid.NewGuid():N}.xml");
                try
                {
                    EnemySpawnSaveData data = new EnemySpawnSaveData();
                    data.Records.Add(new EnemySpawnRecord
                    {
                        SpawnedCharacterUID = "uid_1",
                        WaveType = EnemiesWaveTypes.Bandits.ToString(),
                        SpawnName = "Ambush Bandit",
                        PosX = 1f,
                        PosY = 2f,
                        PosZ = 3f,
                        EquipmentPrice = 123,
                        ScaleByPartyWealth = true,
                        IsDead = false
                    });

                    data.SaveVersion = EnemySpawnSaveData.CurrentSaveVersion;
                    Assert(XmlFileStore.Save(tempPath, data), "Save should succeed");
                    EnemySpawnSaveData loaded = XmlFileStore.Load<EnemySpawnSaveData>(tempPath);
                    Assert(loaded != null, "Loaded data should not be null");
                    Assert(loaded.Records.Count == 1, "Record count mismatch");
                    EnemySpawnRecord record = loaded.Records[0];
                    Assert(record.SpawnedCharacterUID == "uid_1", "UID mismatch");
                    Assert(record.WaveType == "Bandits", "WaveType mismatch");
                    Assert(loaded.SaveVersion == EnemySpawnSaveData.CurrentSaveVersion, "Document SaveVersion mismatch");
                    Assert(record.EquipmentPrice == 123, "EquipmentPrice mismatch");
                    Assert(record.ScaleByPartyWealth, "ScaleByPartyWealth mismatch");
                    Assert(!record.IsDead, "IsDead mismatch");
                }
                finally
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
            }, ref passed, ref failed);

            RunTest("Wave type names parse for persistence", () =>
            {
                Assert(Enum.TryParse("Bandits", true, out EnemiesWaveTypes bandits) && bandits == EnemiesWaveTypes.Bandits, "Bandits parse failed");
                Assert(Enum.TryParse("Troglodytes", true, out EnemiesWaveTypes trogs) && trogs == EnemiesWaveTypes.Troglodytes, "Troglodytes parse failed");
                Assert(Enum.TryParse("Skeletons", true, out EnemiesWaveTypes skeletons) && skeletons == EnemiesWaveTypes.Skeletons, "Skeletons parse failed");
                Assert(Enum.TryParse("Ghosts", true, out EnemiesWaveTypes ghosts) && ghosts == EnemiesWaveTypes.Ghosts, "Ghosts parse failed");
            }, ref passed, ref failed);

            RunTest("PathsManager builds character-owned enemy spawn path", () =>
            {
                string path = PathsManager.GetCharacterEnemySpawnsSceneFilePath("TestCharUID", "ChersoneseNewTerrain");
                Assert(!string.IsNullOrEmpty(path), "Path should not be empty");
                Assert(path.IndexOf("TestCharUID", StringComparison.OrdinalIgnoreCase) >= 0, "Path should contain character UID");
                Assert(path.EndsWith("ChersoneseNewTerrain.xml", StringComparison.OrdinalIgnoreCase), "Path should end with <SceneName>.xml");
                Assert(path.IndexOf("EnemySpawns", StringComparison.OrdinalIgnoreCase) >= 0, "Path should be under EnemySpawns directory");
            }, ref passed, ref failed);

            OutwardGameSettings.LogMessage($"[EnemySpawnPersistenceDebugTests] Passed: {passed}, Failed: {failed}");
            if (failed > 0)
                throw new Exception($"EnemySpawnPersistenceDebugTests failed: {failed}");
        }

        private static void RunTest(string name, Action test, ref int passed, ref int failed)
        {
            try
            {
                test();
                passed++;
                OutwardGameSettings.LogMessage($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                failed++;
                OutwardGameSettings.LogMessage($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }
    }
}
#endif
