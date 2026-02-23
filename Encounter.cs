using System.Collections.Generic;

namespace HollowsongGRAPHICS
{
    public class Encounter
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<Enemy> Enemies { get; set; } = new List<Enemy>();
        public bool WasSeen { get; set; } = false;
    }
}