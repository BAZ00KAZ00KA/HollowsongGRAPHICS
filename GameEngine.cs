using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HollowsongGRAPHICS
{
    // Minimal helper types used by GameEngine
    public class Ability
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsUnlocked { get; set; } = false;
    }

    public class CommandResult
    {
        public string OutputText { get; set; } = string.Empty;
        public string ActionText { get; set; } = string.Empty;
    }

    internal class Command
    {
        public string Verb { get; set; } = string.Empty;
        public string DirectObject { get; set; } = string.Empty;
        public string IndirectObject { get; set; } = string.Empty;
    }

    public class PhysicalAttack
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int MinDamage { get; set; } = 1;
        public int MaxDamage { get; set; } = 1;
        public bool IsUnlocked { get; set; } = false;
    }

    public class GameEngine
    {
        private sealed class CombatState
        {
            public bool IsActive { get; set; }
            public Encounter Encounter { get; set; }
            public int PlayerHealth { get; set; }
            public int PlayerMaxHealth { get; set; }
        }

        private readonly Dictionary<string, Room> _rooms = new Dictionary<string, Room>();
        private readonly Random _rng = new Random();

        // player state
        private Room _currentRoom;
        private Room _previousRoom;
        private readonly List<Item> _inventory = new List<Item>();

        // items / flags that are referenced across commands
        private Item _lamp;
        private Item _torch;
        private Item _forestNote;
        private Item _sigilOfReflection;
        private Item _cathedralGate;

        private bool _cathedralGateOpened = false;
        private bool _kneelingFieldAmbushTriggered = false;
        private bool _sigilOfReflectionRingInspected = false;
        private bool _ringSigilOfReflectionVisionSeen = false;
        private bool _gatePassageLineShown = false;

        private readonly Dictionary<string, Ability> _abilities = new Dictionary<string, Ability>();
        private readonly List<PhysicalAttack> _physicalAttacks = new List<PhysicalAttack>();
        private readonly CombatState _combatState = new CombatState();

        public Room CurrentRoom
        {
            get { return _currentRoom; }
        }

        public GameEngine()
        {
            SetupWorld();
        }

        // Compatibility wrappers used by existing UI code (MainWindow.xaml.cs)
        public string GetRoomDescription()
        {
            return _currentRoom != null ? _currentRoom.Enter(IsRoomLit()) : string.Empty;
        }

        public string ProcessInput(string input)
        {
            // keep older API stable; forward to the newer ProcessCommand
            return ProcessCommand(input);
        }

        public CommandResult ProcessCommandForUi(string input)
        {
            string outputText = ProcessCommand(input);
            string actionText = BuildActionSummary(input, outputText);

            return new CommandResult
            {
                OutputText = outputText,
                ActionText = actionText
            };
        }

        private string BuildActionSummary(string rawInput, string outputText)
        {
            string input = Normalize(rawInput);
            var command = ParseCommand(input);

            if (command == null || string.IsNullOrEmpty(command.Verb))
                return string.Empty;

            var verbAliases = new Dictionary<string, string>
            {
                { "get", "take" }, { "grab", "take" }, { "pick", "take" }, { "pickup", "take" },
                { "discard", "drop" }, { "place", "put" }, { "insert", "put" }, { "attach", "combine" },
                { "examine", "look" }, { "inspect", "look" },
                { "walk", "go" }, { "move", "go" },
                { "i", "inventory" }, { "inv", "inventory" },
                { "press", "solve" }, { "push", "solve" }, { "touch", "solve" }, { "activate", "solve" }, { "use", "solve" }, { "manipulate", "solve" },
                { "hit", "attack" }, { "strike", "attack" }, { "fight", "attack" },
                { "read", "read" }
            };

            var directionAliases = new Dictionary<string, string>
            {
                { "n", "north" }, { "s", "south" }, { "e", "east" }, { "w", "west" }
            };

            string verb = command.Verb;
            string target = command.DirectObject;

            if (verbAliases.ContainsKey(verb))
                verb = verbAliases[verb];

            if (directionAliases.ContainsKey(verb))
            {
                target = directionAliases[verb];
                verb = "go";
            }

            if (verb == "take" && (outputText == null || !outputText.Contains("You take the ")))
                return string.Empty;

            if (verb == "read" && (outputText == null || !outputText.Contains("You read")))
                return string.Empty;

            if (verb == "look" && (string.IsNullOrWhiteSpace(target) || target == "around" || target == "room"))
                return "You look around.";

            switch (verb)
            {
                case "look":
                    if (target == "note")
                        return "You read the note.";
                    return "You look at the " + target + ".";
                case "read":
                    return string.IsNullOrEmpty(target) ? "You try to read something." : "You read the " + target + ".";
                case "go":
                    return string.IsNullOrEmpty(target) ? "You hesitate." : "You go " + target + ".";
                case "take":
                    return string.IsNullOrEmpty(target) ? "You reach for something." : "You take the " + target + ".";
                case "drop":
                    return string.IsNullOrEmpty(target) ? "You fumble with your pack." : "You drop the " + target + ".";
                case "open":
                    return string.IsNullOrEmpty(target) ? "You try to open something." : "You open the " + target + ".";
                case "inventory":
                    return "You check your inventory.";
                case "light":
                    return string.IsNullOrEmpty(target) ? "You try to light something." : "You light the " + target + ".";
                case "extinguish":
                    return string.IsNullOrEmpty(target) ? "You try to extinguish something." : "You extinguish the " + target + ".";
                case "attack":
                    return string.IsNullOrEmpty(target) ? "You attack." : "You attack with " + target + ".";
                default:
                    return string.IsNullOrEmpty(target) ? "You try to " + verb + "." : "You try to " + verb + " the " + target + ".";
            }
        }

        public string GetPhysicalAttacksForUi()
        {
            var availableAttacks = _physicalAttacks.Where(a => a.IsUnlocked).ToList();
            if (availableAttacks.Count == 0)
                return "You have no physical attacks available.";

            var output = new StringBuilder();
            output.AppendLine("Physical attacks:");
            foreach (var attack in availableAttacks)
            {
                output.AppendLine("- " + attack.Name + " (" + attack.MinDamage + "-" + attack.MaxDamage + "): " + attack.Description);
            }

            return output.ToString().TrimEnd();
        }

        public void UnlockPhysicalAttack(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return;

            var attack = _physicalAttacks.FirstOrDefault(a => Normalize(a.Name) == Normalize(name));
            if (attack != null)
                attack.IsUnlocked = true;
        }

        private void InitializeCombat()
        {
            _physicalAttacks.Clear();
            _physicalAttacks.Add(new PhysicalAttack
            {
                Name = "Strike",
                Description = "A quick, reliable weapon strike.",
                MinDamage = 2,
                MaxDamage = 4,
                IsUnlocked = true
            });

            _physicalAttacks.Add(new PhysicalAttack
            {
                Name = "Heavy Slash",
                Description = "A slower blow with higher impact.",
                MinDamage = 4,
                MaxDamage = 7,
                IsUnlocked = false
            });

            _combatState.PlayerMaxHealth = 30;
            _combatState.PlayerHealth = _combatState.PlayerMaxHealth;
        }

        private void StartCombat(Encounter encounter)
        {
            if (encounter == null || _combatState.IsActive)
                return;

            _combatState.IsActive = true;
            _combatState.Encounter = encounter;

            if (_combatState.PlayerMaxHealth <= 0)
                _combatState.PlayerMaxHealth = 30;

            if (_combatState.PlayerHealth <= 0)
                _combatState.PlayerHealth = _combatState.PlayerMaxHealth;

            foreach (var enemy in encounter.Enemies)
                enemy.CurrentHealth = enemy.MaxHealth;
        }

        private void EndCombat()
        {
            _combatState.IsActive = false;
            _combatState.Encounter = null;
        }

        private void PerformPhysicalAttack(string attackName, StringBuilder output)
        {
            if (!_combatState.IsActive || _combatState.Encounter == null)
            {
                output.AppendLine("There is nothing to fight.");
                return;
            }

            var availableAttacks = _physicalAttacks.Where(a => a.IsUnlocked).ToList();
            if (availableAttacks.Count == 0)
            {
                output.AppendLine("You have no physical attacks available.");
                return;
            }

            PhysicalAttack attack = null;
            if (!string.IsNullOrWhiteSpace(attackName))
                attack = availableAttacks.FirstOrDefault(a => Normalize(a.Name) == Normalize(attackName));

            if (attack == null)
                attack = availableAttacks[0];

            var target = _combatState.Encounter.Enemies.FirstOrDefault(e => e.CurrentHealth > 0);
            if (target == null)
            {
                output.AppendLine("There is nothing left to fight.");
                EndCombat();
                return;
            }

            int damage = _rng.Next(attack.MinDamage, attack.MaxDamage + 1);
            target.CurrentHealth = Math.Max(0, target.CurrentHealth - damage);

            output.AppendLine("You use " + attack.Name + " on " + target.Name + " for " + damage + " damage.");

            if (target.CurrentHealth <= 0)
                output.AppendLine(target.Name + " falls.");

            if (_combatState.Encounter.Enemies.All(e => e.CurrentHealth <= 0))
            {
                output.AppendLine("The encounter ends.");
                EndCombat();
            }
        }

        private void SetupWorld()
        {
            // create abilities
            _abilities.Clear();
            _abilities["reflection"] = new Ability
            {
                Name = "Reflection",
                Description = "Allows you to reflect inward and view your current stats.",
                IsUnlocked = false
            };

            InitializeCombat();

            // create items
            _lamp = new Item
            {
                Name = "lamp",
                Description = "An old brass oil lamp.",
                ShortDescription = "A tarnished lamp sits on the stump.",
                IsLightSource = true,
                IsLit = false,
                IsTakeable = true
            };

            _torch = new Item
            {
                Name = "torch",
                Description = "A wooden torch wrapped in oil-soaked cloth.",
                ShortDescription = "A soot-stained torch rests here.",
                IsTakeable = true,
                IsLightSource = true,
                IsLit = true
            };

            _forestNote = new Item
            {
                Name = "note",
                Description = "A weathered note nailed to a tree. You might be able to read it.",
                ShortDescription = "A weathered note is nailed to a tree.",
                IsReadable = true,
                IsTakeable = true 
            };

            _sigilOfReflection = new Item
            {
                Name = "sigil of reflection",
                Aliases = new List<string> { "ring", "sigil" },
                Description = "Long lost to the forests where the old ruins lie, the Sigil does not grant power, only insight and entry.",
                ShortDescription = "A tarnished ring etched with symbols.",
                IsWearable = true
            };

            _cathedralGate = new Item
            {
                Name = "cathedral gate",
                Aliases = new List<string> { "gate", "door" },
                Description = "A massive cathedral gate sealed shut.",
                ShortDescription = "The sealed gate stands unmoving.",
                IsTakeable = false
            };

            CreateRooms();
            LinkRooms();

            // place items in rooms
            _rooms["forest"].Items.Add(_lamp);
            _rooms["forest"].Items.Add(_forestNote);
            _rooms["forestClearing"].Items.Add(_sigilOfReflection);
            _rooms["shatteredGate"].Items.Add(_cathedralGate);

            // initial player location
            _currentRoom = _rooms["forest"];
            _previousRoom = null;
        }

        private string GetItemInteractionText(Item item, string fullText, string shortText = null)
        {
            if (item == null)
                return string.Empty;

            if (!item.WasInteracted)
            {
                item.WasInteracted = true;
                return fullText;
            }

            if (!string.IsNullOrWhiteSpace(shortText))
                return shortText;

            if (!string.IsNullOrWhiteSpace(item.ShortDescription))
                return item.ShortDescription;

            return fullText;
        }

        private void CreateRooms()
        {
            _rooms.Clear();

            _rooms["forest"] = new Room
            {
                Name = "Forest",
                Description = "\nThe forest looms in silence. Crooked trees knot together overhead, strangling the light until only a sickly glow remains." +
                              "\nSap leaks from split trunks, and the earth is thick with rot, bones, and half swallowed relics of those who came before." +
                              "\nNothing moves - yet you feel the woods shift its gaze toward you, patient and hungry." +
                              "\n\nThere is an old brass lamp left on a rotten stump. A weathered paper is nailed to a tree." +
                              "\n\nTo the north a narrow path winds deeper into the forest." +
                              "\nTo the south a massive cathedral gate.",
                ShortDescription = "\nYou are in a decrepit forest.",
                IsDark = false,
                WasVisited = false
            };

            _rooms["forestClearing"] = new Room
            {
                Name = "Forest Clearing",
                Description = "\nYou find a clearing in the forest. The ground is littered with broken roots and scattered bones. At the center lies a skeleton in tattered armor, half-buried in moss and dirt. Its hand is outstretched, fingers curled around a thin tarnished ring etched with shifting symbols." +
                              "\nThe air feels thick, heavy with the weight of memory. You sense something watching as you approach." +
                              "\n\nThere is a narrow path leading to the south.",
                ShortDescription = "\nYou find a small clearing in the forest.",
                IsDark = false,
                WasVisited = false
            };

            _rooms["shatteredGate"] = new Room
            {
                Name = "The Shattered Processional Gate",
                Description = "\nA massive cathedral gate looms before you. The stone is crumbling yet somehow it remains sealed shut. Statues of robed pilgrims flank the entrance — each carved mid-kneel. Their faces are worn smooth. Golden dust leaks from the crack beneath the gate." +
                              "\nYour footsteps glow faintly behind you. A faint choir hum fades in and out.",
                ShortDescription = "\nYou stand before the gate.",
                IsDark = false,
                WasVisited = false,
                IsTakeable = false
            };

            _rooms["kneelingField"] = new Room
            {
                Name = "Field of Kneeling Stone",
                Description = "\nYou step into a vast graveyard of stone figures. Hundreds of robed pilgrims kneel in silent rows, all facing deeper into the cathedral grounds. Their faces have been worn smooth by time." +
                              "\nA strange stillness presses against your ears. Though carved from stone, you cannot shake the feeling they are aware of you." +
                              "\nYour footsteps glow faintly behind you.",
                ShortDescription = "\nYou stand among the kneeling stone pilgrims.",
                IsDark = false,
                WasVisited = false
            };

            _rooms["offeringTrenches"] = new Room
            {
                Name = "The Offering Trenches",
                Description = "\nA long, rectangular trench cuts through the open earth, its edges too straight and deliberate to be natural. The surrounding ground is trampled and worn, as though many feet once gathered here." +
                              "\n\nInside, the bones are arranged in careful rows beneath the open sky. Each skeleton lies side by side, hands folded, skulls turned upward. Every skull bears the same carved mark — a star etched deep into the bone." +
                              "\n\nGolden roots thread through the remains, rising from the soil and winding through ribs and empty eye sockets. They glow faintly, even in daylight, pulsing with a slow, steady rhythm." +
                              "\n\nThere is no sign of struggle." +
                              "\n\nThese were not graves." +
                              "\n\nThey were offerings.",
                ShortDescription = "\nA long rectangular pit dug into the earth.",
                IsDark = false,
                WasVisited = false
            };  

            _rooms["offeringTrenchEast"] = new Room
            {
                Name = "The Eastern Offering Trench",
                Description = string.Empty,
                ShortDescription = "\nA second trench carved into the earth.",
                IsDark = false,
                WasVisited = false
            };

            _rooms["kneelingField"].Encounter = new Encounter
            {
                Name = "Pilgrim Husk Patrol",
                Description = "A patrol of Pilgrim Husks shambles in formation: three Husks and one stronger Fervent Husk.",
                Enemies = new List<Enemy>
                {
                    new Enemy { Name = "Pilgrim Husk", Description = "A brittle husk with hollow eyes.", MaxHealth = 10, AttackPower = 2 },
                    new Enemy { Name = "Pilgrim Husk", Description = "A brittle husk with hollow eyes.", MaxHealth = 10, AttackPower = 2 },
                    new Enemy { Name = "Pilgrim Husk", Description = "A brittle husk with hollow eyes.", MaxHealth = 10, AttackPower = 2 },
                    new Enemy { Name = "Pilgrim Husk", Variant = "Fervent Husk", Description = "A stronger husk still flickering with zeal.", MaxHealth = 16, AttackPower = 3 }
                }
            };
        }

        private void AppendEncounter(StringBuilder output, Room room)
        {
            if (room == null || room.Encounter == null || room.Encounter.WasSeen)
                return;

            output.AppendLine("\n" + room.Encounter.Name);
            if (!string.IsNullOrWhiteSpace(room.Encounter.Description))
                output.AppendLine(room.Encounter.Description);

            room.Encounter.WasSeen = true;
            StartCombat(room.Encounter);
        }

        private void LinkRooms()
        {
            // clear exits and re-link
            foreach (var r in _rooms.Values)
            {
                r.Exits.Clear();
            }

            _rooms["shatteredGate"].Exits["north"] = _rooms["forest"];
            _rooms["forest"].Exits["south"] = _rooms["shatteredGate"];

            _rooms["forest"].Exits["north"] = _rooms["forestClearing"];
            _rooms["forestClearing"].Exits["south"] = _rooms["forest"];

            _rooms["kneelingField"].Exits["east"] = _rooms["offeringTrenches"];
            _rooms["offeringTrenches"].Exits["west"] = _rooms["kneelingField"];

            _rooms["offeringTrenches"].Exits["east"] = _rooms["offeringTrenchEast"];
            _rooms["offeringTrenchEast"].Exits["west"] = _rooms["offeringTrenches"];
        }

        private bool IsRoomLit()
        {
            return !_currentRoom.IsDark ||
                   _inventory.Any(i => i.IsLightSource && i.IsLit);
        }

        private static string Normalize(string input)
        {
            if (input == null)
                return string.Empty;

            string cleaned = new string(input.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)).ToArray());

            return cleaned.ToLowerInvariant()
                          .Replace(" the ", " ")
                          .Replace(" at ", " ")
                          .Replace(" to ", " ")
                          .Trim();
        }

        private Command ParseCommand(string input)
        {
            var words = (input ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length <= 0)
                return new Command();

            var ignoredWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "the",
                "a",
                "an",
                "to",
                "at"
            };

            string verb = Normalize(words[0]);
            var remainingWords = words.Skip(1)
                                      .Select(Normalize)
                                      .Where(word => !string.IsNullOrWhiteSpace(word) && !ignoredWords.Contains(word))
                                      .ToList();

            var cmd = new Command
            {
                Verb = verb,
                DirectObject = remainingWords.Count > 0 ? string.Join(" ", remainingWords) : string.Empty,
                IndirectObject = string.Empty
            };

            return cmd;
        }

        private string ProcessCommand(string input)
        {
            Item FindItemByName(string itemName, bool searchInventory, bool searchRoom)
            {
                if (string.IsNullOrWhiteSpace(itemName))
                    return null;

                string normalized = Normalize(itemName);

                bool Matches(Item item)
                {
                    if (Normalize(item.Name) == normalized)
                        return true;

                    if (item.Aliases != null && item.Aliases.Any(a => Normalize(a) == normalized))
                        return true;

                    return false;
                }

                if (searchRoom)
                {
                    var roomItem = _currentRoom.Items.FirstOrDefault(Matches);
                    if (roomItem != null)
                        return roomItem;
                }

                if (searchInventory)
                {
                    var invItem = _inventory.FirstOrDefault(Matches);
                    if (invItem != null)
                        return invItem;
                }

                return null;
            }

            string DoExamine(string itemName)
            {
                if (string.IsNullOrWhiteSpace(itemName) || itemName == "around" || itemName == "room")
                    return BuildRoomLookOutput();

                if (!IsRoomLit())
                    return "It's too dark to see anything.";

                var item = FindItemByName(itemName, true, true);
                if (item == null)
                    return "You see nothing special.";

                return GetItemInteractionText(item, item.Description);
            }

            string DoRead(string itemName)
            {
                if (string.IsNullOrWhiteSpace(itemName))
                    return "Read what?";

                var item = FindItemByName(itemName, true, true);
                if (item == null)
                    return "You don't see that here.";

                if (!item.IsReadable)
                    return "There's nothing written on that.";

                if (item.Name == "note")
                {
                    string noteText = "You read the note nailed to the tree. It says:\n\"Welcome to the world of Hollowsong, Traveler.\"";
                    string noteShort = "You've already read the note.";
                    return GetItemInteractionText(item, noteText, noteShort);
                }

                return GetItemInteractionText(item, item.Description);
            }

            string DoTake(string itemName)
            {
                if (!IsRoomLit())
                    return "It's too dark to see anything.";

                if (string.IsNullOrWhiteSpace(itemName))
                    return "Take what?";

                var item = FindItemByName(itemName, false, true);
                if (item == null)
                    return "You don't see that here.";

                if (!item.IsTakeable)
                    return "You can't take that.";

                _currentRoom.Items.Remove(item);
                _inventory.Add(item);

                var takeOutput = new StringBuilder();
                takeOutput.AppendLine("You take the " + item.Name + ".");

                if (item.IsLightSource)
                {
                    item.IsLit = false;
                    takeOutput.AppendLine("The flame dies out when put in your inventory.");
                }

                return takeOutput.ToString().TrimEnd();
            }

            string DoDrop(string itemName)
            {
                if (string.IsNullOrWhiteSpace(itemName))
                    return "Drop what?";

                var item = FindItemByName(itemName, true, false);
                if (item == null)
                    return "You are not carrying that.";

                _inventory.Remove(item);
                _currentRoom.Items.Add(item);
                return "You drop the " + item.Name + ".";
            }

            string LightSourceCommand(bool light)
            {
                var localCmd = ParseCommand(input); // Renamed from 'cmd' to 'localCmd'
                var item = FindItemByName(localCmd.DirectObject, true, false);
                if (string.IsNullOrWhiteSpace(localCmd.DirectObject))
                    return light ? "Light what?" : "Extinguish what?";

                if (item == null)
                    return light ? "You don't have that." : "You can't extinguish that.";

                if (!item.IsLightSource)
                    return light ? "That cannot be lit." : "You can't extinguish that.";

                if (light)
                {
                    if (item.IsLit)
                        return "It is already lit.";

                    item.IsLit = true;
                    return "You light the " + item.Name + ".";
                }

                if (!item.IsLit)
                    return "It's not lit.";

                item.IsLit = false;
                return "You extinguish the " + item.Name + ".";
            }

            var output = new StringBuilder();

            var cmd = ParseCommand(input);
            string target = cmd.DirectObject;
            string verb = cmd.Verb;

            if (string.IsNullOrWhiteSpace(verb))
                return string.Empty;

            var verbAliases = new Dictionary<string, string>
            {
                { "get", "take" }, { "grab", "take" }, { "pick", "take" }, { "pickup", "take" },
                { "discard", "drop" }, { "place", "put" }, { "insert", "put" }, { "attach", "combine" },
                { "examine", "look" }, { "inspect", "look" },
                { "walk", "go" }, { "move", "go" },
                { "i", "inventory" }, { "inv", "inventory" },
                { "press", "solve" }, { "push", "solve" }, { "touch", "solve" }, { "activate", "solve" }, { "use", "solve" }, { "manipulate", "solve" },
                { "hit", "attack" }, { "strike", "attack" }, { "fight", "attack" },
                { "read", "read" }
            };

            var directionAliases = new Dictionary<string, string>
            {
                { "n", "north" }, { "s", "south" }, { "e", "east" }, { "w", "west" }
            };

            if (verbAliases.ContainsKey(verb))
                verb = verbAliases[verb];

            if (directionAliases.ContainsKey(verb))
            {
                target = directionAliases[verb];
                verb = "go";
            }

            switch (verb)
            {
                case "quit":
                case "exit":
                    Environment.Exit(0);
                    return string.Empty;
                case "help":
                    return
                        "Commands:\n" +
                        "- north / south / east / west\n" +
                        "- go [direction]\n" +
                        "- look / view / examine [target]\n" +
                        "- take [item]\n" +
                        "- drop [item]\n" +
                        "- use [item]\n" +
                        "- attack [target]\n" +
                        "- abbend [target]";
                case "version":
                    return "Hollowsong GRAPHICS Edition - Version 0.1. beta";
                case "debug":
                    output.AppendLine("=== DEBUG INFO ===");
                    output.AppendLine("Current room: " + _currentRoom.Name);
                    output.AppendLine("Previous room: " + (_previousRoom?.Name ?? "none"));
                    output.AppendLine("Room description: " + _currentRoom.Description);
                    output.AppendLine("Is dark: " + _currentRoom.IsDark);
                    output.AppendLine("Visited: " + _currentRoom.WasVisited);

                    if (_currentRoom.IsDark && !IsRoomLit())
                    {
                        output.AppendLine("The room is dark. Your vision is obscured.");
                    }
                    else
                    {
                        output.AppendLine(GetRoomDescription());
                    }

                    output.AppendLine();
                    output.AppendLine("Inventory:");
                    foreach (var item in _inventory)
                    {
                        output.AppendLine("- " + item.Name + ": " + item.Description);
                    }

                    output.AppendLine();
                    output.AppendLine("Abilities:");
                    foreach (var ability in _abilities.Values)
                    {
                        output.AppendLine("- " + ability.Name + (ability.IsUnlocked ? " (unlocked)" : ""));
                    }

                    output.AppendLine();
                    output.AppendLine("Physical Attacks:");
                    foreach (var attack in _physicalAttacks)
                    {
                        output.AppendLine("- " + attack.Name + " (" + attack.MinDamage + "-" + attack.MaxDamage + "): " + attack.Description + (attack.IsUnlocked ? " (unlocked)" : ""));
                    }

                    return output.ToString().TrimEnd();
                case "go":
                    if (_currentRoom.Exits.ContainsKey(target))
                    {
                        _previousRoom = _currentRoom;
                        _currentRoom = _currentRoom.Exits[target];
                        _currentRoom.WasVisited = true;

                        output.AppendLine(_currentRoom.Enter(IsRoomLit()));
                        AppendEncounter(output, _currentRoom);
                    }
                    else
                    {
                        output.AppendLine("You can't go that way.");
                    }

                    return output.ToString();
                case "look":
                case "examine":
                case "view":
                    return DoExamine(target);
                case "read":
                    return DoRead(target);
                case "take":
                    return DoTake(target);
                case "drop":
                    return DoDrop(target);
                case "light":
                    return LightSourceCommand(true);
                case "unlight":
                case "extinguish":
                    return LightSourceCommand(false);
                case "attack":
                    PerformPhysicalAttack(target, output);
                    return output.ToString();
                case "inventory":
                case "i":
                    if (_inventory.Count == 0)
                    {
                        output.AppendLine("You are carrying nothing.");
                    }
                    else
                    {
                        foreach (var item in _inventory)
                        {
                            if (item.IsWorn)
                                output.AppendLine("- " + item.Name + " (worn)");
                            else
                                output.AppendLine("- " + item.Name);
                        }
                    }

                    return output.ToString();
                default:
                    return string.IsNullOrEmpty(target) ? "You try to " + verb + "." : "You try to " + verb + " the " + target + ".";
            }
        }

        private string BuildRoomLookOutput()
        {
            if (!IsRoomLit())
                return "It's too dark to see anything.";

            var output = new StringBuilder();
            output.AppendLine(_currentRoom.Enter(IsRoomLit()));

            if (_currentRoom.Items != null && _currentRoom.Items.Count > 0)
            {
                foreach (var item in _currentRoom.Items)
                {
                    if (!string.IsNullOrWhiteSpace(item.ShortDescription))
                        output.AppendLine(item.ShortDescription);
                    else
                        output.AppendLine("You see " + item.Name + " here.");
                }
            }

            return output.ToString().TrimEnd();
        }
    }
}
