using System.Collections.Generic;
using System.Text.RegularExpressions;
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
                case GoodsCategory.Weapon: return Lang.T("Weapon", "Arme");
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


        // ---- French ----
        // The host always sends the English line (so mixed versions and languages keep working);
        // each player translates it on their own screen with Localize().

        private static readonly string[][] FrenchSets =
        {
            new[] { "Psst. Par ici.", "Tu cherches quelque chose de... spécial ?", "Pas de questions. Pas de remboursement non plus.", "Apporte-moi des trucs qui brillent. Je t'apporte des jouets." },
            new[] { "Une affaire. Ne le dis à personne.", "Tu m'as dépouillé. Je t'aime bien.", "Bon, bon. Prix d'ami." },
            new[] { "Un plaisir de faire affaire.", "Un marché honnête. Pour moi.", "C'est à toi. C'est tombé du camion." },
            new[] { "Hé. Tu ne trouveras pas moins cher. Nulle part.", "Qualité premium. Prix premium.", "Je ne rends pas la monnaie. Règle de la maison." },
            new[] { "Pfff. Ça vaut à peine un regard.", "Apporte-moi quelque chose qui brille plus.", "Tu m'insultes avec cette camelote." },
            new[] { "Ah, et... celui-là fait tic-tac. Hé.", "Cadeau ! Ne le garde pas trop longtemps.", "Attention. Ça mord." },
            new[] { "Ooh. Fais voir ça...", "Hmm. Ça brille. Je pèse ça.", "Touche pas. Je compte." },
            new[] { "Tu as changé d'avis ? Hé.", "On a peur ?" },
            new[] { "Bon œil.", "Ah. Celui-là.", "Excellent choix. Hé." },
            new[] { "Trop lent. Quelqu'un l'a pris.", "Celui-là est parti. Regarde encore." },
            new[] { "Plus rien à vendre. Maintenant, dégage." },
            new[] { "Tu regardes juste ? Hé." },
        };

        public const string JustBrowsing = "Just browsing? Heh.";

        private static string[][] EnglishSets => new[]
        {
            Greetings, Bargain, Fair, Scam, Refuse, Trap, Weighing, ChangedMind, Picked, Gone,
            new[] { SoldOut }, new[] { JustBrowsing },
        };

        private static Dictionary<string, string> _french;

        private static readonly Regex TooPoorBroke = new Regex(@"^That one is (\S+)\. Pay first\. Tray's right there\.$");
        private static readonly Regex TooPoorSome = new Regex(@"^That one is (\S+)\. You have (\S+)\. Bring something shinier\.$");
        private static readonly Regex CreditedLine = new Regex(@"^(\S+)\. Heh\. You have (\S+) with me\.$");

        /// <summary>A line in the player's language (lines are sent in English).</summary>
        public static string Localize(string line)
        {
            if (string.IsNullOrEmpty(line) || !Lang.French) return line;
            if (_french == null)
            {
                _french = new Dictionary<string, string>();
                var en = EnglishSets;
                for (int i = 0; i < en.Length && i < FrenchSets.Length; i++)
                    for (int j = 0; j < en[i].Length && j < FrenchSets[i].Length; j++)
                        _french[en[i][j]] = FrenchSets[i][j];
            }
            if (_french.TryGetValue(line, out var fr)) return fr;
            var m = TooPoorBroke.Match(line);
            if (m.Success) return $"Celui-là coûte {m.Groups[1].Value}. Paye d'abord. Le plateau est juste là.";
            m = TooPoorSome.Match(line);
            if (m.Success) return $"Celui-là coûte {m.Groups[1].Value}. Tu as {m.Groups[2].Value}. Apporte-moi quelque chose qui brille plus.";
            m = CreditedLine.Match(line);
            if (m.Success) return $"{m.Groups[1].Value}. Hé hé. Tu as {m.Groups[2].Value} chez moi.";
            return line;
        }

        public static string Pick(string[] lines) => lines[Random.Range(0, lines.Length)];
    }
}
