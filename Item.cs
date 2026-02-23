using System;
using System.Collections.Generic;

namespace HollowsongGRAPHICS
{
    public enum ItemType
    {
        Generic,
        Weapon,
        Armor,
        Jewelry,
        Key,
        Consumable,
        Quest
    }

    public class Item
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public List<string> Aliases { get; set; } = new List<string>();

        public string Description { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;

        public ItemType Type { get; set; } = ItemType.Generic;

        public bool IsTakeable { get; set; } = false;

        public bool IsContainer { get; set; } = false;
        public bool IsOpen { get; set; } = false;
        public List<Item> Contents { get; set; } = new List<Item>();

        public bool IsLightSource { get; set; } = false;
        public bool IsLit { get; set; } = false;

        public bool IsReadable { get; set; } = false;
        public bool IsWearable { get; set; } = false;
        public bool IsWorn { get; set; } = false;

        public bool WasInteracted { get; set; } = false;

        public float Weight { get; set; } = 0;
        public int Value { get; set; } = 0;

        public int Damage { get; set; } = 0;
        public int Defense { get; set; } = 0;

        public Action OnUse { get; set; }
        public Action OnEquip { get; set; }
        public Action OnRead { get; set; }
    }
}

