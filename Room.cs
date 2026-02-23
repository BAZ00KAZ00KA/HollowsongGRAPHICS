using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HollowsongGRAPHICS
{
    public class Room
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string ShortDescription { get; set; }
        public bool IsDark { get; set; }
        public bool WasVisited { get; set; }
        public bool WasRevealed { get; set; } = false;
        public bool IsTakeable { get; set; } = false;

        public Action OnFirstEnter { get; set; }
        public Action OnEnter { get; set; }



        public Dictionary<string, Room> Exits { get; } = new Dictionary<string, Room>();
        public List<Item> Items { get; } = new List<Item>();

        public Action<string, string> OnLook;
        public Action<string> OnTake;
        public Action<string> OnOpen;

        public Encounter Encounter { get; set; }

        public string Enter(bool isLit)
        {
            var output = new StringBuilder();

            if (!WasVisited)
            {
                output.AppendLine(Description);
                WasVisited = true;
            }
            else
            {
                output.AppendLine(ShortDescription);
            }

            if (IsDark && !isLit)
            {
                output.AppendLine("\nDarkness presses in. You cannot see far.");
                return output.ToString();
            }

            AppendVisibleItems(output);

            return output.ToString();
        }

        private void AppendVisibleItems(StringBuilder output)
        {
            if (Items.Count == 0)
                return;

            output.AppendLine("\nYou see:");
            foreach (var item in Items)
            {
                output.AppendLine("- " + item.Name);
            }
        }
    }


}


