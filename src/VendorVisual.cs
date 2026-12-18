using System;
using System.Collections.Generic;
using BlackMarket.Model;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BlackMarket
{
    /// <summary>
    /// Turns the procedural vendor (Model/VendorModel) into GameObjects, shows the real item models on his display,
    /// runs the rig every frame and finds which item the local player is aiming at. Purely local and without colliders,
    /// so it never disturbs physics.
    /// </summary>
    internal sealed class VendorVisual : MonoBehaviour
    {
        internal static bool DebugBeacon;

        private sealed class Bound
        {
            public Node Node;
            public Transform T;
            public GameObject Go;
            public Renderer Renderer;
            public Color Emission;           // linear, for dynamic materials
            public Light Light;
            public TMP_Text Text;
            public string LastText;
            public bool LastVisible = true;
            public float LastGlow = -1f;
        }

        private Node _model;
        private VendorRig _rig;
        private readonly RigInput _input = new RigInput();
        private readonly List<Bound> _bound = new List<Bound>();
        private readonly Dictionary<string, Bound> _byName = new Dictionary<string, Bound>();
        private readonly string[] _goodsKeys = new string[Layout.Slots];
        private readonly bool[] _goodsSet = new bool[Layout.Slots];
        private readonly GameObject[] _realGoods = new GameObject[Layout.Slots];
        private Light _beacon;
        private AudioSource _voice, _fx;
        private MaterialPropertyBlock _mpb;
        private int _mask = -1;

        private int _lastSnickerSeq = -1, _lastDealSeq = -1, _lastRefuseSeq = -1;
        private float _snickerAt = -99f, _dealAt = -99f, _refuseAt = -99f;
        private float _approachCooldown;
        private bool _playerWasClose;
        private int _lastTick = -1;

        /// <summary>Slot the local player is aiming at (within reach), -1 if none.</summary>
        internal int AimedSlot { get; private set; } = -1;

        private static Shader _shader;
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> Texs = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<MeshData, Mesh> Meshes = new Dictionary<MeshData, Mesh>();
        private static Node _template;
        private static TMP_FontAsset _font;
        private static bool _fontSearched;

        // =====================================================================
        //  Construction
        // =====================================================================

        public static VendorVisual Create(Vector3 pos, float yaw)
        {
            var root = new GameObject("BlackMarket.Vendor");
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var v = root.AddComponent<VendorVisual>();
            v.Build();
            return v;
        }

        internal static Vector3 U(V3 v) => new Vector3(v.x, v.y, v.z);
        internal static V3 M(Vector3 v) => new V3(v.x, v.y, v.z);
        private static Quaternion Q(M3 r) => Quaternion.LookRotation(U(r.Z), U(r.Y));
        private static Color C(Col c) => new Color(c.r, c.g, c.b, c.a);

        /// <summary>SetColor converts from gamma in linear projects; pre-convert so HDR values land where intended.</summary>
        private static Color EmissionValue(Color linear) => QualitySettings.activeColorSpace == ColorSpace.Linear ? linear.gamma : linear;

        private static Material Mat(string name)
        {
            if (Mats.TryGetValue(name, out var cached) && cached != null) return cached;
            if (_shader == null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _shader = probe.GetComponent<Renderer>().sharedMaterial.shader;
                Object.DestroyImmediate(probe);
                if (_shader == null) _shader = Shader.Find("Standard");
            }
            var spec = VendorModel.Materials[name];
            var m = new Material(_shader) { name = "BlackMarket." + name, hideFlags = HideFlags.DontSave };
            const float texGain = 0.6f; // textures are stored at 60% so values above 1 survive 8 bits
            if (spec.Tex == "@atlas")
            {
                m.color = Color.white;
                m.mainTexture = AtlasTex();
            }
            else if (!string.IsNullOrEmpty(spec.Tex))
            {
                m.color = new Color(spec.Albedo.r / texGain, spec.Albedo.g / texGain, spec.Albedo.b / texGain);
                m.mainTexture = Tex(spec.Tex, texGain);
                m.mainTextureScale = new Vector2(spec.Tile, spec.Tile);
            }
            else m.color = new Color(spec.Albedo.r, spec.Albedo.g, spec.Albedo.b);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", spec.Gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", spec.Metal);
            if (spec.HasEmission)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", EmissionValue(C(spec.Emission)));
            }
            Mats[name] = m;
            return m;
        }

        private static Texture2D Tex(string kind, float gain)
        {
            if (Texs.TryGetValue(kind, out var t) && t != null) return t;
            var px = Textures.Make(kind);
            var cols = new Color[px.Length];
            for (int i = 0; i < px.Length; i++) cols[i] = new Color(px[i].r * gain, px[i].g * gain, px[i].b * gain, 1f);
            t = new Texture2D(Textures.Size, Textures.Size, TextureFormat.RGBA32, true)
            {
                name = "BlackMarket." + kind,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            t.SetPixels(cols);
            t.Apply(true, true);
            Texs[kind] = t;
            return t;
        }

        private static Mesh ToMesh(MeshData d)
        {
            if (Meshes.TryGetValue(d, out var m) && m != null) return m;
            m = new Mesh { name = "BlackMarket.Part", hideFlags = HideFlags.DontSave };
            var v = new Vector3[d.V.Count];
            var uv = new Vector2[d.V.Count];
            var n = d.Normals();
            var nn = new Vector3[n.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = U(d.V[i]);
                uv[i] = new Vector2(d.UV[2 * i], d.UV[2 * i + 1]);
                nn[i] = U(n[i]);
            }
            if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32;
            m.vertices = v;
            m.uv = uv;
            m.normals = nn;
            m.triangles = d.T.ToArray();
            m.RecalculateBounds();
            Meshes[d] = m;
            return m;
        }

        private static TMP_FontAsset Font()
        {
            if (_font != null || _fontSearched) return _font;
            _fontSearched = true;
            try { _font = TMP_Settings.defaultFontAsset; }
            catch { _font = null; }
            if (_font == null)
            {
                try
                {
                    var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                    if (all != null && all.Length > 0) _font = all[0];
                }
                catch { _font = null; }
            }
            if (_font == null) Plugin.Log.LogInfo("No TextMeshPro font found: price tags stay blank (the HUD still shows prices).");
            return _font;
        }

        private void Build()
        {
            _mpb = new MaterialPropertyBlock();
            // The geometry is the same every time: build the meshes once, but each vendor gets its own node tree to animate.
            var sculpt = Sculpt();
            if (_template == null) _template = VendorModel.Build(7, sculpt);
            _model = VendorModel.Build(7, sculpt); // cheap: meshes are rebuilt as data, but Unity meshes are cached per template part below
            ShareMeshes(_template, _model);
            _rig = new VendorRig(_model, UnityEngine.Random.Range(1, 9999));
            foreach (var child in _model.Children) Instantiate(child, transform);

            // debug beacon (dev menu)
            var b = new GameObject("Beacon").transform;
            b.SetParent(transform, false);
            b.localPosition = new Vector3(0f, 3f, 0f);
            _beacon = b.gameObject.AddComponent<Light>();
            _beacon.type = LightType.Point;
            _beacon.color = new Color(0.8f, 0.4f, 1f);
            _beacon.range = 60f;
            _beacon.intensity = 4f;
            _beacon.shadows = LightShadows.None;
            _beacon.enabled = false;

            _voice = MakeSource(_byName.TryGetValue("Head", out var head) ? head.Go : gameObject, 16f);
            _fx = MakeSource(_byName.TryGetValue("Tray", out var tray) ? tray.Go : gameObject, 14f);
        }

        private static BakedModel _sculpt;
        private static bool _sculptTried;

        /// <summary>The sculpted Blender model embedded in the DLL; null (procedural look) if it can't be read.</summary>
        private static BakedModel Sculpt()
        {
            if (_sculptTried) return _sculpt;
            _sculptTried = true;
            if (!ModConfig.Sculpted.Value) return null;
            try
            {
                var asm = typeof(VendorVisual).Assembly;
                using (var mesh = asm.GetManifestResourceStream("BlackMarket.vendor_mesh.bin.gz"))
                using (var atlas = asm.GetManifestResourceStream("BlackMarket.vendor_atlas.bin.gz"))
                {
                    if (mesh == null || atlas == null) { Plugin.Log.LogWarning("Sculpted vendor model missing from the DLL: using the simple model."); return null; }
                    _sculpt = BakedModel.Load(mesh, atlas);
                }
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("Could not load the sculpted vendor model: " + e.Message); _sculpt = null; }
            return _sculpt;
        }

        private static Texture2D _atlas;

        private static Texture2D AtlasTex()
        {
            if (_atlas != null || _sculpt == null) return _atlas;
            _atlas = new Texture2D(_sculpt.AtlasSize, _sculpt.AtlasSize, TextureFormat.RGB24, true)
            {
                name = "BlackMarket.Atlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.DontSave,
            };
            // SetPixels32 + Apply builds the mip chain (LoadRawTextureData would need every mip level in the data)
            int n = _sculpt.AtlasSize * _sculpt.AtlasSize;
            var px = new Color32[n];
            var b = _sculpt.AtlasRgb;
            for (int i = 0; i < n; i++) px[i] = new Color32(b[3 * i], b[3 * i + 1], b[3 * i + 2], 255);
            _atlas.SetPixels32(px);
            _atlas.Apply(true, true);
            return _atlas;
        }

        /// <summary>Points a fresh tree's mesh data at the template's, so Unity meshes are created only once per session.</summary>
        private static void ShareMeshes(Node template, Node fresh)
        {
            var a = new List<Node>(template.All());
            var b = new List<Node>(fresh.All());
            if (a.Count != b.Count) return;
            for (int i = 0; i < a.Count; i++)
                if (a[i].Name == b[i].Name) b[i].Mesh = a[i].Mesh;
        }

        private static AudioSource MakeSource(GameObject go, float maxDist)
        {
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = maxDist;
            s.playOnAwake = false;
            s.dopplerLevel = 0f;
            try
            {
                if (AudioManager.instance != null && AudioManager.instance.SoundMasterGroup != null)
                    s.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup; // follows the game's volume
            }
            catch { }
            return s;
        }

        private void Instantiate(Node n, Transform parent)
        {
            var go = new GameObject(n.Name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = U(n.Pos);
            t.localRotation = Q(n.Rot);
            t.localScale = U(n.Scale);
            var bound = new Bound { Node = n, T = t, Go = go, LastVisible = true };

            if (n.Mesh != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = ToMesh(n.Mesh);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mat(n.Mat);
                r.shadowCastingMode = n.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                var spec = VendorModel.Materials[n.Mat];
                if (spec.Dynamic)
                {
                    bound.Renderer = r;
                    bound.Emission = C(spec.Emission);
                }
            }
            if (n.Light != null)
            {
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(n.Light.Color.r, n.Light.Color.g, n.Light.Color.b);
                l.range = n.Light.Range;
                l.intensity = n.Light.Intensity;
                l.shadows = n.Light.Shadows ? LightShadows.Hard : LightShadows.None;
                if (n.Light.Shadows)
                {
                    l.shadowStrength = 0.85f;
                    l.renderMode = LightRenderMode.ForcePixel;
                }
                bound.Light = l;
            }
            if (n.Text != null)
            {
                var font = Font();
                if (font != null)
                {
                    try
                    {
                        var tgo = new GameObject("Text");
                        tgo.transform.SetParent(t, false);
                        tgo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // TMP reads from its -Z side
                        tgo.transform.localPosition = new Vector3(0f, 0f, 0.001f);
                        var tmp = tgo.AddComponent<TextMeshPro>();
                        tmp.font = font;
                        tmp.fontSize = n.Text.Size * 14f;
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                        tmp.alignment = TextAlignmentOptions.Center;
                        tmp.color = new Color(n.Text.Color.r, n.Text.Color.g, n.Text.Color.b);
                        tmp.fontStyle = n.Text.Bold ? FontStyles.Bold : FontStyles.Normal;
                        tmp.rectTransform.sizeDelta = new Vector2(1f, 0.2f);
                        tmp.text = n.Text.Text;
                        bound.Text = tmp;
                        bound.LastText = n.Text.Text;
                    }
                    catch (Exception e) { Plugin.Log.LogDebug($"Text '{n.Name}' skipped: {e.Message}"); }
                }
            }

            _bound.Add(bound);
            if (!_byName.ContainsKey(n.Name)) _byName[n.Name] = bound;
            foreach (var c in n.Children) Instantiate(c, t);
        }

        // =====================================================================
        //  Real item models on the display
        // =====================================================================

        private void SetGoods(int slot, string itemKey)
        {
            if (_goodsSet[slot] && _goodsKeys[slot] == itemKey) return;
            _goodsSet[slot] = true;
            _goodsKeys[slot] = itemKey;
            if (_realGoods[slot] != null) { Destroy(_realGoods[slot]); _realGoods[slot] = null; }
            if (!_byName.TryGetValue("Goods" + slot, out var holder)) return;
            _byName.TryGetValue("Fallback" + slot, out var fallback);
            GameObject clone = null;
            if (!string.IsNullOrEmpty(itemKey) && ModConfig.ShowRealItems.Value)
            {
                try
                {
                    if (StatsManager.instance != null && StatsManager.instance.itemDictionary.TryGetValue(itemKey, out var item) && item != null)
                        clone = CloneItemVisual(item, Layout.SlotSize(slot), slot == Layout.LidSlot ? 1 : slot == Layout.LongSlot ? 2 : 0);
                }
                catch (Exception e) { Plugin.Log.LogDebug($"No model for {itemKey}: {e.Message}"); }
            }
            if (clone != null)
            {
                clone.transform.SetParent(holder.T, false);
                _realGoods[slot] = clone;
            }
            if (fallback != null)
            {
                fallback.Node.Visible = clone == null;
            }
        }

        /// <summary>
        /// A copy of the item's meshes only (no scripts, no physics, no network), scaled to fit the slot, standing on it.
        /// </summary>
        private static GameObject CloneItemVisual(Item item, float maxSize, int flat)
        {
            GameObject prefab = null;
            try { prefab = item.prefab != null ? item.prefab.Prefab : null; } catch { }
            if (prefab == null) return null;

            var root = new GameObject("Model " + item.name);
            var inner = new GameObject("Inner").transform;
            inner.SetParent(root.transform, false);
            Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
            bool any = false;
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                if (!r.enabled || !ActiveInPrefab(r.transform, prefab.transform)) continue;
                Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null || r.sharedMaterials == null || r.sharedMaterials.Length == 0) continue;
                bool skip = false;
                foreach (var mat in r.sharedMaterials)
                    if (mat == null || mat.shader == null || mat.shader.name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0) { skip = true; break; }
                if (skip) continue;

                Matrix4x4 m = toRoot * r.transform.localToWorldMatrix;
                var go = new GameObject(r.name);
                go.transform.SetParent(inner, false);
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;
                mr.shadowCastingMode = ShadowCastingMode.On;
                any = true;

                var b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            Vector3 size = max - min;
            float biggest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (!any || biggest < 0.01f || biggest > 5f) { Object.Destroy(root); return null; }

            Vector3 centre = (min + max) * 0.5f;
            Vector3 bottom = new Vector3(centre.x, min.y, centre.z);
            bool lieFlat = flat != 0;
            if (lieFlat)
            {
                // lay the item flat on its thinnest side (the slot's up), whatever way the prefab stands. On the lid
                // (flat 1) the longest side runs along the lid's width (X); on the trunk (flat 2) along its depth (Z).
                var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
                var len = new[] { size.x, size.y, size.z };
                int lo = 0, th = 0;
                for (int k = 1; k < 3; k++) { if (len[k] > len[lo]) lo = k; if (len[k] < len[th]) th = k; }
                if (lo == th) th = (lo + 1) % 3;
                Vector3 eLong = axes[lo], eThin = axes[th], eThird = Vector3.Cross(eLong, eThin);
                inner.localRotation = flat == 1 ? Quaternion.Inverse(Quaternion.LookRotation(eThird, eThin))
                                                : Quaternion.Inverse(Quaternion.LookRotation(eLong, eThin));
                bottom = centre - eThin * (len[th] * 0.5f);
            }
            float scale = Mathf.Min(maxSize / biggest, lieFlat ? 2f : 1.6f);
            root.transform.localScale = Vector3.one * scale;
            inner.localPosition = -(inner.localRotation * bottom);
            return root;
        }

        private static bool ActiveInPrefab(Transform t, Transform root)
        {
            for (; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf) return false;
                if (t == root) break;
            }
            return true;
        }

        // =====================================================================
        //  Runtime
        // =====================================================================

        /// <summary>Called by MarketManager every frame with the shared vendor state.</summary>
        public void Sync(MarketManager m, int localPick)
        {
            for (int c = 0; c < Layout.Slots; c++) { _input.Stocked[c] = false; _input.Sold[c] = false; _input.Prices[c] = ""; }
            foreach (var s in m.Stock)
            {
                int c = (int)s.Category;
                if (c < 0 || c >= Layout.Slots) continue;
                _input.Stocked[c] = true;
                _input.Sold[c] = s.Sold;
                _input.Prices[c] = Texts.Money(s.Price);
                SetGoods(c, s.ItemKey);
            }
            for (int c = 0; c < Layout.Slots; c++)
                if (!_input.Stocked[c]) SetGoods(c, null);

            _input.Selected = localPick;
            _input.Aimed = AimedSlot;

            if (_lastSnickerSeq == -1) _lastSnickerSeq = m.SnickerSeq;
            else if (m.SnickerSeq != _lastSnickerSeq) { _lastSnickerSeq = m.SnickerSeq; Snicker(); }
            if (_lastDealSeq == -1) _lastDealSeq = m.DealSeq;
            else if (m.DealSeq != _lastDealSeq) { _lastDealSeq = m.DealSeq; _dealAt = Time.time; Play(Sfx.Coin(), 0.9f); }
            if (_lastRefuseSeq == -1) _lastRefuseSeq = m.RefuseSeq;
            else if (m.RefuseSeq != _lastRefuseSeq) { _lastRefuseSeq = m.RefuseSeq; _refuseAt = Time.time; Play(Sfx.Thud(), 0.8f); }

            float progress = m.TrayProgress;
            _input.TrayProgress = progress;
            _input.TrayTarget = m.TraySlot;
            if (progress >= 0f)
            {
                int tick = Mathf.CeilToInt(m.TrayRemaining);
                if (tick != _lastTick) { _lastTick = tick; Play(Sfx.Tick(), 0.7f); }
            }
            else _lastTick = -1;
        }

        private void Play(AudioClip clip, float vol)
        {
            if (_fx == null || clip == null) return;
            _fx.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            _fx.PlayOneShot(clip, vol * ModConfig.SnickerVolume.Value);
        }

        private void Update()
        {
            if (_rig == null || _beacon == null) return; // build failed: the error is in the log once, don't spam it
            float now = Time.time;
            _beacon.enabled = DebugBeacon;
            _input.Time = now;
            _input.Dt = Time.deltaTime;
            _input.SnickerAge = now - _snickerAt;
            _input.DealAge = now - _dealAt;
            _input.RefuseAge = now - _refuseAt;

            var cam = Camera.main;
            var me = PlayerAvatar.instance;
            _input.HasLook = false;
            _input.Near = false;
            if (cam != null && me != null && !me.isDisabled)
            {
                _input.HasLook = true;
                _input.LookAt = M(transform.InverseTransformPoint(cam.transform.position));

                float dist = Vector3.Distance(me.transform.position, transform.position);
                bool close = dist < ModConfig.SnickerDistance.Value;
                _input.Near = dist < ModConfig.LanternWakeDistance.Value || DebugBeacon;
                _approachCooldown -= Time.deltaTime;
                if (close && !_playerWasClose && _approachCooldown <= 0f)
                {
                    _approachCooldown = 25f;
                    Snicker();
                    MarketHud.ShowLocalLine(Texts.Pick(Texts.Greetings));
                }
                _playerWasClose = close;
            }
            UpdateAim(cam, me);

            try { _rig.Update(_input); }
            catch (Exception e) { Plugin.Log.LogDebug($"Rig: {e.Message}"); }
            Apply();
        }

        private void UpdateAim(Camera cam, PlayerAvatar me)
        {
            AimedSlot = -1;
            if (cam == null || me == null || me.isDisabled) return;
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            float best = float.MaxValue;
            for (int c = 0; c < Layout.Slots; c++)
            {
                if (!_input.Stocked[c] || _input.Sold[c]) continue;
                Vector3 p = SlotWorld(c);
                Vector3 to = p - ray.origin;
                float along = Vector3.Dot(to, ray.direction);
                if (along < 0.2f || along > ModConfig.PickReach.Value) continue;
                float off = Vector3.Cross(ray.direction, to).magnitude;
                float tol = c == Layout.LongSlot ? 0.15f : 0.12f;
                if (off > tol) continue;
                float score = off / tol + along * 0.05f;
                if (score < best)
                {
                    best = score;
                    AimedSlot = c;
                }
            }
            if (AimedSlot >= 0)
            {
                // a wall or a crate in between blocks the pick
                if (_mask == -1) _mask = LayerMask.GetMask("Default");
                Vector3 p = SlotWorld(AimedSlot);
                if (Physics.Linecast(ray.origin, p, out var hit, _mask, QueryTriggerInteraction.Ignore)
                    && hit.distance < Vector3.Distance(ray.origin, p) - 0.15f)
                    AimedSlot = -1;
            }
        }

        private void Apply()
        {
            foreach (var b in _bound)
            {
                var n = b.Node;
                if (b.LastVisible != n.Visible)
                {
                    b.LastVisible = n.Visible;
                    b.Go.SetActive(n.Visible);
                }
                if (!n.Visible) continue;
                b.T.localPosition = U(n.Pos);
                b.T.localRotation = Q(n.Rot);
                b.T.localScale = U(n.Scale);
                if (b.Renderer != null && Mathf.Abs(b.LastGlow - n.Glow) > 0.01f)
                {
                    b.LastGlow = n.Glow;
                    b.Renderer.GetPropertyBlock(_mpb);
                    _mpb.SetColor("_EmissionColor", EmissionValue(b.Emission * Mathf.Max(0f, n.Glow)));
                    b.Renderer.SetPropertyBlock(_mpb);
                }
                if (b.Light != null)
                {
                    if (n.Name == "Flame")
                    {
                        b.Light.intensity = ModConfig.LanternIntensity.Value * n.Glow;
                        b.Light.range = ModConfig.LanternRange.Value * (0.95f + 0.05f * n.Glow);
                    }
                    else
                    {
                        b.Light.intensity = n.Light.Intensity * n.Glow;
                        b.Light.enabled = b.Light.intensity > 0.01f;
                    }
                }
                if (b.Text != null && n.Text != null && b.LastText != n.Text.Text)
                {
                    b.LastText = n.Text.Text;
                    b.Text.text = n.Text.Text;
                }
            }
        }

        internal void Snicker()
        {
            _snickerAt = Time.time;
            if (!ModConfig.SnickerEnabled.Value || _voice == null) return;
            _voice.pitch = UnityEngine.Random.Range(0.9f, 1.08f);
            _voice.PlayOneShot(SnickerClip.Get(), ModConfig.SnickerVolume.Value);
        }

        /// <summary>World position of a slot's aim point.</summary>
        internal Vector3 SlotWorld(int slot) => transform.TransformPoint(U(Layout.SlotAim(slot)));
    }
}
