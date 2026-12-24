using UnityEngine;

namespace BlackMarket
{
    /// <summary>
    /// Near the vendor: his stock and prices (your pick marked), the team credit, the pick / buy prompt when you aim
    /// at an item, the tray countdown, and what he just said. Local only (needs the mod on your side).
    /// </summary>
    internal sealed class MarketHud : MonoBehaviour
    {
        private const float PanelDistance = 4.5f;
        private const float LineDistance = 15f;
        private const float LineSeconds = 6f;

        private static string _localLine;
        private static float _localLineUntil;

        private int _seenLineSeq = -1;
        private string _line;
        private float _lineUntil;

        private static readonly Color Amber = new Color32(255, 181, 71, 255);

        private readonly Hud _hud = new Hud();
        private int _seenCredit = -1;
        private float _creditAt = -10f;

        internal static void ShowLocalLine(string line)
        {
            _localLine = line;
            _localLineUntil = Time.time + LineSeconds;
        }

        private void Update()
        {
            var m = MarketManager.Instance;
            if (m == null || !m.Active) { _seenLineSeq = -1; return; }
            if (_seenLineSeq == -1) { _seenLineSeq = m.LineSeq; return; } // don't replay an old line on arrival
            if (m.LineSeq != _seenLineSeq)
            {
                _seenLineSeq = m.LineSeq;
                _line = m.Line; // translated when drawn
                _lineUntil = Time.time + LineSeconds;
            }
        }

        private void LateUpdate()
        {
            var m = MarketManager.Instance;
            if (!CanShow(m)) { _hud.Hide(); return; }
            float dist = Vector3.Distance(PlayerAvatar.instance.transform.position, m.Position);
            _hud.Begin(transform);
            if (dist < LineDistance) DrawLine();
            bool prompt = DrawPrompt(m);
            if (m.TrayCounting && dist < LineDistance) DrawTray(m, prompt ? -146f : Hud.First);
            if (ModConfig.ShowStockPanel.Value && dist <= PanelDistance) DrawStock(m);
            _hud.End();
        }

        private static bool CanShow(MarketManager m)
        {
            if (m == null || !m.Active || !MarketManager.InLevel()) return false;
            if (GameDirector.instance == null || GameDirector.instance.currentState != GameDirector.gameState.Main) return false;
            var me = PlayerAvatar.instance;
            return !Hud.MenuOpen && me != null && !me.isDisabled;
        }

        /// <summary>What he says.</summary>
        private void DrawLine()
        {
            string line = null;
            if (Time.time < _lineUntil && !string.IsNullOrEmpty(_line)) line = _line;
            else if (Time.time < _localLineUntil && !string.IsNullOrEmpty(_localLine)) line = _localLine;
            if (line == null) return;
            string q = Lang.French ? $"« {Texts.Localize(line)} »" : $"\"{line}\"";
            _hud.Text(q, 0f, -238f, 26f, Amber);
        }

        /// <summary>Pick or buy the item under the crosshair.</summary>
        private bool DrawPrompt(MarketManager m)
        {
            var vis = m.Visual;
            var e = vis != null && vis.AimedSlot >= 0 ? Find(m, vis.AimedSlot) : null;
            if (e == null) return false;
            string key = Hud.Interact, price = Texts.Money(e.Price);
            string action = m.LocalPick == vis.AimedSlot
                ? Lang.T($"Press {key} to buy {e.DisplayName}", $"Appuie sur {key} pour acheter : {e.DisplayName}")
                : Lang.T($"Press {key} to pick {e.DisplayName}", $"Appuie sur {key} pour choisir : {e.DisplayName}");
            bool afford = m.Credit >= e.Price;
            string about = afford ? price
                : Lang.T($"{price}, {Texts.Money(e.Price - m.Credit)} short", $"{price}, il manque {Texts.Money(e.Price - m.Credit)}");
            _hud.Prompt(action, about, !afford);
            return true;
        }

        /// <summary>The countdown before what is on the tray becomes credit.</summary>
        private void DrawTray(MarketManager m, float y)
        {
            string value = Texts.Money(m.TrayValue), left = m.TrayRemaining.ToString("0.0");
            _hud.Text(Lang.T($"{value} of credit in {left} s", $"{value} de crédit dans {left} s"), 0f, y, Hud.Main, Hud.Ink);
            _hud.Bar(y - 22f, m.TrayProgress, Hud.Yellow);
            _hud.Text(Lang.T("Pick it up to cancel", "Reprends-le pour annuler"), 0f, y - 42f, Hud.Note, Hud.Dim);
        }

        /// <summary>His goods and prices, down the right side of the screen.</summary>
        private void DrawStock(MarketManager m)
        {
            if (m.Credit != _seenCredit)
            {
                if (_seenCredit >= 0) _creditAt = Time.unscaledTime;
                _seenCredit = m.Credit;
            }
            float right = Hud.HalfWidth - 40f, names = right - 92f, y = 216f;
            _hud.Text(Lang.T("Black market", "Marché noir"), right, y, 32f, Amber, Hud.Side.Right);
            y -= 36f;
            foreach (var e in m.Stock)
            {
                bool picked = (int)e.Category == m.LocalPick && !e.Sold;
                var color = e.Sold ? new Color(Hud.Dim.r, Hud.Dim.g, Hud.Dim.b, 0.6f) : picked ? Hud.Yellow : Hud.Ink;
                _hud.Text(e.DisplayName, names, y, Hud.Small, color, Hud.Side.Right);
                _hud.Text(e.Sold ? Lang.T("Sold", "Vendu") : Texts.Money(e.Price), right, y, Hud.Small,
                    e.Sold || picked || m.Credit >= e.Price ? color : Hud.Dim, Hud.Side.Right);
                y -= 28f;
            }
            y -= 8f;
            if (m.Credit > 0)
            {
                _hud.Text(Lang.T($"Credit {Texts.Money(m.Credit)}", $"Crédit {Texts.Money(m.Credit)}"), right, y, Hud.Main, Hud.Good,
                    Hud.Side.Right, 1f + 0.18f * Hud.Pop(_creditAt));
                _hud.Text(Lang.T("Lost when the level ends", "Perdu à la fin du niveau"), right, y - 26f, Hud.Note, Hud.Dim, Hud.Side.Right);
            }
            else
                _hud.Text(Lang.T("Leave loot on his tray to get credit", "Pose du butin sur son plateau pour du crédit"), right, y, Hud.Note, Hud.Dim, Hud.Side.Right);
        }

        private static StockEntry Find(MarketManager m, int slot)
        {
            foreach (var e in m.Stock) if ((int)e.Category == slot && !e.Sold) return e;
            return null;
        }
    }
}
