using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace BlackMarket
{
    /// <summary>
    /// Photon custom event 160, three messages:
    ///  - "BKM" host -> clients: the vendor's place, stock, last line, tray countdown and team credit;
    ///  - "BKS" client -> host: which item this player picked on his trunk (dev menu info only);
    ///  - "BKB" client -> host: buy this item with the team credit.
    /// Every deal runs on the host through the game's own networking, so clients without the mod still get their items.
    /// </summary>
    internal static class Net
    {
        // 160 is free in every profile checked (REPOLib allocates from 3 upward; Taxman Contracts uses 156,
        // Cursed Valuables 158; other mods seen use 171, 177, 190, 202). The payload is tagged too.
        public const byte EventCode = 160;
        private const string Magic = "BKM";
        private const string PickMagic = "BKS";
        private const string BuyMagic = "BKB";
        private const int ProtocolVersion = 3; // 3: team credit (1.5.0)

        public sealed class Snapshot
        {
            public int LevelId;
            public bool Active;
            public Vector3 Position;
            public float Yaw;
            public readonly List<StockEntry> Stock = new List<StockEntry>();
            public string Line = "";
            public int LineSeq;
            public int SnickerSeq;
            public int DealSeq;
            public int RefuseSeq;
            public int TrayPhase;      // 0 idle, 1 counting
            public int TraySlot = -1;
            public int TrayValue;
            public float TrayDuration;
            public float TrayRemaining;
            public int Credit;
        }

        public static void Send(Snapshot s)
        {
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
            if (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount <= 1) return;

            int n = s.Stock.Count;
            var names = new string[n];
            var keys = new string[n];
            var cats = new int[n];
            var prices = new int[n];
            var sold = new int[n];
            for (int i = 0; i < n; i++)
            {
                names[i] = s.Stock[i].DisplayName ?? "";
                keys[i] = s.Stock[i].ItemKey ?? "";
                cats[i] = (int)s.Stock[i].Category;
                prices[i] = s.Stock[i].Price;
                sold[i] = s.Stock[i].Sold ? 1 : 0;
            }

            object[] payload =
            {
                Magic, ProtocolVersion, s.LevelId, s.Active,
                new[] { s.Position.x, s.Position.y, s.Position.z, s.Yaw },
                names, cats, prices, sold,
                s.Line ?? "", s.LineSeq, s.SnickerSeq,
                keys, new[] { s.DealSeq, s.RefuseSeq, s.TrayPhase, s.TraySlot, s.TrayValue, s.Credit },
                new[] { s.TrayDuration, s.TrayRemaining },
            };
            PhotonNetwork.RaiseEvent(EventCode, payload,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others },
                SendOptions.SendReliable);
        }

        public static bool TryRead(EventData ev, out Snapshot s)
        {
            s = null;
            if (ev == null || ev.Code != EventCode) return false;
            if (!(ev.CustomData is object[] p) || p.Length < 15) return false;
            if (!(p[0] is string magic) || magic != Magic) return false;
            if (!(p[1] is int version) || version != ProtocolVersion) return false;

            var master = PhotonNetwork.MasterClient;
            if (master == null || ev.Sender != master.ActorNumber) return false;

            try
            {
                var pos = (float[])p[4];
                var names = (string[])p[5];
                var cats = (int[])p[6];
                var prices = (int[])p[7];
                var sold = (int[])p[8];
                var keys = (string[])p[12];
                var ints = (int[])p[13];
                var floats = (float[])p[14];
                if (pos.Length < 4 || ints.Length < 6 || floats.Length < 2) return false;
                int n = names.Length;
                if (cats.Length != n || prices.Length != n || sold.Length != n || keys.Length != n) return false;

                s = new Snapshot
                {
                    LevelId = (int)p[2],
                    Active = (bool)p[3],
                    Position = new Vector3(pos[0], pos[1], pos[2]),
                    Yaw = pos[3],
                    Line = (string)p[9],
                    LineSeq = (int)p[10],
                    SnickerSeq = (int)p[11],
                    DealSeq = ints[0],
                    RefuseSeq = ints[1],
                    TrayPhase = ints[2],
                    TraySlot = ints[3],
                    TrayValue = ints[4],
                    Credit = ints[5],
                    TrayDuration = floats[0],
                    TrayRemaining = floats[1],
                };
                for (int i = 0; i < n; i++)
                {
                    if (!Enum.IsDefined(typeof(GoodsCategory), cats[i])) continue;
                    s.Stock.Add(new StockEntry
                    {
                        DisplayName = names[i],
                        ItemKey = keys[i],
                        Category = (GoodsCategory)cats[i],
                        Price = prices[i],
                        Sold = sold[i] != 0,
                    });
                }
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Ignored a malformed vendor update: {e.Message}");
                s = null;
                return false;
            }
        }

        /// <summary>Client -> host: "I'm looking at this one" (slot = goods category, -1 = none).</summary>
        public static void SendPick(int levelId, int slot) => SendSlot(PickMagic, levelId, slot);

        /// <summary>Client -> host: "I buy this one with the team credit".</summary>
        public static void SendBuy(int levelId, int slot) => SendSlot(BuyMagic, levelId, slot);

        public static bool TryReadPick(EventData ev, out int levelId, out int slot) => TryReadSlot(ev, PickMagic, out levelId, out slot);

        public static bool TryReadBuy(EventData ev, out int levelId, out int slot) => TryReadSlot(ev, BuyMagic, out levelId, out slot);

        private static void SendSlot(string magic, int levelId, int slot)
        {
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient) return;
            object[] payload = { magic, ProtocolVersion, levelId, slot };
            PhotonNetwork.RaiseEvent(EventCode, payload,
                new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient },
                SendOptions.SendReliable);
        }

        private static bool TryReadSlot(EventData ev, string expected, out int levelId, out int slot)
        {
            levelId = 0;
            slot = -1;
            if (ev == null || ev.Code != EventCode) return false;
            if (!(ev.CustomData is object[] p) || p.Length < 4) return false;
            if (!(p[0] is string magic) || magic != expected) return false;
            if (!(p[1] is int version) || version != ProtocolVersion) return false;
            if (!(p[2] is int lvl) || !(p[3] is int sl)) return false;
            levelId = lvl;
            slot = sl;
            return true;
        }
    }
}
