using UnityEngine;

namespace BlackMarket
{
    /// <summary>What his trunk shows. One slot per category (the weapon hangs in the lid).</summary>
    internal enum GoodsCategory
    {
        Grenade = 0,
        Health = 1,
        Drone = 2,
        Weapon = 3,
        Other = 4,
    }

    /// <summary>One item for sale, as every machine sees it.</summary>
    internal sealed class StockEntry
    {
        public string ItemKey;      // key in StatsManager.itemDictionary (asset name, e.g. "Item Grenade Explosive"); shows the real model
        public string DisplayName;  // in-game name
        public GoodsCategory Category;
        public int Price;           // vendor price, in dollars (same unit as valuables)
        public int ShopPrice;       // normal shop price, in dollars (host only, for the dev menu)
        public bool Sold;
    }

    internal static class Texts
    {
        public static string Money(int dollars)
        {
            // The game shows money in thousands: $4.2K.
            float k = dollars / 1000f;
            return k >= 10f ? $"${k:0}K" : $"${k:0.0}K";
        }

        public static string Category(GoodsCategory c)
        {
            switch (c)
            {
                case GoodsCategory.Grenade: return "Grenade";
                case GoodsCategory.Health: return "Potion";
                case GoodsCategory.Drone: return "Drone";
                case GoodsCategory.Weapon: return "Weapon";
                default: return "Gadget";
            }
        }

        public static readonly string[] Greetings =
        {
            "Psst. Over here.",
            "Looking for something... special?",
            "No questions asked. No refunds either.",
            "Bring me shiny things. I bring you toys.",
        };

        public static readonly string[] Bargain =
        {
            "A steal. Don't tell anyone.",
            "You robbed me. I like you.",
            "Fine, fine. Friend price.",
        };

        public static readonly string[] Fair =
        {
            "Pleasure doing business.",
            "A fair deal. For me.",
            "It's yours. It fell off a truck.",
        };

        public static readonly string[] Scam =
        {
            "Heh. You won't find a better price. Anywhere.",
            "Premium quality. Premium price.",
            "No change. Store policy.",
        };

        public static readonly string[] Refuse =
        {
            "Pfft. That's barely worth a look.",
            "Bring me something shinier.",
            "You insult me with this junk.",
        };

        public static readonly string[] Trap =
        {
            "Oh, and... that one's ticking. Heh.",
            "Free gift! Don't hold it too long.",
            "Careful. It bites.",
        };

        public const string SoldOut = "Sold out. Now get lost.";

        public static readonly string[] Weighing =
        {
            "Ooh. Let me see that...",
            "Hmm. Shiny. Let me weigh it.",
            "Don't touch. I'm counting.",
        };

        public static readonly string[] ChangedMind =
        {
            "Changed your mind? Heh.",
            "Cold feet?",
        };

        public static readonly string[] Picked =
        {
            "Good eye.",
            "Ah. That one.",
            "Excellent choice. Heh.",
        };

        public static string TooPoor(int price, int credit) => credit <= 0
            ? $"That one is {Money(price)}. Pay first. Tray's right there."
            : $"That one is {Money(price)}. You have {Money(credit)}. Bring something shinier.";

        public static string Credited(int value, int credit) => $"{Money(value)}. Heh. You have {Money(credit)} with me.";

        public static readonly string[] Gone =
        {
            "Too slow. Someone took it.",
            "That one's gone. Look again.",
        };

        public static string Pick(string[] lines) => lines[Random.Range(0, lines.Length)];
    }
}
