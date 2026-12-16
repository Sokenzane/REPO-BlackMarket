using BepInEx.Configuration;

namespace BlackMarket
{
    internal static class ModConfig
    {
        // 1. General
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<int> SpawnChancePercent;

        // 2. Stock
        public static ConfigEntry<bool> SellGrenades;
        public static ConfigEntry<bool> SellHealth;
        public static ConfigEntry<bool> SellDrones;
        public static ConfigEntry<bool> SellWeapons;
        public static ConfigEntry<bool> SellOther;
        public static ConfigEntry<int> PriceMinPercent;
        public static ConfigEntry<int> PriceMaxPercent;

        // 3. Trade
        public static ConfigEntry<int> TrapChancePercent;
        public static ConfigEntry<float> TrapFuseSeconds;
        public static ConfigEntry<float> RestSeconds;
        public static ConfigEntry<float> ConfirmSeconds;
        public static ConfigEntry<bool> KeepGoodsAfterLevel;

        // 4. Vendor
        public static ConfigEntry<float> LanternRange;
        public static ConfigEntry<float> LanternIntensity;
        public static ConfigEntry<float> LanternWakeDistance;
        public static ConfigEntry<bool> SnickerEnabled;
        public static ConfigEntry<float> SnickerVolume;
        public static ConfigEntry<float> SnickerDistance;
        public static ConfigEntry<bool> ShowStockPanel;
        public static ConfigEntry<bool> ShowRealItems;
        public static ConfigEntry<bool> Sculpted;
        public static ConfigEntry<float> PickReach;

        // 5. Developer
        public static ConfigEntry<bool> DevMenuEnabled;
        public static ConfigEntry<string> DevMenuKey;

        public static void Bind(ConfigFile cfg)
        {
            const string g = "1. General";
            Enabled = cfg.Bind(g, "Enabled", true, "Turns the shady vendor on or off (read from the host).");
            SpawnChancePercent = cfg.Bind(g, "SpawnChancePercent", 100,
                new ConfigDescription("Chance that the vendor shows up on a level.", new AcceptableValueRange<int>(0, 100)));

            const string s = "2. Stock";
            SellGrenades = cfg.Bind(s, "SellGrenades", true, "His trunk can hold a grenade.");
            SellHealth = cfg.Bind(s, "SellHealth", true, "His trunk can hold a health pack (potion).");
            SellDrones = cfg.Bind(s, "SellDrones", true, "His trunk can hold a drone.");
            SellWeapons = cfg.Bind(s, "SellWeapons", true, "His trunk can hold a weapon (melee or gun).");
            SellOther = cfg.Bind(s, "SellOther", false, "Also allow other shop items (mines, trackers, tools...) when a category above has nothing to offer.");
            PriceMinPercent = cfg.Bind(s, "PriceMinPercent", 50,
                new ConfigDescription("Cheapest price, as a percentage of the item's normal shop price (a real bargain).", new AcceptableValueRange<int>(10, 500)));
            PriceMaxPercent = cfg.Bind(s, "PriceMaxPercent", 180,
                new ConfigDescription("Highest price, as a percentage of the item's normal shop price (a scam).", new AcceptableValueRange<int>(10, 1000)));

            const string t = "3. Trade";
            TrapChancePercent = cfg.Bind(t, "TrapChancePercent", 10,
                new ConfigDescription("Chance that a purchase comes with a surprise: a lit explosive grenade dropped next to your goods.", new AcceptableValueRange<int>(0, 100)));
            TrapFuseSeconds = cfg.Bind(t, "TrapFuseSeconds", 3.5f,
                new ConfigDescription("Fuse of the surprise grenade, in seconds. Run.", new AcceptableValueRange<float>(1.5f, 10f)));
            RestSeconds = cfg.Bind(t, "SettleSeconds", 0.5f,
                new ConfigDescription("How long a valuable must lie still on the tray before the vendor starts counting.", new AcceptableValueRange<float>(0.1f, 5f)));
            ConfirmSeconds = cfg.Bind(t, "ConfirmSeconds", 3f,
                new ConfigDescription("Countdown before a valuable left on the tray becomes team credit. Pick it up before the end to cancel.", new AcceptableValueRange<float>(0.5f, 10f)));
            KeepGoodsAfterLevel = cfg.Bind(t, "KeepGoodsAfterLevel", true,
                "Items bought from the vendor are added to your purchases, so they come back in the truck on the next level like shop items. Off: they only last for this level.");

            const string v = "4. Vendor";
            LanternRange = cfg.Bind(v, "LanternReach", 6f,
                new ConfigDescription("Reach of the lantern light (local setting).", new AcceptableValueRange<float>(2f, 30f)));
            LanternIntensity = cfg.Bind(v, "LanternBrightness", 1.3f,
                new ConfigDescription("Brightness of the lantern (local setting).", new AcceptableValueRange<float>(0.2f, 8f)));
            LanternWakeDistance = cfg.Bind(v, "LanternWakeDistance", 6f,
                new ConfigDescription("His lantern only lights up when you come this close (metres). Farther away he waits in the dark, only his eyes glow (local setting).", new AcceptableValueRange<float>(0f, 40f)));
            SnickerEnabled = cfg.Bind(v, "SnickerEnabled", true, "The vendor snickers when you come close and after each deal (local setting).");
            SnickerVolume = cfg.Bind(v, "SnickerVolume", 0.8f,
                new ConfigDescription("Snicker volume (local setting).", new AcceptableValueRange<float>(0f, 1f)));
            SnickerDistance = cfg.Bind(v, "SnickerDistance", 7f,
                new ConfigDescription("He snickers when you come this close (local setting).", new AcceptableValueRange<float>(2f, 20f)));
            ShowStockPanel = cfg.Bind(v, "ShowStockPanel", true, "Show the vendor's stock and prices when you stand near him (local setting).");
            ShowRealItems = cfg.Bind(v, "ShowRealItems", true, "Show the real item models on his trunk. Off: simple stand-ins (local setting).");
            Sculpted = cfg.Bind(v, "SculptedModel", true, "Use the detailed sculpted model for the vendor. Off: the older simple model (local setting, applies to the next vendor that spawns).");
            PickReach = cfg.Bind(v, "PickReach", 3f,
                new ConfigDescription("How far you can be from an item on his trunk to pick it with the Interact key (local setting).", new AcceptableValueRange<float>(1.5f, 6f)));

            const string d = "5. Developer";
            DevMenuEnabled = cfg.Bind(d, "DevMenuEnabled", false,
                "Enable the dev / test menu (host only). It can move the vendor and force deals, so leave it off in normal games.");
            DevMenuKey = cfg.Bind(d, "DevMenuKey", "F7",
                KeyChoices.Describe("Key that opens or closes the dev menu. F8 is the Taxman Contracts board, F9 the Sokenzane Dev Hub."));
        }
    }
}
