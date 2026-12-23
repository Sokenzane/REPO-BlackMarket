using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace BlackMarket
{
    /// <summary>
    /// Places the shady vendor, rolls his stock and runs the deals. The host (or the single player) owns every
    /// rule; a deal destroys the valuable and spawns the item through the game's own networked calls, so players
    /// without the mod get their goods too. Players with the mod receive the vendor's place and stock to see him,
    /// and can pick which item they want (sent to the host).
    /// Credit: drop valuables on his tray, each settles, a short countdown runs (pick it up to cancel), then he takes
    /// it and its value goes to the team's credit for this level. To buy: look at an item, E to pick it, E again to
    /// buy it with the credit. Leftover credit is lost when the level ends.
    /// </summary>
    internal sealed class MarketManager : MonoBehaviour, IOnEventCallback
    {
        public static MarketManager Instance { get; private set; }

        // ---------- shared view (host: own state; client: last snapshot) ----------
        internal bool Active { get; private set; }
        internal Vector3 Position { get; private set; }
        internal float Yaw { get; private set; }
        internal readonly List<StockEntry> Stock = new List<StockEntry>();
        internal string Line { get; private set; } = "";
        internal int LineSeq { get; private set; }
        internal int SnickerSeq { get; private set; }
        internal int DealSeq { get; private set; }
        internal int RefuseSeq { get; private set; }
        internal int Credit { get; private set; }     // team credit for this level, in dollars
        private int _levelId;

        // tray countdown (host: own state; client: from the last snapshot, on the local clock)
        internal int TraySlot { get; private set; } = -1;
        internal int TrayValue { get; private set; }
        internal float TrayDuration { get; private set; }
        private float _trayEndTime = -1f;
        internal bool TrayCounting => _trayEndTime > 0f;
        internal float TrayRemaining => TrayCounting ? Mathf.Max(0f, _trayEndTime - Time.time) : 0f;
        internal float TrayProgress => TrayCounting && TrayDuration > 0f ? Mathf.Clamp01(1f - TrayRemaining / TrayDuration) : -1f;

        internal Vector3 TrayPosition => VendorLayout.Tray(Position, Yaw);

        // the local player's pick (slot = goods category), on every machine with the mod
        internal int LocalPick { get; private set; } = -1;
        private int _localPickLevel;

        private const int SoloActor = -1, NoActor = -99;

        // ---------- host state ----------
        private RoundDirector _sessionRound;
        private float _sessionSeenAt;
        private bool _sessionStarted;
        private int _placeTries;
        private readonly Dictionary<StockEntry, Item> _stockItems = new Dictionary<StockEntry, Item>();
        private readonly Dictionary<int, float> _restTimers = new Dictionary<int, float>();
        private readonly HashSet<int> _refused = new HashSet<int>();
        private readonly HashSet<int> _touched = new HashSet<int>();
        private readonly HashSet<int> _fromCart = new HashSet<int>();   // was in a cart since a player last let go of it
        private readonly List<PhysGrabCart> _carts = new List<PhysGrabCart>();
        private float _cartListAge = 99f;
        private readonly Dictionary<int, int> _holder = new Dictionary<int, int>();   // valuable -> actor who last held it
        private readonly Dictionary<int, int> _picks = new Dictionary<int, int>();    // actor -> picked slot (debug only)
        private float _buySentAt = -10f;
        private ValuableObject _pending;
        private int _pendingId;
        private int _pendingActor = NoActor;
        private readonly List<(ItemAttributes attr, string instanceName)> _trapGrenades = new List<(ItemAttributes, string)>();
        private float _scanTimer;
        private float _broadcastTimer;
        private bool _dirty;
        internal bool DevForceTrap;
        internal int DealsThisLevel { get; private set; }

        // ---------- client state ----------
        private Net.Snapshot _remote;
        private float _remoteAt;
        private Net.Snapshot _applied;

        // ---------- visuals ----------
        private VendorVisual _visual;
        private int _visualLevelId = -1;

        private bool _callbacksRegistered;
        private float _lastErrorTime = -10f;

        private void Awake()
        {
            Instance = this;
        }

        // Registered lazily: touching PhotonNetwork during plugin load would initialise Photon before the game does.
        private void EnsureCallbacks()
        {
            if (_callbacksRegistered || GameManager.instance == null) return;
            PhotonNetwork.AddCallbackTarget(this);
            _callbacksRegistered = true;
        }

        private void OnDestroy()
        {
            if (_callbacksRegistered) PhotonNetwork.RemoveCallbackTarget(this);
        }

        internal static bool IsHost()
        {
            return GameManager.instance != null && SemiFunc.IsMasterClientOrSingleplayer();
        }

        internal static bool InLevel()
        {
            return RunManager.instance != null
                && GameManager.instance != null
                && SemiFunc.RunIsLevel()
                && LevelGenerator.Instance != null
                && LevelGenerator.Instance.Generated
                && RoundDirector.instance != null
                && GameDirector.instance != null
                && ValuableDirector.instance != null
                && StatsManager.instance != null;
        }

        // =====================================================================
        //  Main loop
        // =====================================================================

        private void Update()
        {
            try
            {
                EnsureCallbacks();
                if (IsHost())
                {
                    _remote = null;
                    HostUpdate();
                }
                else
                {
                    if (_sessionRound != null) ResetSession();
                    ClientUpdate();
                }
                PickInput();
                UpdateVisual();
            }
            catch (Exception e)
            {
                if (Time.unscaledTime - _lastErrorTime > 1f)
                {
                    _lastErrorTime = Time.unscaledTime;
                    Plugin.Log.LogError($"Update failed: {e}");
                }
            }
        }

        // =====================================================================
        //  Host
        // =====================================================================

        private void HostUpdate()
        {
            if (!ModConfig.Enabled.Value || !InLevel())
            {
                if (_sessionRound != null || Active) ResetSession();
                return;
            }

            if (_sessionRound != RoundDirector.instance)
            {
                ResetSession();
                _sessionRound = RoundDirector.instance;
                _sessionSeenAt = Time.time;
            }

            if (!_sessionStarted)
            {
                // Let the level settle (items, valuables, enemies) before looking for a spot.
                if (Time.time - _sessionSeenAt < 3f) return;
                _sessionStarted = true;
                _levelId = UnityEngine.Random.Range(1, int.MaxValue);
                if (UnityEngine.Random.Range(0, 100) >= ModConfig.SpawnChancePercent.Value)
                {
                    Plugin.Log.LogInfo("No vendor on this level (spawn chance).");
                    return;
                }
                if (!RollStock())
                {
                    Plugin.Log.LogWarning("No shop item could be stocked, the vendor stays home.");
                    return;
                }
                _placeTries = 0;
            }

            if (!Active && Stock.Count > 0 && _placeTries < 5)
            {
                _placeTries++;
                if (VendorPlacement.TryFindSpot(out var pos, out var yaw))
                {
                    SetPlace(pos, yaw);
                    Plugin.Log.LogInfo($"Vendor set up at {pos} with {Stock.Count} item(s): " +
                        string.Join(", ", Stock.Select(s => $"{s.DisplayName} {Texts.Money(s.Price)} (shop {Texts.Money(s.ShopPrice)})")));
                }
                else if (_placeTries >= 5)
                {
                    Plugin.Log.LogWarning("Found no quiet corner for the vendor on this level.");
                }
            }

            if (Active)
            {
                if (_pending != null && Time.time >= _trayEndTime) CompletePending();
                _scanTimer -= Time.deltaTime;
                if (_scanTimer <= 0f)
                {
                    float dt = 0.2f - _scanTimer;
                    _scanTimer = 0.2f;
                    ScanOffers(dt);
                }
            }
            TrackTrapGrenades();

            _broadcastTimer -= Time.deltaTime;
            if (_dirty || _broadcastTimer <= 0f) Publish();
        }

        private void ResetSession()
        {
            _sessionRound = null;
            _sessionStarted = false;
            _placeTries = 0;
            Active = false;
            Stock.Clear();
            _stockItems.Clear();
            _restTimers.Clear();
            _refused.Clear();
            _touched.Clear();
            _fromCart.Clear();
            _carts.Clear();
            _cartListAge = 99f;
            _holder.Clear();
            _picks.Clear();
            ClearPending();
            LocalPick = -1;
            _trapGrenades.Clear();
            Line = "";
            DealsThisLevel = 0;
            Credit = 0;
            DevForceTrap = false;
            _dirty = true;
            if (IsHost()) Publish();
        }

        private void SetPlace(Vector3 pos, float yaw)
        {
            Position = pos;
            Yaw = yaw;
            Active = true;
            _restTimers.Clear();
            _refused.Clear();
            ClearPending();
            _visualLevelId = -1; // rebuild
            _dirty = true;
        }

        private void Say(string line, bool snicker)
        {
            Line = line;
            LineSeq++;
            if (snicker) SnickerSeq++;
            _dirty = true;
        }

        private void Publish()
        {
            _dirty = false;
            _broadcastTimer = 3f;
            var s = new Net.Snapshot
            {
                LevelId = _levelId,
                Active = Active,
                Position = Position,
                Yaw = Yaw,
                Line = Line,
                LineSeq = LineSeq,
                SnickerSeq = SnickerSeq,
                DealSeq = DealSeq,
                RefuseSeq = RefuseSeq,
                TrayPhase = TrayCounting ? 1 : 0,
                TraySlot = TraySlot,
                TrayValue = TrayValue,
                TrayDuration = TrayDuration,
                TrayRemaining = TrayRemaining,
                Credit = Credit,
            };
            s.Stock.AddRange(Stock);
            try { Net.Send(s); }
            catch (Exception e) { Plugin.Log.LogWarning($"Could not send the vendor state: {e.Message}"); }
        }

        // ---------- stock ----------

        private static GoodsCategory? CategoryOf(Item item)
        {
            switch (item.itemType)
            {
                case SemiFunc.itemType.grenade: return GoodsCategory.Grenade;
                case SemiFunc.itemType.healthPack: return GoodsCategory.Health;
                case SemiFunc.itemType.drone: return GoodsCategory.Drone;
                case SemiFunc.itemType.melee:
                case SemiFunc.itemType.gun:
                case SemiFunc.itemType.launcher: return GoodsCategory.Weapon;
                case SemiFunc.itemType.orb:
                case SemiFunc.itemType.tracker:
                case SemiFunc.itemType.mine:
                case SemiFunc.itemType.tool: return GoodsCategory.Other;
                default: return null; // upgrades, crystals, carts, vehicles: not trunk material
            }
        }

        private static bool CategoryEnabled(GoodsCategory c)
        {
            switch (c)
            {
                case GoodsCategory.Grenade: return ModConfig.SellGrenades.Value;
                case GoodsCategory.Health: return ModConfig.SellHealth.Value;
                case GoodsCategory.Drone: return ModConfig.SellDrones.Value;
                case GoodsCategory.Weapon: return ModConfig.SellWeapons.Value;
                default: return ModConfig.SellOther.Value;
            }
        }

        private static List<Item> Candidates()
        {
            int players = 1;
            try { players = Math.Max(1, GameDirector.instance.PlayerList.Count); } catch { }
            var list = new List<Item>();
            foreach (var item in StatsManager.instance.itemDictionary.Values)
            {
                if (item == null || item.disabled || !item.physicalItem) continue;
                if (item.prefab == null || !item.prefab.IsValid()) continue;
                if (item.itemSecretShopType != SemiFunc.itemSecretShopType.none) continue;
                if (item.minPlayerCount > players) continue;
                if (item.value == null) continue;
                if (CategoryOf(item) == null) continue;
                list.Add(item);
            }
            return list;
        }

        /// <summary>Normal shop price in dollars, the same way the game prices an item (ItemAttributes.GetValue).</summary>
        private static int ShopPrice(Item item)
        {
            float mult = ShopManager.instance != null ? ShopManager.instance.itemValueMultiplier : 4f;
            float k = UnityEngine.Random.Range(item.value.valueMin, item.value.valueMax) * mult;
            if (k < 1000f) k = 1000f;
            k = Mathf.Ceil(k / 1000f);
            if (item.itemType == SemiFunc.itemType.healthPack && ShopManager.instance != null)
                k = ShopManager.instance.HealthPackValueGet(k);
            return Mathf.Max(1, (int)k) * 1000;
        }

        internal bool RollStock()
        {
            Stock.Clear();
            _stockItems.Clear();
            var all = Candidates();
            foreach (GoodsCategory c in Enum.GetValues(typeof(GoodsCategory)))
            {
                if (!CategoryEnabled(c)) continue;
                var pool = all.Where(i => CategoryOf(i) == c).ToList();
                if (pool.Count == 0) continue;
                var item = pool[UnityEngine.Random.Range(0, pool.Count)];
                int shop = ShopPrice(item);
                int lo = Mathf.Min(ModConfig.PriceMinPercent.Value, ModConfig.PriceMaxPercent.Value);
                int hi = Mathf.Max(ModConfig.PriceMinPercent.Value, ModConfig.PriceMaxPercent.Value);
                float pct = UnityEngine.Random.Range(lo, hi + 1) / 100f;
                int price = Mathf.Max(100, Mathf.RoundToInt(shop * pct / 100f) * 100);
                var entry = new StockEntry
                {
                    ItemKey = item.name,
                    DisplayName = SafeName(item),
                    Category = c,
                    Price = price,
                    ShopPrice = shop,
                };
                Stock.Add(entry);
                _stockItems[entry] = item;
            }
            _dirty = true;
            return Stock.Count > 0;
        }

        private static string SafeName(Item item)
        {
            try
            {
                string n = item.itemNameLocalized?.GetLocalizedString();
                if (!string.IsNullOrEmpty(n)) return n;
            }
            catch { }
            return string.IsNullOrEmpty(item.itemName) || item.itemName == "N/A"
                ? item.name.Replace("Item ", "")
                : item.itemName;
        }

        // ---------- picks ----------

        private static int ActorOf(PlayerAvatar p)
        {
            if (!SemiFunc.IsMultiplayer()) return SoloActor;
            try { return p != null && p.photonView != null && p.photonView.Owner != null ? p.photonView.Owner.ActorNumber : NoActor; }
            catch { return NoActor; }
        }

        private static int LocalActor()
        {
            if (!SemiFunc.IsMultiplayer()) return SoloActor;
            return PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : NoActor;
        }

        private StockEntry Available(int slot) => Stock.FirstOrDefault(s => (int)s.Category == slot && !s.Sold);

        /// <summary>E while aiming at an item on his trunk: pick it; E again on the picked item: buy it. Every machine with the mod.</summary>
        private void PickInput()
        {
            if (_localPickLevel != _levelId) { LocalPick = -1; _localPickLevel = _levelId; }
            if (!Active || _visual == null) return;
            if (LocalPick >= 0 && Available(LocalPick) == null) SetLocalPick(-1, false); // sold meanwhile
            int aimed = _visual.AimedSlot;
            if (aimed < 0) return;
            if (PhysGrabber.instance != null && PhysGrabber.instance.grabbed) return; // E is for the item in your hands
            if (DevMenu.Instance != null && DevMenu.Instance.IsOpen) return;
            if (!SemiFunc.InputDown(InputKey.Interact)) return;
            if (aimed == LocalPick) RequestBuy(aimed);
            else SetLocalPick(aimed, true);
        }

        /// <summary>Second E on the picked item: ask the host to buy it with the team credit.</summary>
        private void RequestBuy(int slot)
        {
            if (Time.time - _buySentAt < 0.6f) return;
            _buySentAt = Time.time;
            if (IsHost())
            {
                Buy(LocalActor(), slot, false);
                return;
            }
            try { Net.SendBuy(_levelId, slot); }
            catch (Exception e) { Plugin.Log.LogWarning($"Could not send the purchase: {e.Message}"); }
        }

        private void SetLocalPick(int slot, bool announce)
        {
            LocalPick = slot;
            if (IsHost())
            {
                SetPick(LocalActor(), slot);
            }
            else
            {
                try { Net.SendPick(_levelId, slot); }
                catch (Exception e) { Plugin.Log.LogWarning($"Could not send the pick: {e.Message}"); }
            }
            if (announce)
            {
                var e = Available(slot);
                if (e != null) MarketHud.ShowLocalLine(Texts.Localize(Texts.Pick(Texts.Picked)) + $" {e.DisplayName}, {Texts.Money(e.Price)}." +
                    (Credit >= e.Price ? Lang.T(" Press again, it's yours.", " Appuie encore, c'est à toi.") : Lang.T(" Put more on my tray.", " Mets-en plus sur mon plateau.")));
                else MarketHud.ShowLocalLine(Texts.JustBrowsing);
            }
        }

        /// <summary>Host: remember what a player looks at (shown in the dev menu only).</summary>
        private void SetPick(int actor, int slot)
        {
            if (slot < 0 || slot >= Model.Layout.Slots) _picks.Remove(actor);
            else _picks[actor] = slot;
        }

        // ---------- the tray ----------

        private bool OnTray(PhysGrabObject pgo, ValuableObject v, Vector3 tray)
        {
            Vector3 c = pgo.rb != null ? pgo.rb.worldCenterOfMass : v.transform.position;
            Vector3 flat = c - tray;
            float dy = flat.y;
            flat.y = 0f;
            return flat.magnitude <= VendorLayout.TrayRadius + 0.1f && dy > -0.3f && dy < 1.6f;
        }

        /// <summary>Riding in a C.A.R.T. (any size) or another container the game treats like one.</summary>
        private bool InCart(PhysGrabObject pgo)
        {
            if (pgo.impactDetector != null && (pgo.impactDetector.inCart || pgo.impactDetector.currentCart != null)) return true;
            // The game's flag drops when the load falls asleep, so the basket itself is checked too, with some height
            // for what is piled above the rim.
            Vector3 c = pgo.rb != null ? pgo.rb.worldCenterOfMass : pgo.transform.position;
            foreach (var cart in _carts)
            {
                if (cart == null || !cart.isActiveAndEnabled || cart.inCart == null) continue;
                Vector3 half = cart.inCart.lossyScale * 0.5f;
                Vector3 p = Quaternion.Inverse(cart.inCart.rotation) * (c - cart.inCart.position);
                if (Mathf.Abs(p.x) <= half.x + 0.1f && Mathf.Abs(p.z) <= half.z + 0.1f && p.y >= -half.y - 0.2f && p.y <= half.y + 0.8f) return true;
            }
            return false;
        }

        private void RefreshCarts(float dt)
        {
            _cartListAge += dt;
            if (_cartListAge < 2f) return;
            _cartListAge = 0f;
            _carts.Clear();
            _carts.AddRange(FindObjectsByType<PhysGrabCart>(FindObjectsSortMode.None));
        }

        private void ScanOffers(float dt)
        {
            RefreshCarts(dt);
            Vector3 tray = TrayPosition;
            var seen = new HashSet<int>();
            bool pendingSeen = false;
            foreach (var v in ValuableDirector.instance.valuableList)
            {
                if (v == null || !v.gameObject.activeInHierarchy || !v.dollarValueSet) continue;
                var pgo = v.physGrabObject;
                if (pgo == null || pgo.dead) continue;
                int id = v.GetInstanceID();

                if (pgo.playerGrabbing.Count > 0)
                {
                    _refused.Remove(id); // picked up again: he will look at it again
                    _fromCart.Remove(id);
                    _touched.Add(id);
                    var g = pgo.playerGrabbing[pgo.playerGrabbing.Count - 1];
                    if (g != null && g.playerAvatar != null) _holder[id] = ActorOf(g.playerAvatar);
                    continue; // held: never traded (and a pending deal on it is cancelled below)
                }
                // A cart parked at his stall is not an offer, nor is what falls out of it: only what a player puts on the tray by hand.
                if (InCart(pgo)) _fromCart.Add(id);
                if (_fromCart.Contains(id)) continue;
                if (_refused.Contains(id)) continue;
                if (!_touched.Contains(id) && pgo.lastPlayerGrabbing == null) continue; // only what a player brought
                if (!OnTray(pgo, v, tray)) continue;
                if (id == _pendingId) { pendingSeen = true; continue; }
                if (_pending != null) continue; // one deal at a time

                seen.Add(id);
                if (pgo.rb != null && pgo.rb.linearVelocity.sqrMagnitude > 0.25f) { _restTimers[id] = 0f; continue; }
                _restTimers.TryGetValue(id, out float t);
                t += dt;
                _restTimers[id] = t;
                if (t >= ModConfig.RestSeconds.Value)
                {
                    _restTimers.Remove(id);
                    if (StartPending(v)) pendingSeen = true;
                }
            }
            foreach (var key in _restTimers.Keys.Where(k => !seen.Contains(k)).ToList()) _restTimers.Remove(key);
            if (_pending != null && !pendingSeen) CancelPending(true);
        }

        private bool StartPending(ValuableObject v)
        {
            int id = v.GetInstanceID();
            int value = Mathf.FloorToInt(v.dollarValueCurrent);
            if (Stock.All(s => s.Sold)) { Refuse(v, Texts.SoldOut, value); return false; }
            if (value <= 0) { Refuse(v, Texts.Pick(Texts.Refuse), value); return false; }
            _pending = v;
            _pendingId = id;
            _pendingActor = _holder.TryGetValue(id, out int a) ? a : NoActor;
            TraySlot = -1;
            TrayValue = value;
            TrayDuration = ModConfig.ConfirmSeconds.Value;
            _trayEndTime = Time.time + TrayDuration;
            Say(Texts.Pick(Texts.Weighing), false);
            Plugin.Log.LogInfo($"Countdown: {v.name} ({Texts.Money(value)}) to credit.");
            return true;
        }

        private void ClearPending()
        {
            _pending = null;
            _pendingId = 0;
            _pendingActor = NoActor;
            _trayEndTime = -1f;
            TraySlot = -1;
            TrayValue = 0;
            _dirty = true;
        }

        private void CancelPending(bool say)
        {
            ClearPending();
            if (say) Say(Texts.Pick(Texts.ChangedMind), false);
        }

        private void CompletePending()
        {
            var v = _pending;
            ClearPending();
            if (v == null || v.physGrabObject == null || v.physGrabObject.dead) return;
            if (v.physGrabObject.playerGrabbing.Count > 0 || InCart(v.physGrabObject)) { Say(Texts.Pick(Texts.ChangedMind), false); return; }
            Deposit(v, false); // value read again: it may have been dented during the countdown
        }

        private void Refuse(ValuableObject v, string line, int value)
        {
            if (v != null) _refused.Add(v.GetInstanceID());
            RefuseSeq++;
            Say(line ?? Texts.Pick(Texts.Refuse), true);
            Plugin.Log.LogInfo($"Vendor refused {(v != null ? v.name : "?")} ({Texts.Money(value)}): {line}");
        }

        /// <summary>The vendor takes a valuable; its value goes to the team credit. Host only.</summary>
        internal string Deposit(ValuableObject v, bool forced)
        {
            if (!IsHost() || !Active) return Lang.T("The vendor is not here.", "Le vendeur n'est pas là.");
            if (v == null || v.physGrabObject == null) return Lang.T("No valuable.", "Pas d'objet de valeur.");
            int value = Mathf.Max(0, Mathf.FloorToInt(v.dollarValueCurrent));
            if (_pendingId == v.GetInstanceID()) ClearPending();
            // Same call the extraction uses: the valuable is gone for everyone, modded or not.
            v.physGrabObject.DestroyPhysGrabObject();
            Credit += value;
            DealSeq++;
            Say(Texts.Credited(value, Credit), true);
            string msg = Lang.T($"Took {v.name} ({Texts.Money(value)}), credit now {Texts.Money(Credit)}", $"{v.name} pris ({Texts.Money(value)}), crédit : {Texts.Money(Credit)}") + (forced ? " [dev]" : "");
            Plugin.Log.LogInfo(msg);
            return msg;
        }

        /// <summary>A player buys an item with the team credit. Host only.</summary>
        internal string Buy(int actor, int slot, bool forced)
        {
            if (!IsHost() || !Active) return Lang.T("The vendor is not here.", "Le vendeur n'est pas là.");
            var deal = Available(slot);
            if (deal == null)
            {
                RefuseSeq++;
                Say(Stock.All(s => s.Sold) ? Texts.SoldOut : Texts.Pick(Texts.Gone), false);
                return Lang.T("That item is gone.", "Cet objet n'est plus là.");
            }
            if (Credit < deal.Price)
            {
                RefuseSeq++;
                Say(Texts.TooPoor(deal.Price, Credit), true);
                Plugin.Log.LogInfo($"Refused {deal.DisplayName} ({Texts.Money(deal.Price)}) to #{actor}: credit {Texts.Money(Credit)}.");
                return Lang.T($"Not enough credit ({Texts.Money(Credit)} for {Texts.Money(deal.Price)}).", $"Pas assez de crédit ({Texts.Money(Credit)} pour {Texts.Money(deal.Price)}).");
            }
            if (!_stockItems.TryGetValue(deal, out var item) || item == null)
                return Lang.T("Stock entry lost its item.", "Cette ligne du stock a perdu son objet.");

            Vector3 tray = TrayPosition;
            Quaternion facing = Quaternion.Euler(0f, Yaw, 0f);
            var go = SpawnItem(item, tray + Vector3.up * 0.4f, facing * item.spawnRotationOffset);
            if (go == null)
            {
                Plugin.Log.LogError($"Could not spawn {item.name}.");
                return Lang.T("Could not spawn the item.", "Impossible de faire apparaître l'objet.");
            }

            Credit -= deal.Price;
            deal.Sold = true;
            DealsThisLevel++;
            DealSeq++;
            if (ModConfig.KeepGoodsAfterLevel.Value) RegisterPurchase(item);

            bool trap = DevForceTrap || UnityEngine.Random.Range(0, 100) < ModConfig.TrapChancePercent.Value;
            DevForceTrap = false;
            string line;
            if (trap && SpawnTrap(tray + facing * new Vector3(-0.3f, 0.45f, 0.2f)))
            {
                line = Texts.Pick(Texts.Trap);
            }
            else
            {
                trap = false;
                float ratio = deal.ShopPrice > 0 ? (float)deal.Price / deal.ShopPrice : 1f;
                line = Stock.All(s => s.Sold) ? Texts.SoldOut
                    : ratio < 0.85f ? Texts.Pick(Texts.Bargain)
                    : ratio > 1.25f ? Texts.Pick(Texts.Scam)
                    : Texts.Pick(Texts.Fair);
            }
            Say(line, true);

            string msg = $"Sold {deal.DisplayName} ({Texts.Money(deal.Price)}, shop {Texts.Money(deal.ShopPrice)}) to #{actor}, credit left {Texts.Money(Credit)}" +
                         (trap ? " + surprise grenade" : "") + (forced ? " [dev]" : "");
            Plugin.Log.LogInfo(msg);
            return msg;
        }

        private static GameObject SpawnItem(Item item, Vector3 pos, Quaternion rot)
        {
            if (GameManager.instance.gameMode == 0)
                return UnityEngine.Object.Instantiate(item.prefab.Prefab, pos, rot);
            return PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, pos, rot, 0);
        }

        /// <summary>
        /// Same bookkeeping as a shop purchase, minus the item registration: the spawned item registers itself
        /// (ItemAttributes.LateStart -> StatsManager.ItemFetchName), so it comes back in the truck next level.
        /// </summary>
        private static void RegisterPurchase(Item item)
        {
            try
            {
                var sm = StatsManager.instance;
                sm.itemsPurchased[item.name] = sm.itemsPurchased.TryGetValue(item.name, out var a) ? a + 1 : 1;
                sm.itemsPurchasedTotal[item.name] = sm.itemsPurchasedTotal.TryGetValue(item.name, out var b) ? b + 1 : 1;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not register {item.name} as purchased: {e.Message}");
            }
        }

        // ---------- the surprise ----------

        private static Item TrapItem()
        {
            var grenades = StatsManager.instance.itemDictionary.Values
                .Where(i => i != null && i.itemType == SemiFunc.itemType.grenade && i.prefab != null && i.prefab.IsValid())
                .ToList();
            return grenades.FirstOrDefault(i => i.name.IndexOf("Explosive", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? grenades.FirstOrDefault(i => i.prefab.Prefab != null && i.prefab.Prefab.GetComponent<ItemGrenade>() != null);
        }

        private bool SpawnTrap(Vector3 pos)
        {
            var item = TrapItem();
            if (item == null) return false;
            var go = SpawnItem(item, pos, UnityEngine.Random.rotation);
            if (go == null) return false;
            StartCoroutine(PrimeTrap(go));
            return true;
        }

        private IEnumerator PrimeTrap(GameObject go)
        {
            var pgo = go != null ? go.GetComponent<PhysGrabObject>() : null;
            var grenade = go != null ? go.GetComponent<ItemGrenade>() : null;
            var toggle = go != null ? go.GetComponent<ItemToggle>() : null;
            var attr = go != null ? go.GetComponent<ItemAttributes>() : null;
            if (pgo == null || grenade == null || toggle == null) yield break;

            // Same steps as the game's own spawned grenades (ItemGrenadeHuman): not a purchase, cannot be extracted.
            grenade.isSpawnedGrenade = true;
            if (attr != null) attr.blockExtraction = true;
            float waited = 0f;
            while (go != null && (!pgo.spawned || (pgo.rb != null && pgo.rb.isKinematic)) && waited < 5f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            if (go == null) yield break;
            grenade.isSpawnedGrenade = true;
            grenade.tickTime = ModConfig.TrapFuseSeconds.Value;
            toggle.ToggleItem(true);
            if (attr != null) _trapGrenades.Add((attr, null));
        }

        /// <summary>The surprise grenade registers itself as an item instance; drop that entry once it has gone off.</summary>
        private void TrackTrapGrenades()
        {
            for (int i = _trapGrenades.Count - 1; i >= 0; i--)
            {
                var (attr, name) = _trapGrenades[i];
                if (attr != null)
                {
                    if (!string.IsNullOrEmpty(attr.instanceName)) _trapGrenades[i] = (attr, attr.instanceName);
                    continue;
                }
                if (!string.IsNullOrEmpty(name))
                {
                    try
                    {
                        StatsManager.instance.item.Remove(name);
                        StatsManager.instance.itemStatBattery.Remove(name);
                    }
                    catch { }
                }
                _trapGrenades.RemoveAt(i);
            }
        }

        // =====================================================================
        //  Client
        // =====================================================================

        public void OnEvent(EventData ev)
        {
            if (ev == null || ev.Code != Net.EventCode) return;
            if (IsHost())
            {
                if (Net.TryReadPick(ev, out int lvl, out int slot) && lvl == _levelId && Active)
                    SetPick(ev.Sender, slot);
                else if (Net.TryReadBuy(ev, out int blvl, out int bslot) && blvl == _levelId && Active)
                    Buy(ev.Sender, bslot, false);
                return;
            }
            if (Net.TryRead(ev, out var s))
            {
                _remote = s;
                _remoteAt = Time.time;
            }
        }

        private void ClientUpdate()
        {
            var s = _remote;
            if (s == null || !InLevel() || !s.Active)
            {
                Active = false;
                Stock.Clear();
                _trayEndTime = -1f;
                TraySlot = -1;
                Credit = 0;
                return;
            }
            _levelId = s.LevelId;
            if (Position != s.Position || Mathf.Abs(Yaw - s.Yaw) > 0.01f) _visualLevelId = -1;
            Position = s.Position;
            Yaw = s.Yaw;
            Active = true;
            Stock.Clear();
            Stock.AddRange(s.Stock);
            Line = s.Line;
            LineSeq = s.LineSeq;
            SnickerSeq = s.SnickerSeq;
            DealSeq = s.DealSeq;
            RefuseSeq = s.RefuseSeq;
            Credit = s.Credit;
            if (!ReferenceEquals(_applied, s))
            {
                _applied = s;
                TraySlot = s.TraySlot;
                TrayValue = s.TrayValue;
                TrayDuration = s.TrayDuration;
                _trayEndTime = s.TrayPhase == 1 ? _remoteAt + s.TrayRemaining : -1f;
            }
        }

        // =====================================================================
        //  Visual (every machine with the mod)
        // =====================================================================

        private void UpdateVisual()
        {
            bool show = Active && InLevel();
            if (!show)
            {
                if (_visual != null) { Destroy(_visual.gameObject); _visual = null; }
                _visualLevelId = -1;
                return;
            }
            if (_visual == null || _visualLevelId != _levelId)
            {
                if (_visual != null) Destroy(_visual.gameObject);
                _visual = VendorVisual.Create(Position, Yaw);
                _visualLevelId = _levelId;
            }
            _visual.Sync(this, LocalPick);
        }

        internal VendorVisual Visual => _visual;

        // =====================================================================
        //  Dev menu helpers (host only)
        // =====================================================================

        internal bool DevCanAct => IsHost() && InLevel() && _sessionStarted;

        /// <summary>Dev: where the player is. Once dead, the floor under the ghost or spectator camera, because the avatar stays where it died.</summary>
        internal static Vector3 Viewer(PlayerAvatar me)
        {
            if (!me.isDisabled && !me.deadSet || !Camera.main) return me.transform.position;
            var eye = Camera.main.transform.position;
            return Physics.Raycast(eye, Vector3.down, out var floor, 5f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore) ? floor.point : eye;
        }

        internal string DevMoveToMe()
        {
            var me = PlayerAvatar.instance;
            if (me == null) return Lang.T("No local player.", "Pas de joueur local.");
            if (Stock.Count == 0) RollStock();
            bool dead = (me.isDisabled || me.deadSet) && Camera.main;
            Vector3 from = Viewer(me);
            Vector3 fwd = dead ? Camera.main.transform.forward : me.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 p = from + fwd * 3.4f;
            p = VendorPlacement.SnapToFloor(p, out bool ok) ;
            if (!ok) p = from + fwd * 3.4f;
            float yaw = Quaternion.LookRotation(-fwd).eulerAngles.y;
            SetPlace(p, yaw);
            return Lang.T("The vendor is now in front of you.", "Le vendeur est maintenant devant toi.");
        }

        internal string DevReroll()
        {
            if (Stock.Count == 0) RollStock();
            if (!VendorPlacement.TryFindSpot(out var pos, out var yaw)) return Lang.T("No quiet corner found, try again.", "Aucun coin tranquille trouvé, réessaie.");
            SetPlace(pos, yaw);
            float far = Vector3.Distance(pos, PlayerAvatar.instance != null ? Viewer(PlayerAvatar.instance) : pos);
            return Lang.T($"New spot, {far:0} m from you.", $"Nouvel emplacement, à {far:0} m de toi.");
        }

        internal string DevRestock()
        {
            if (!RollStock()) return Lang.T("Nothing could be stocked.", "Rien n'a pu être mis en stock.");
            Say(Texts.Pick(Texts.Greetings), true);
            return Lang.T("Fresh stock: ", "Nouveau stock : ") + string.Join(", ", Stock.Select(s => $"{s.DisplayName} {Texts.Money(s.Price)}"));
        }

        internal string DevDepositHeld()
        {
            var g = PhysGrabber.instance;
            var held = g != null ? g.grabbedPhysGrabObject : null;
            var v = held != null ? held.GetComponent<ValuableObject>() : null;
            if (v == null) return Lang.T("Hold a valuable first.", "Prends d'abord un objet de valeur.");
            return Deposit(v, true);
        }

        internal string DevGiveCredit(int dollars)
        {
            Credit += dollars;
            DealSeq++;
            _dirty = true;
            return Lang.T($"Credit now {Texts.Money(Credit)}.", $"Crédit : {Texts.Money(Credit)}.");
        }

        internal string DevBuyPick()
        {
            if (LocalPick < 0) return Lang.T("Pick an item first (look at it, press E).", "Choisis d'abord un objet (regarde-le, appuie sur E).");
            return Buy(LocalActor(), LocalPick, true);
        }

        internal IEnumerable<string> DevDebugLines()
        {
            if (!Active) { yield return Lang.T("Vendor: not on this level.", "Vendeur : absent de ce niveau."); yield break; }
            var me = PlayerAvatar.instance;
            float dist = me != null ? Vector3.Distance(Viewer(me), Position) : -1f;
            yield return Lang.T($"Vendor at {Position.x:0},{Position.y:0},{Position.z:0}  ({dist:0} m)   deals: {DealsThisLevel}   credit: {Texts.Money(Credit)}", $"Vendeur en {Position.x:0},{Position.y:0},{Position.z:0}  ({dist:0} m)   ventes : {DealsThisLevel}   crédit : {Texts.Money(Credit)}");
            yield return TrayCounting
                ? Lang.T($"Tray: {Texts.Money(TrayValue)} to credit, {TrayRemaining:0.0} s left", $"Plateau : {Texts.Money(TrayValue)} vers le crédit, encore {TrayRemaining:0.0} s")
                : $"{Lang.T("Tray: idle   picks", "Plateau : libre   choix")}: {string.Join(", ", _picks.Select(kv => $"#{kv.Key}={kv.Value}"))}";
            foreach (var s in Stock)
            {
                string pct = s.ShopPrice > 0 ? $"{100f * s.Price / s.ShopPrice:0}%" : "?";
                yield return $"{Texts.Category(s.Category)}: {s.DisplayName}  {Texts.Money(s.Price)}  ({Lang.T("shop", "magasin")} {Texts.Money(s.ShopPrice)}, {pct})" + (s.Sold ? Lang.T("  SOLD", "  VENDU") : "");
            }
        }
    }
}
