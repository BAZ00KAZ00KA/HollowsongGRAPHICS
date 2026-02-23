namespace HollowsongGRAPHICS
{
    public class Enemy
    {
        public string Name { get; set; } = string.Empty;
        public string Variant { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int MaxHealth { get; set; } = 1;
        public int AttackPower { get; set; } = 1;
        public int CurrentHealth { get; set; } = 1;
    }
}