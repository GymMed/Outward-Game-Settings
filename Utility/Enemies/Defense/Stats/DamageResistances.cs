namespace OutwardGameSettings.Utility.Enemies.Defense.Stats
{
    /// <summary>
    /// Damage resistances. Order matches Outward.DamageType.Types. SideLoader only applies first 6.
    /// Values are percents: 80 = 80% resistance, -100 = -100%, -40 = lightning vuln.
    /// </summary>
    public sealed class DamageResistances
    {
        public const int SideLoaderCount = 6;

        public float Physical;    // 0
        public float Ethereal;    // 1
        public float Decay;       // 2
        public float Electric;    // 3 (Lightning)
        public float Frost;       // 4
        public float Fire;        // 5
        public float DarkOLD;     // 6 (not SideLoader; runtime)
        public float LightOLD;    // 7 (not SideLoader; runtime)
        public float Raw;         // 8 (not SideLoader; runtime)

        public float Lightning { get => Electric; set => Electric = value; }

        public DamageResistances Clone()
        {
            return new DamageResistances
            {
                Physical = Physical, Ethereal = Ethereal, Decay = Decay, Electric = Electric,
                Frost = Frost, Fire = Fire, DarkOLD = DarkOLD, LightOLD = LightOLD, Raw = Raw
            };
        }

        /// <summary>SideLoader.SL_Character.Damage_Resists expects length 6.</summary>
        public float[] ToSideLoaderArray()
        {
            return new[] { Physical, Ethereal, Decay, Electric, Frost, Fire };
        }

        public float[] ToFullArray()
        {
            return new[] { Physical, Ethereal, Decay, Electric, Frost, Fire, DarkOLD, LightOLD, Raw };
        }

        public void SetFrom(System.Collections.Generic.IList<float> values)
        {
            if (values == null) return;
            if (values.Count > 0) Physical = values[0];
            if (values.Count > 1) Ethereal = values[1];
            if (values.Count > 2) Decay = values[2];
            if (values.Count > 3) Electric = values[3];
            if (values.Count > 4) Frost = values[4];
            if (values.Count > 5) Fire = values[5];
            if (values.Count > 6) DarkOLD = values[6];
            if (values.Count > 7) LightOLD = values[7];
            if (values.Count > 8) Raw = values[8];
        }
    }
}
