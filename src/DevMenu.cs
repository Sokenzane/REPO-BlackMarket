using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlackMarket
{
    /// <summary>
    /// Keyboard-driven test menu (arrows + Enter), so it never fights the game for the mouse.
    /// Disabled unless DevMenuEnabled is set; actions only run on the host.
    /// </summary>
    internal sealed partial class DevMenu : MonoBehaviour
    {
        private static string[] Actions => Lang.French ? ActionsFr : ActionsEn;

        private static readonly string[] ActionsFr =
        {
            "Amener le vendeur devant moi",
            "Déplacer le vendeur dans un autre coin",
            "Réassort (nouveaux objets et prix)",
            "Changer l'objet que je tiens en crédit",
            "Le prochain achat est piégé",
            "Balise au-dessus du vendeur (le voir de loin)",
            "Ricaner maintenant",
            "Donner 10K$ de crédit à l'équipe",
            "Acheter tout de suite l'objet choisi",
        };

        private static readonly string[] ActionsEn =
        {
            "Bring the vendor in front of me",
            "Move the vendor to another corner",
            "Restock (new items and prices)",
            "Turn the valuable I hold into credit",
            "Next purchase is a trap",
            "Beacon over the vendor (find him from afar)",
            "Snicker now",
            "Give the team $10K credit",
            "Buy my picked item now",
        };

        /// <summary>The running menu, used by the optional Dev Hub (see DevHubEntry).</summary>
        internal static DevMenu Instance { get; private set; }

        /// <summary>Opened or closed by the menu's own key, or by the Dev Hub.</summary>
        internal bool IsOpen { get => _open; set => _open = value; }

        private bool _open;
        private int _action;
        private string _status = "";
        private float _statusTimer;

        private Key _key = Key.F7;
        private string _keyRaw;

        private void Awake() => Instance = this;

        private void Update()
        {
            if (!ModConfig.DevMenuEnabled.Value)
            {
                _open = false;
                if (VendorVisual.DebugBeacon && !DevCommand.HubInstalled) VendorVisual.DebugBeacon = false;
                return;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (_keyRaw != ModConfig.DevMenuKey.Value)
            {
                _keyRaw = ModConfig.DevMenuKey.Value;
                _key = KeyChoices.Parse(_keyRaw, Key.F7);
            }

            try
            {
                if (!SafeNoTextInput()) return;
                if (kb[_key].wasPressedThisFrame) _open = !_open;
                if (!_open) return;

                if (kb.upArrowKey.wasPressedThisFrame) _action = (_action + Actions.Length - 1) % Actions.Length;
                if (kb.downArrowKey.wasPressedThisFrame) _action = (_action + 1) % Actions.Length;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    if (MarketManager.IsHost()) DevPanel.Remember("Black Market", Actions[_action]);
                    Run();
                }
            }
            catch (Exception e)
            {
                SetStatus(Lang.T("Error: ", "Erreur : ") + e.Message);
                Plugin.Log.LogError($"Dev menu: {e}");
            }

            if (_statusTimer > 0f) _statusTimer -= Time.unscaledDeltaTime;
        }

        private static bool SafeNoTextInput()
        {
            try { return SemiFunc.NoTextInputsActive(); }
            catch { return true; }
        }

        private void Run()
        {
            var m = MarketManager.Instance;
            if (m == null) return;
            if (!MarketManager.IsHost()) { SetStatus(Lang.T("Only the host can use the dev menu.", "Seul l'hôte peut utiliser le menu dev.")); return; }
            if (_action == 5)
            {
                VendorVisual.DebugBeacon = !VendorVisual.DebugBeacon;
                SetStatus(VendorVisual.DebugBeacon ? Lang.T("Beacon on.", "Balise activée.") : Lang.T("Beacon off.", "Balise désactivée."));
                return;
            }
            if (!m.DevCanAct) { SetStatus(Lang.T("Wait for the level to load (the vendor sets up 3 s after it starts).", "Attends le chargement du niveau (le vendeur s'installe 3 s après le début).")); return; }

            switch (_action)
            {
                case 0: SetStatus(m.DevMoveToMe()); break;
                case 1: SetStatus(m.DevReroll()); break;
                case 2: SetStatus(m.DevRestock()); break;
                case 3: SetStatus(m.DevDepositHeld()); break;
                case 7: SetStatus(m.DevGiveCredit(10000)); break;
                case 8: SetStatus(m.DevBuyPick()); break;
                case 4:
                    m.DevForceTrap = !m.DevForceTrap;
                    SetStatus(m.DevForceTrap ? Lang.T("The next purchase comes with a surprise.", "Le prochain achat sera accompagné d'une surprise.") : Lang.T("Trap cancelled.", "Piège annulé."));
                    break;
                case 6:
                    if (m.Visual != null) { m.Visual.Snicker(); SetStatus(Lang.T("Heh heh heh.", "Hé hé hé.")); }
                    else SetStatus(Lang.T("No vendor to snicker.", "Pas de vendeur pour ricaner."));
                    break;
            }
        }

        private void SetStatus(string msg)
        {
            _status = msg;
            _statusTimer = 6f;
        }

        internal static readonly Color Accent = new Color(1f, .71f, .28f);

        private void OnGUI()
        {
            if (!_open || !ModConfig.DevMenuEnabled.Value || Event.current.type != EventType.Repaint) return;

            var m = MarketManager.Instance;
            bool host = MarketManager.IsHost();
            var rows = new List<DevPanel.Row>();
            if (host)
                for (int i = 0; i < Actions.Length; i++)
                    rows.Add(i == 4 ? DevPanel.Row.Toggle(Actions[i], m != null && m.DevForceTrap)
                        : i == 5 ? DevPanel.Row.Toggle(Actions[i], VendorVisual.DebugBeacon) : Actions[i]);

            string warning = !host ? Lang.T("Host only: the vendor is run by the host.", "Hôte seulement : le vendeur est géré par l'hôte.")
                : m != null && !m.DevCanAct ? Lang.T("Not active right now (not in a level, or still setting up).", "Inactif pour l'instant (hors niveau, ou installation en cours).") : null;
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Black Market", Accent, null, rows, _action, warning, _statusTimer > 0f ? _status : null,
                host && m != null ? m.DevDebugLines() : null,
                Lang.T($"Up/Down: choose   Enter: run   {key}: close", $"Haut/Bas : choisir   Entrée : lancer   {key} : fermer"));
        }
    }
}
