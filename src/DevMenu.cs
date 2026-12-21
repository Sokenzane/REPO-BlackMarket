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
    internal sealed class DevMenu : MonoBehaviour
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

        private GUIStyle _text;
        private GUIStyle _title;
        private Texture2D _bg;
        private int _builtFor = -1;

        private void Awake() => Instance = this;

        private void Update()
        {
            if (!ModConfig.DevMenuEnabled.Value)
            {
                _open = false;
                if (VendorVisual.DebugBeacon) VendorVisual.DebugBeacon = false;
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
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Run();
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

        private void OnGUI()
        {
            if (!_open || !ModConfig.DevMenuEnabled.Value) return;
            if (Event.current.type != EventType.Repaint) return;
            BuildStyles();

            var m = MarketManager.Instance;
            var lines = new List<(string text, GUIStyle style)>();
            lines.Add((Lang.T("BLACK MARKET  -  DEV MENU", "BLACK MARKET  -  MENU DEV"), _title));

            if (!MarketManager.IsHost())
            {
                lines.Add((Lang.T("<color=#FF9C8A>Host only: the vendor is run by the host.</color>", "<color=#FF9C8A>Hôte seulement : le vendeur est géré par l'hôte.</color>"), _text));
            }
            else
            {
                for (int i = 0; i < Actions.Length; i++)
                {
                    bool sel = i == _action;
                    string label = Actions[i];
                    if (i == 4 && m != null) label += m.DevForceTrap ? "  [ON]" : "  [off]";
                    if (i == 5) label += VendorVisual.DebugBeacon ? "  [ON]" : "  [off]";
                    lines.Add((sel ? $"<color=#FFB547>> {label}</color>" : $"   {label}", _text));
                }
                lines.Add(("", _text));
                if (m != null && !m.DevCanAct)
                    lines.Add((Lang.T("<color=#FF9C8A>Not active right now (not in a level, or still setting up).</color>", "<color=#FF9C8A>Inactif pour l'instant (hors niveau, ou installation en cours).</color>"), _text));
                if (_statusTimer > 0f && !string.IsNullOrEmpty(_status))
                    lines.Add(($"<color=#7CFF8A>{_status}</color>", _text));
                if (m != null)
                    foreach (var l in m.DevDebugLines())
                        lines.Add(($"<color=#BFD8FF>{l}</color>", _text));
            }
            lines.Add(("", _text));
            lines.Add((Lang.T($"<color=#9A9A9A>Up/Down: action   Enter: run   {ModConfig.DevMenuKey.Value}: close</color>", $"<color=#9A9A9A>Haut/Bas : action   Entrée : lancer   {ModConfig.DevMenuKey.Value} : fermer</color>"), _text));

            float s = Screen.height / 1080f;
            float lineH = _text.fontSize * 1.4f;
            float width = 680f * s;
            float height = 20f * s + lines.Count * lineH + 8f * s;
            var rect = new Rect(20f * s, Screen.height * 0.18f, width, height);
            GUI.DrawTexture(rect, _bg);

            float y = rect.y + 10f * s;
            foreach (var (text, style) in lines)
            {
                GUI.Label(new Rect(rect.x + 12f * s, y, width - 24f * s, lineH * 1.2f), text, style);
                y += lineH;
            }
        }

        private void BuildStyles()
        {
            if (_text != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = Screen.height / 1080f;
            _text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), richText = true, wordWrap = false, clipping = TextClipping.Clip };
            _text.normal.textColor = Color.white;
            _title = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(18 * s), fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(1f, 0.71f, 0.28f);
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(0.06f, 0.04f, 0.03f, 0.85f));
                _bg.Apply();
            }
        }
    }
}
