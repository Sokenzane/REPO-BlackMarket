using System;
using System.Collections.Generic;
using static BlackMarket.DevCommand;

namespace BlackMarket
{
    // The same commands, for the Dev Menu's F9 window.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Host() => MarketManager.IsHost() ? null : Lang.T("Host only.", "Hôte seulement.");
            string Blocked() => Host() ?? (MarketManager.Instance == null || !MarketManager.Instance.DevCanAct
                ? Lang.T("Not active right now (not in a level, or still setting up).", "Inactif pour l'instant (hors niveau, ou installation en cours).") : null);
            Dictionary<string, object> Line(string id, string category, int action, Func<bool> on = null, Func<string> blocked = null) =>
                Make(id, category, () => Actions[action], () => { _action = action; _status = ""; Run(); return _status; }, on: on, blocked: blocked ?? Blocked);

            yield return Line("bring", Moves, 0);
            yield return Line("move", Moves, 1);
            yield return Line("deposit", Money, 3);
            yield return Line("credit", Money, 7);
            yield return Line("buy", DevCommand.Actions, 8);
            yield return Line("trap", DevCommand.Actions, 4, () => MarketManager.Instance != null && MarketManager.Instance.DevForceTrap);
            yield return Line("snicker", DevCommand.Actions, 6);
            yield return Line("restock", Draws, 2);
            yield return Line("beacon", Display, 5, () => VendorVisual.DebugBeacon, Host);
        }

        internal IEnumerable<string> Info() =>
            MarketManager.Instance != null && MarketManager.IsHost() ? MarketManager.Instance.DevDebugLines() : null;
    }
}
