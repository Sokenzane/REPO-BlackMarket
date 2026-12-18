using System;

namespace BlackMarket.Model
{
    /// <summary>What the rig needs to know each frame. Positions are in the vendor's frame.</summary>
    internal sealed class RigInput
    {
        public float Time;
        public float Dt = 1f / 60f;
        public bool HasLook;
        public V3 LookAt;                    // the local player's head
        public int Selected = -1;            // slot the local player picked
        public int Aimed = -1;               // slot the local player is aiming at
        public readonly bool[] Stocked = new bool[Layout.Slots];
        public readonly bool[] Sold = new bool[Layout.Slots];
        public readonly string[] Prices = new string[Layout.Slots];
        public float SnickerAge = 99f;       // seconds since he started snickering
        public float DealAge = 99f;          // seconds since a deal
        public float RefuseAge = 99f;        // seconds since he refused something
        public float TrayProgress = -1f;     // 0..1 while a deal counts down, -1 otherwise
        public int TrayTarget = -1;          // slot the pending deal is for
        public bool Near = true;             // a player is close: the lantern is lit
    }

    /// <summary>
    /// Procedural animation: breathing, hunch sway, head and eyes following you, hands rubbing or drumming on the lid,
    /// pointing at the item you picked, snicker shake with a grin, tray lamps and gauge for the countdown, lantern flicker.
    /// Pure math on the Node tree (shared with the offline preview).
    /// </summary>
    internal sealed class VendorRig
    {
        public const float UpperLen = 0.38f;
        public const float ForeLen = 0.36f;
        public const int TrayLamps = 12;

        private readonly Node _root, _body, _chest, _neck, _head, _eyeL, _eyeR, _eyeGlow, _grin, _mantle;
        private readonly Node[] _shoulder = new Node[2], _upper = new Node[2], _fore = new Node[2], _hand = new Node[2];
        private readonly Node[,] _finger = new Node[2, 5], _joint = new Node[2, 5];
        private readonly Node _flame, _fire, _glass, _needle, _trayGlow, _lanternPivot;
        private readonly Node[] _motes, _lamps, _spots, _slots, _tags, _goods;
        private readonly Node[] _prices, _picks, _marks;
        private readonly int _seed;

        // smoothed state
        private float _yaw, _pitch;
        private float _blinkTimer = 2f, _blinkLeft;
        private readonly V3[] _wrist = new V3[2];
        private readonly V3[] _aim = new V3[2];
        private readonly float[] _point = new float[2];
        private readonly float[] _over = new float[2];
        // pointing over the lid (tuned with `Preview.dll <dir> clip` so no arm goes through the lid)
        public static float PointLift = 0.13f, PointReach = 0.12f, PoleUp = 0.25f, RestLift = 0.055f;
        private float _rub;
        private float _needleAngle = -120f;
        private bool _first = true;
        private float _lit = 1f;

        public VendorRig(Node root, int seed = 1)
        {
            _root = root;
            _seed = seed;
            _body = root.Find("Body");
            _chest = root.Find("Chest");
            _neck = root.Find("Neck");
            _head = root.Find("Head");
            _eyeL = root.Find("EyeL");
            _eyeR = root.Find("EyeR");
            _eyeGlow = root.Find("EyeGlow");
            _grin = root.Find("Grin");
            _mantle = root.Find("Mantle");
            string[] sides = { "R", "L" };
            for (int s = 0; s < 2; s++)
            {
                _shoulder[s] = root.Find("Shoulder" + sides[s]);
                _upper[s] = root.Find("Upper" + sides[s]);
                _fore[s] = root.Find("Fore" + sides[s]);
                _hand[s] = root.Find("Hand" + sides[s]);
                for (int f = 0; f < 5; f++)
                {
                    string id = f < 4 ? f.ToString() : "T";
                    _finger[s, f] = root.Find("Finger" + sides[s] + id);
                    _joint[s, f] = root.Find("J" + sides[s] + (f < 4 ? f : 9));
                }
            }
            _flame = root.Find("Flame");
            _lanternPivot = root.Find("LanternPivot");
            _fire = root.Find("Fire");
            _glass = root.Find("Glass");
            _needle = root.Find("Needle");
            _trayGlow = root.Find("TrayGlow");
            _motes = new Node[12];
            for (int i = 0; i < _motes.Length; i++) _motes[i] = root.Find("Mote" + i);
            _lamps = new Node[TrayLamps];
            for (int i = 0; i < TrayLamps; i++) _lamps[i] = root.Find("Lamp" + i);
            _spots = new Node[Layout.Slots];
            _picks = new Node[Layout.Slots];
            _marks = new Node[Layout.Slots];
            _slots = new Node[Layout.Slots];
            _tags = new Node[Layout.Slots];
            _goods = new Node[Layout.Slots];
            _prices = new Node[Layout.Slots];
            for (int c = 0; c < Layout.Slots; c++)
            {
                _spots[c] = root.Find("Spot" + c);
                _picks[c] = root.Find("Pick" + c);
                _marks[c] = root.Find("PickMark" + c);
                _slots[c] = root.Find("Slot" + c);
                _tags[c] = root.Find("Tag" + c);
                _goods[c] = root.Find("Goods" + c);
                _prices[c] = root.Find("Price" + c);
            }
        }

        private float N(float x, int k) => Mathx.Noise(x, k * 7.3f, _seed + k);

        private static float Damp(float k, float dt) => 1f - (float)Math.Exp(-k * dt);

        public void Update(RigInput i)
        {
            float t = i.Time, dt = Math.Max(0.0001f, i.Dt);

            // ---------------- goods, tags, spots ----------------
            for (int c = 0; c < Layout.Slots; c++)
            {
                bool stocked = i.Stocked[c];
                _slots[c].Visible = stocked;
                _tags[c].Visible = stocked;
                _goods[c].Visible = stocked && !i.Sold[c];
                if (_prices[c].Text != null)
                    _prices[c].Text.Text = i.Sold[c] ? "SOLD" : (i.Prices[c] ?? "");
                float glow = 0.06f;
                if (stocked && !i.Sold[c])
                {
                    if (c == i.TrayTarget && i.TrayProgress >= 0f) glow = 1.2f + 0.5f * Mathx.Sin(t * 14f);
                    else if (c == i.Aimed) glow = 0.6f;
                }
                _spots[c].Glow = glow * (0.25f + 0.75f * _lit);
                bool picked = stocked && !i.Sold[c] && c == i.Selected;
                if (_picks[c] != null)
                {
                    _picks[c].Visible = picked;
                    _picks[c].Glow = 1f + 0.35f * Mathx.Sin(t * 4f);
                    _picks[c].Rot = _picks[c].RestRot * M3.AxisZ(t * 40f);
                }
                if (_marks[c] != null)
                {
                    _marks[c].Visible = picked;
                    _marks[c].Glow = 1.2f;
                    _marks[c].Rot = _marks[c].RestRot * M3.AxisY(t * 120f);
                    _marks[c].Pos = _marks[c].RestPos + new V3(0f, 0.015f * Mathx.Sin(t * 3f), 0f);
                }
                // goods bob very slightly when picked, so you see which one he is talking about
                _goods[c].Pos = _goods[c].RestPos + new V3(0f, (c == i.Selected ? 0.012f + 0.006f * Mathx.Sin(t * 3f) : 0f), 0f);
            }

            // ---------------- body: breathing, sway, snicker shake ----------------
            float snick = i.SnickerAge < 1.5f ? (float)Math.Pow(Mathx.Sin(Math.Min(1f, i.SnickerAge / 1.5f) * (float)Math.PI), 0.6f) : 0f;
            float refuse = i.RefuseAge < 0.9f ? Mathx.Sin(i.RefuseAge / 0.9f * (float)Math.PI) : 0f;
            float breath = Mathx.Sin(t * 1.55f);
            _body.Rot = _body.RestRot * M3.AxisZ(1.2f * Mathx.Sin(t * 0.45f)) * M3.AxisX(0.8f * Mathx.Sin(t * 0.31f + 1f));
            float shake = snick * Math.Abs(Mathx.Sin(t * 24f)) * 0.012f;
            _chest.Pos = _chest.RestPos + new V3(0f, 0.004f * breath + shake, 0f);
            _chest.Rot = _chest.RestRot * M3.AxisX(1.2f * breath - 4f * snick);
            if (_mantle != null) _mantle.Scale = new V3(1f + 0.012f * breath, 1f, 1f + 0.015f * breath);

            // ---------------- head: follow the customer ----------------
            float tYaw = 6f * Mathx.Sin(t * 0.23f), tPitch = 8f;
            if (i.HasLook)
            {
                V3 hp = _head.ToRoot(V3.Zero);
                V3 d = i.LookAt - hp;
                float flat = (float)Math.Sqrt(d.x * d.x + d.z * d.z);
                if (flat < 12f && flat > 0.05f)
                {
                    tYaw = Mathx.Clamp((float)Math.Atan2(d.x, d.z) / Mathx.Deg, -60f, 60f);
                    tPitch = Mathx.Clamp(-(float)Math.Atan2(d.y, flat) / Mathx.Deg, -25f, 30f);
                }
            }
            if (i.Selected >= 0 && i.TrayProgress < 0f && (t % 7f) < 1.6f)
            {
                // glances at the item you picked now and then
                V3 d = Layout.SlotAim(i.Selected) - _head.ToRoot(V3.Zero);
                tYaw = Mathx.Clamp((float)Math.Atan2(d.x, d.z) / Mathx.Deg, -60f, 60f);
                tPitch = 35f;
            }
            if (i.TrayProgress >= 0f) { tYaw = 0f; tPitch = 28f; } // watches the tray
            float k = _first ? 1f : Damp(5f, dt);
            _yaw += (tYaw - _yaw) * k;
            _pitch += (tPitch - _pitch) * k;
            float yawOut = _yaw + refuse * 14f * Mathx.Sin(i.RefuseAge * 18f);
            _head.Rot = M3.Euler(_pitch - 14f * snick, yawOut, 3f * Mathx.Sin(t * 0.7f) + 8f * snick);

            // ---------------- eyes ----------------
            _blinkTimer -= dt;
            if (_blinkTimer <= 0f)
            {
                _blinkLeft = 0.12f;
                _blinkTimer = 2.5f + 4.5f * Mathx.Hash((int)(t * 10f), _seed);
            }
            float open = 1f;
            if (_blinkLeft > 0f) { _blinkLeft -= dt; open = 0.12f; }
            open *= 1f - 0.45f * snick;
            if (i.TrayProgress >= 0f) open *= 1.25f; // wide eyes on the loot
            _eyeL.Scale = new V3(_eyeL.RestScale.x, _eyeL.RestScale.y * open, _eyeL.RestScale.z);
            _eyeR.Scale = new V3(_eyeR.RestScale.x, _eyeR.RestScale.y * open, _eyeR.RestScale.z);
            float eyeFlick = 0.9f + 0.1f * N(t * 3f, 3);
            _eyeL.Glow = _eyeR.Glow = eyeFlick * (open > 0.2f ? 1f : 0.2f);
            if (_eyeGlow != null) _eyeGlow.Glow = _eyeL.Glow;
            if (_grin != null)
                foreach (var g in _grin.All()) g.Glow = snick;

            // ---------------- hands ----------------
            UpdateHands(i, t, dt, snick);

            // ---------------- lantern ----------------
            float n = N(t * 2.7f, 1);
            float dip = N(t * 0.6f, 2) < 0.2f ? 0.65f : 1f;
            // the lantern only burns when someone is close: it sputters alight, and dies out slowly when you leave
            float target = i.Near ? 1f : 0f;
            _lit += (target - _lit) * Damp(i.Near ? 2.5f : 0.8f, dt);
            float spark = _lit < 0.9f && i.Near ? (N(t * 11f, 9) > 0.55f ? 1f : 0.35f) : 1f;
            float flick = (0.8f + 0.3f * n) * dip * _lit * spark;
            _flame.Glow = flick;
            _fire.Glow = flick;
            _fire.Scale = new V3(1f + 0.15f * (n - 0.5f), 0.85f + 0.35f * N(t * 5f, 4), 1f + 0.15f * (n - 0.5f)) * (0.15f + 0.85f * _lit);
            _fire.Pos = new V3(0.002f * (N(t * 4f, 5) - 0.5f), 0f, 0.002f * (N(t * 4f, 6) - 0.5f));
            _glass.Glow = (0.65f + 0.35f * flick) * _lit;
            _lanternPivot.Rot = M3.Euler(2.2f * Mathx.Sin(t * 0.9f), 0f, 2.8f * Mathx.Sin(t * 1.13f + 0.5f) + 4f * snick * Mathx.Sin(t * 9f));
            for (int m = 0; m < _motes.Length; m++)
            {
                float s = t * 0.07f + m * 13.1f;
                _motes[m].Pos = new V3((N(s, 10 + m) - 0.5f) * 0.9f, (N(s * 0.8f, 30 + m) - 0.5f) * 0.9f, (N(s, 50 + m) - 0.5f) * 0.9f);
                _motes[m].Glow = (0.3f + 0.7f * N(t * 0.9f + m, 70 + m)) * _lit;
            }

            // ---------------- tray countdown ----------------
            float p = i.TrayProgress;
            int lit = p < 0f ? 0 : (int)Math.Ceiling(p * TrayLamps);
            float flash = i.DealAge < 0.9f ? (Mathx.Sin(i.DealAge * 30f) > 0f ? 1.4f : 0.1f) : -1f;
            float nope = i.RefuseAge < 0.6f ? (Mathx.Sin(i.RefuseAge * 26f) > 0f ? 0.8f : 0.05f) : -1f;
            for (int l = 0; l < TrayLamps; l++)
            {
                float g = l < lit ? 1f : 0f;
                if (l == lit - 1 && p >= 0f) g = 0.6f + 0.6f * Mathx.Sin(t * 20f);
                if (flash >= 0f) g = flash;
                else if (nope >= 0f) g = nope;
                _lamps[l].Glow = g;
            }
            _trayGlow.Glow = p >= 0f ? 0.4f + 0.8f * p : flash > 0f ? 1f : 0f;
            float needleTarget = p >= 0f ? Mathx.Lerp(-120f, 120f, p) : -120f;
            _needleAngle += (needleTarget - _needleAngle) * (p >= 0f ? Damp(12f, dt) : Damp(3f, dt));
            _needle.Rot = M3.AxisZ(_needleAngle + (p >= 0f ? 2f * Mathx.Sin(t * 40f) : 0f));

            _first = false;
        }

        // =====================================================================
        //  Hands
        // =====================================================================

        private void UpdateHands(RigInput i, float t, float dt, float snick)
        {
            // which hand points: the one on the item's side
            int pointHand = -1;
            V3 itemAim = V3.Zero;
            if (i.Selected >= 0 && i.Stocked[i.Selected] && !i.Sold[i.Selected])
            {
                itemAim = Layout.SlotAim(i.Selected);
                pointHand = itemAim.x >= 0f ? 0 : 1;
            }
            float rubCycle = t % 11f;
            float rubTarget = pointHand < 0 && i.TrayProgress < 0f && (rubCycle < 3.5f || snick > 0.3f || i.TrayProgress >= 0f) ? 1f : 0f;
            if (i.TrayProgress >= 0f) rubTarget = 1f; // rubs his hands while the deal counts down
            _rub += (rubTarget - _rub) * Damp(4f, dt);

            V3 lidTop = Layout.LidPoint(new V3(0f, 0.04f, Layout.TrunkDepth + 0.01f));
            V3 lidEdge = Layout.LidPoint(new V3(0f, 0f, Layout.TrunkDepth));

            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                V3 wrist, aim, up;
                float point;

                // rest: hand on the lid's top edge, fingers over it
                V3 rest = lidTop + new V3(sx * 0.2f, RestLift, -0.08f);
                V3 restAim = new V3(sx * 0.1f, -0.25f, 1f).Norm;
                // rub: hands together in front of the chest
                float rc = t * 7f;
                V3 rub = new V3(sx * 0.055f, 1.02f + 0.015f * Mathx.Sin(rc + s * 3.1f), 0.42f + 0.02f * Mathx.Cos(rc + s * 3.1f));
                V3 rubAim = new V3(-sx * 0.8f, 0.25f, 0.6f).Norm;

                wrist = V3.Lerp(rest, rub, _rub);
                aim = V3.Lerp(restAim, rubAim, _rub).Norm;
                up = V3.Lerp(V3.Up, new V3(sx, 0.4f, 0f).Norm, _rub).Norm;
                point = 0f;

                bool reachOver = false;
                if (s == pointHand)
                {
                    // the lid stands between him and the goods: the wrist goes over its top edge and the finger points down at the item
                    V3 hover = new V3(itemAim.x + 0.04f * sx, lidEdge.y + PointLift, lidEdge.z + PointReach);
                    hover += new V3(0f, 0.01f * Mathx.Sin(t * 2.2f), 0f);
                    wrist = hover;
                    aim = (itemAim - hover).Norm;
                    up = new V3(0f, 0.3f, -1f).Norm;
                    point = 1f;
                    reachOver = true;
                }

                // the deal: a quick snatch toward the customer over the lid, then back
                if (i.DealAge < 1.1f && (s == (pointHand < 0 ? 0 : pointHand)))
                {
                    float d = Mathx.Sin(Math.Min(1f, i.DealAge / 1.1f) * (float)Math.PI);
                    wrist = V3.Lerp(wrist, new V3(sx * 0.14f, lidEdge.y + PointLift + 0.02f, lidEdge.z + PointReach + 0.02f), d);
                    aim = V3.Lerp(aim, new V3(0f, -0.5f, 1f).Norm, d).Norm;
                    if (d > 0.05f) reachOver = true;
                }

                // drumming fingers on the lid when resting
                if (_first) { _wrist[s] = wrist; _aim[s] = aim; _point[s] = point; }
                float kk = Damp(7f, dt);
                _wrist[s] = V3.Lerp(_wrist[s], wrist, kk);
                _aim[s] = V3.Lerp(_aim[s], aim, kk).Norm;
                _point[s] += (point - _point[s]) * kk;

                _over[s] += ((reachOver ? 1f : 0f) - _over[s]) * kk;
                // reaching over the lid: elbow out and up so the forearm clears the top edge
                V3 pole = V3.Lerp(new V3(sx * 1f, -0.7f, -0.5f), new V3(sx * 1f, PoleUp, -0.35f), _over[s]).Norm;
                SolveArm(s, _wrist[s], pole);
                // hand orientation in the vendor frame
                M3 handRoot = M3.Look(_aim[s], up);
                _hand[s].Rot = _fore[s].RootRot().T * handRoot;

                // fingers
                float rest01 = (1f - _rub) * (1f - _point[s]);
                for (int f = 0; f < 5; f++)
                {
                    float curl1, curl2;
                    bool isIndex = f == 1, isThumb = f == 4;
                    float pointCurl1 = isIndex ? 0f : isThumb ? 10f : 70f;
                    float pointCurl2 = isIndex ? 5f : isThumb ? 20f : 80f;
                    // drum: each finger taps in turn
                    float drumPhase = (t * 6f - f * 0.9f) % 5f;
                    float tap = rest01 > 0.5f && !isThumb && drumPhase < 1f ? Mathx.Sin(drumPhase * (float)Math.PI) : 0f;
                    float restCurl1 = 35f - 30f * tap, restCurl2 = 55f;
                    float rubCurl1 = 15f + 10f * Mathx.Sin(t * 7f + f), rubCurl2 = 25f;
                    curl1 = Mathx.Lerp(Mathx.Lerp(restCurl1, rubCurl1, _rub), pointCurl1, _point[s]);
                    curl2 = Mathx.Lerp(Mathx.Lerp(restCurl2, rubCurl2, _rub), pointCurl2, _point[s]);
                    var fn = _finger[s, f];
                    var jn = _joint[s, f];
                    if (fn != null) fn.Rot = fn.RestRot * M3.AxisX(curl1 - 6f);
                    if (jn != null) jn.Rot = M3.AxisX(curl2);
                }
            }
        }

        /// <summary>Two-bone IK: upper arm and forearm reach the wrist target; the elbow bends toward the pole.</summary>
        private void SolveArm(int s, V3 target, V3 pole)
        {
            V3 S = _shoulder[s].ToRoot(V3.Zero);
            M3 parentRot = _shoulder[s].RootRot();
            float a = UpperLen, b = ForeLen;
            V3 d = target - S;
            float L = Mathx.Clamp(d.Len, 0.08f, a + b - 0.002f);
            V3 dir = d.Len > 1e-4f ? d.Norm : V3.Fwd;
            float x = (a * a - b * b + L * L) / (2f * L);
            float h = (float)Math.Sqrt(Math.Max(0f, a * a - x * x));
            V3 pv = pole - dir * V3.Dot(pole, dir);
            pv = pv.Len > 1e-4f ? pv.Norm : V3.Cross(dir, V3.Right).Norm;
            V3 E = S + dir * x + pv * h;
            V3 W = S + dir * L;
            M3 upperRoot = M3.Look(E - S, pv);
            M3 foreRoot = M3.Look(W - E, pv);
            _upper[s].Rot = parentRot.T * upperRoot;
            _fore[s].Rot = upperRoot.T * foreRoot;
        }
    }
}
