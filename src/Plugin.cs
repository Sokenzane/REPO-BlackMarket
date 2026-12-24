using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BlackMarket
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance { get; private set; }
        internal static ManualLogSource Log { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);

            // No patch is needed: the mod reads game state and calls the game's own networked methods.
            // The Harmony instance is kept so future hooks share one owner id.
            _harmony = new Harmony(PluginInfo.Guid);

            // BepInEx's own manager object can be destroyed on scene load, so the runtime lives on its own
            // persistent, hidden GameObject.
            var host = new GameObject("BlackMarket.Runtime");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);
            host.AddComponent<MarketManager>();
            host.AddComponent<MarketHud>();
            host.AddComponent<DevMenu>();

            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
        }
    }

    internal static class PluginInfo
    {
        public const string Guid = "Sokenzane.BlackMarket";
        public const string Name = "Black Market";
        public const string Version = "1.7.4";
    }
}
