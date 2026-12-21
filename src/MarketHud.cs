using UnityEngine;

namespace BlackMarket
{
    /// <summary>
    /// Near the vendor: his stock and prices (your pick marked), the team credit, the pick / buy prompt when you aim
    /// at an item, the tray countdown, and what he just said. IMGUI, local only (needs the mod on your side).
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

        private GUIStyle _small, _smallShadow, _text, _right, _title, _quote, _shadow, _prompt, _promptShadow, _big, _bigShadow;
        private Texture2D _bg;
        private int _builtFor = -1;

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

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var m = MarketManager.Instance;
            if (m == null || !m.Active || !MarketManager.InLevel()) return;
            if (GameDirector.instance.currentState != GameDirector.gameState.Main) return;
            if (MenuManager.instance != null && MenuManager.instance.currentMenuPage != null) return;
            var me = PlayerAvatar.instance;
            if (me == null || me.isDisabled) return;

            float dist = Vector3.Distance(me.transform.position, m.Position);
            Build();
            float s = Screen.height / 1080f;

            // what he says
            string line = null;
            if (Time.time < _lineUntil && !string.IsNullOrEmpty(_line)) line = _line;
            else if (Time.time < _localLineUntil && !string.IsNullOrEmpty(_localLine)) line = _localLine;
            if (line != null && dist < LineDistance)
            {
                var r = new Rect(0f, Screen.height * 0.72f, Screen.width, 40f * s);
                string q = Lang.French ? $"« {Texts.Localize(line)} »" : $"\"{line}\"";
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), q, _shadow);
                GUI.Label(r, $"<i><color=#FFB547>{q}</color></i>", _quote);
            }

            // pick prompt under the crosshair
            var vis = m.Visual;
            if (vis != null && vis.AimedSlot >= 0)
            {
                var e = Find(m, vis.AimedSlot);
                if (e != null)
                {
                    string key = InteractKey();
                    bool picked = m.LocalPick == vis.AimedSlot;
                    bool afford = m.Credit >= e.Price;
                    string buy = Lang.T("Buy", "Acheter");
                    string verb = picked ? (afford ? $"<color=#5CE0C6>{buy}</color>" : buy) : Lang.T("Pick", "Choisir");
                    string txt = $"<b>[{key}]</b> {verb}  <color=#E8E0D0>{e.DisplayName}</color>  <b><color=#FFD27A>{Texts.Money(e.Price)}</color></b>";
                    string sub = afford
                        ? $"{Lang.T("Credit", "Crédit")} {Texts.Money(m.Credit)}"
                        : Lang.T($"Credit {Texts.Money(m.Credit)}  -  <color=#FF8A6A>{Texts.Money(e.Price - m.Credit)} more on his tray</color>", $"Crédit {Texts.Money(m.Credit)}  -  <color=#FF8A6A>encore {Texts.Money(e.Price - m.Credit)} sur son plateau</color>");
                    var r = new Rect(0f, Screen.height * 0.56f, Screen.width, 30f * s);
                    GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), StripTags(txt), _promptShadow);
                    GUI.Label(r, txt, _prompt);
                    var r2 = new Rect(0f, r.yMax, Screen.width, 24f * s);
                    GUI.Label(new Rect(r2.x + 1.5f, r2.y + 1.5f, r2.width, r2.height), StripTags(sub), _smallShadow);
                    GUI.Label(r2, $"<color=#C9C9C9>{sub}</color>", _small);
                }
            }

            // the tray countdown
            if (m.TrayCounting && dist < LineDistance)
            {
                float left = m.TrayRemaining;
                string big = Lang.T($"CREDIT IN {left:0.0}", $"CRÉDIT DANS {left:0.0}");
                string small = Lang.T($"+{Texts.Money(m.TrayValue)} to the team credit ({Texts.Money(m.Credit)} now)   -   pick it up to cancel", $"+{Texts.Money(m.TrayValue)} au crédit d'équipe ({Texts.Money(m.Credit)} au total)   -   reprends-le pour annuler");
                var r1 = new Rect(0f, Screen.height * 0.18f, Screen.width, 44f * s);
                var r2 = new Rect(0f, r1.yMax, Screen.width, 28f * s);
                GUI.Label(new Rect(r1.x + 2f, r1.y + 2f, r1.width, r1.height), big, _bigShadow);
                GUI.Label(r1, $"<color=#FFB547>{big}</color>", _big);
                GUI.Label(new Rect(r2.x + 1.5f, r2.y + 1.5f, r2.width, r2.height), small, _promptShadow);
                GUI.Label(r2, $"<color=#E8E0D0>{small}</color>", _prompt);
            }

            // stock panel
            if (!ModConfig.ShowStockPanel.Value || dist > PanelDistance) return;
            int rows = m.Stock.Count + 5;
            float lineH = _text.fontSize * 1.45f;
            float width = 470f * s;
            float height = 16f * s + rows * lineH;
            var rect = new Rect(Screen.width - width - 24f * s, Screen.height * 0.30f, width, height);
            GUI.DrawTexture(rect, _bg);
            float y = rect.y + 8f * s;
            float x = rect.x + 12f * s;
            float w = width - 24f * s;

            GUI.Label(new Rect(x, y, w, lineH * 1.2f), Lang.T("BLACK MARKET", "MARCHÉ NOIR"), _title);
            GUI.Label(new Rect(x, y, w, lineH * 1.2f), $"<b>{Lang.T("CREDIT", "CRÉDIT")} <color=#5CE0C6>{Texts.Money(m.Credit)}</color></b>", _right);
            y += lineH * 1.2f;
            foreach (var e in m.Stock)
            {
                bool picked = (int)e.Category == m.LocalPick && !e.Sold;
                string mark = picked ? "<color=#FFB547>> </color>" : "   ";
                string left = $"{mark}{Texts.Category(e.Category)}  <color={(picked ? "#FFE3A8" : "#C9C9C9")}>{e.DisplayName}</color>";
                string right = e.Sold ? Lang.T("<color=#777777>SOLD</color>", "<color=#777777>VENDU</color>")
                    : $"<b><color={(m.Credit >= e.Price ? "#FFD27A" : "#9C8456")}>{Texts.Money(e.Price)}</color></b>";
                if (e.Sold) left = $"   <color=#777777>{Texts.Category(e.Category)}  {e.DisplayName}</color>";
                GUI.Label(new Rect(x, y, w, lineH), left, _text);
                GUI.Label(new Rect(x, y, w, lineH), right, _right);
                y += lineH;
            }
            y += lineH * 0.3f;
            string k = InteractKey();
            GUI.Label(new Rect(x, y, w, lineH), Lang.T("<color=#9A9A9A>Valuables left on his tray become team credit.</color>", "<color=#9A9A9A>Les objets posés sur son plateau deviennent du crédit d'équipe.</color>"), _text);
            y += lineH;
            GUI.Label(new Rect(x, y, w, lineH), Lang.T($"<color=#9A9A9A>Look at an item: [{k}] to pick, [{k}] again to buy.</color>", $"<color=#9A9A9A>Regarde un objet : [{k}] pour choisir, [{k}] encore pour acheter.</color>"), _text);
            y += lineH;
            GUI.Label(new Rect(x, y, w, lineH), Lang.T("<color=#9A9A9A>Credit is lost when the level ends.</color>", "<color=#9A9A9A>Le crédit est perdu à la fin du niveau.</color>"), _text);
        }

        private static StockEntry Find(MarketManager m, int slot)
        {
            foreach (var e in m.Stock) if ((int)e.Category == slot && !e.Sold) return e;
            return null;
        }

        private static string _keyName;
        private static float _keyCheckedAt = -10f;

        /// <summary>The player's own Interact binding ("E" by default).</summary>
        private static string InteractKey()
        {
            if (_keyName != null && Time.unscaledTime - _keyCheckedAt < 5f) return _keyName;
            _keyCheckedAt = Time.unscaledTime;
            string name = "E";
            try
            {
                string path = InputManager.instance != null ? InputManager.instance.GetKeyString(InputKey.Interact) : null;
                if (!string.IsNullOrEmpty(path))
                {
                    int i = path.LastIndexOf('/');
                    string n = i >= 0 ? path.Substring(i + 1) : path;
                    if (!string.IsNullOrEmpty(n)) name = n.Length <= 2 ? n.ToUpperInvariant() : char.ToUpperInvariant(n[0]) + n.Substring(1);
                }
            }
            catch { }
            _keyName = name;
            return name;
        }

        private static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");

        private void Build()
        {
            if (_text != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = Screen.height / 1080f;
            _text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * s), richText = true, wordWrap = false, clipping = TextClipping.Clip };
            _text.normal.textColor = Color.white;
            _title = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(19 * s), fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(1f, 0.71f, 0.28f);
            _quote = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(21 * s), alignment = TextAnchor.MiddleCenter };
            _shadow = new GUIStyle(_quote) { richText = false, fontStyle = FontStyle.Italic };
            _shadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            _right = new GUIStyle(_text) { alignment = TextAnchor.UpperRight };
            _prompt = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(19 * s), alignment = TextAnchor.MiddleCenter };
            _promptShadow = new GUIStyle(_prompt) { richText = false };
            _promptShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            _small = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(15 * s), alignment = TextAnchor.MiddleCenter };
            _smallShadow = new GUIStyle(_small) { richText = false };
            _smallShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            _big = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(34 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _bigShadow = new GUIStyle(_big) { richText = false };
            _bigShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(0.06f, 0.04f, 0.03f, 0.82f));
                _bg.Apply();
            }
        }
    }
}
