using System.Collections;
using System.Collections.Generic;
using System.Text;
using NexusEternal.Core;
using NexusEternal.Core.Economy;
using NexusEternal.Core.Idle;
using NexusEternal.Core.Upgrades;
using NexusEternal.Player;
using NexusEternal.World;
using UnityEngine;
using UnityEngine.UI;

namespace NexusEternal.UI
{
    /// <summary>Oyun içi arayüz: durum çubukları, kaynaklar, dokunmatik kontroller, bildirimler ve pencereler.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private GameManager _gm;
        private RectTransform _safe;
        private RectTransform _modalLayer;

        private Text _levelText;
        private Image _xpBar, _hpBar, _oxyBar, _foodBar;
        private Text _hpText, _oxyText, _foodText, _xpText;
        private readonly Dictionary<ResourceType, Text> _resTexts = new Dictionary<ResourceType, Text>();
        private Text _droneText;
        private Text _worldText;
        private Text _warningText;
        private Text _actionLabel;
        private Image _actionCooldown;
        private Image _dashCooldown;
        private Text _autoLabel;
        private Image _autoImage;
        private Image _damageFlash;
        private RectTransform _toastRoot;
        private readonly List<Text> _toasts = new List<Text>();

        private UpgradePanel _upgradePanel;
        private GameObject _deathPopup;
        private Text _deathText;

        public VirtualJoystick Joystick { get; private set; }
        public HoldButton ActionButton { get; private set; }

        public static Hud Create(GameManager gm)
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("HUD", 10);
            var hud = canvas.gameObject.AddComponent<Hud>();
            hud._gm = gm;
            hud.Build((RectTransform)canvas.transform);
            return hud;
        }

        private void Build(RectTransform root)
        {
            _damageFlash = UIFactory.Stretch("DamageFlash", root).gameObject.AddComponent<Image>();
            _damageFlash.color = new Color(1f, 0f, 0.1f, 0f);
            _damageFlash.raycastTarget = false;

            _safe = UIFactory.Stretch("SafeArea", root);
            ApplySafeArea();

            BuildStatusPanel();
            BuildResourcePanel();
            BuildTopCenter();
            BuildControls();

            _toastRoot = UIFactory.Rect("Toasts", _safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(900f, 300f));
            var vl = _toastRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.spacing = 6f;
            vl.childControlHeight = false;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;

            _modalLayer = UIFactory.Stretch("Modals", root);
            _upgradePanel = UpgradePanel.Create(_modalLayer, _gm);
            BuildDeathPopup();

            GameEvents.Toast += ShowToast;
            GameEvents.PlayerDamaged += OnPlayerDamaged;
            StartCoroutine(RefreshLoop());
        }

        private void OnDestroy()
        {
            GameEvents.Toast -= ShowToast;
            GameEvents.PlayerDamaged -= OnPlayerDamaged;
        }

        private void ApplySafeArea()
        {
            var sa = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            _safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            _safe.offsetMin = Vector2.zero;
            _safe.offsetMax = Vector2.zero;
        }

        // ---------------- Yerleşim ----------------

        private void BuildStatusPanel()
        {
            var p = UIFactory.Rect("Status", _safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(560f, 250f));
            UIFactory.Panel(p, Palette.PanelDark, raycast: false);

            var lvl = UIFactory.Rect("Level", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(160f, 50f));
            _levelText = UIFactory.Label(lvl, "Sv 1", 36, Palette.NeonCyan, TextAnchor.MiddleLeft, FontStyle.Bold);

            var xp = UIFactory.Rect("XP", p, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(170f, -22f), new Vector2(-190f, 26f));
            _xpBar = UIFactory.Bar(xp, Palette.NeonPurple);
            _xpText = UIFactory.Label(xp, "", 18, Palette.TextMain, TextAnchor.MiddleCenter);

            _hpBar = StatRow(p, "CAN", -78f, Palette.Danger, out _hpText);
            _oxyBar = StatRow(p, "OKSİJEN", -132f, Palette.NeonCyan, out _oxyText);
            _foodBar = StatRow(p, "TOKLUK", -186f, Palette.Warning, out _foodText);
        }

        private static Image StatRow(RectTransform parent, string label, float y, Color color, out Text valueText)
        {
            var l = UIFactory.Rect(label, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, y), new Vector2(150f, 44f));
            UIFactory.Label(l, label, 22, Palette.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold);
            var b = UIFactory.Rect(label + "Bar", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(170f, y - 6f), new Vector2(-190f, 34f));
            var bar = UIFactory.Bar(b, color);
            valueText = UIFactory.Label(b, "", 20, Palette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            return bar;
        }

        private void BuildResourcePanel()
        {
            var p = UIFactory.Rect("Resources", _safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(430f, 270f));
            UIFactory.Panel(p, Palette.PanelDark, raycast: false);
            float y = -14f;
            foreach (ResourceType t in System.Enum.GetValues(typeof(ResourceType)))
            {
                var row = UIFactory.Rect(t.ToString(), p, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(16f, y), new Vector2(-32f, 46f));
                var dot = UIFactory.Rect("Dot", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
                var di = dot.gameObject.AddComponent<Image>();
                di.sprite = UIFactory.Circle;
                di.color = Palette.ForResource(t);
                di.raycastTarget = false;
                var txt = UIFactory.Rect("Text", row, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(-40f, 0f));
                _resTexts[t] = UIFactory.Label(txt, "", 26, Palette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
                y -= 48f;
            }
            var dr = UIFactory.Rect("Drone", p, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(16f, 10f), new Vector2(-32f, 40f));
            _droneText = UIFactory.Label(dr, "", 20, Palette.TextDim, TextAnchor.MiddleLeft);
        }

        private void BuildTopCenter()
        {
            var info = UIFactory.Rect("WorldInfo", _safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-40f, -20f), new Vector2(560f, 120f));
            _worldText = UIFactory.Label(info, "", 24, Palette.TextMain, TextAnchor.UpperCenter, FontStyle.Bold);

            var warn = UIFactory.Rect("Warning", _safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(900f, 60f));
            _warningText = UIFactory.Label(warn, "", 34, Palette.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);

            var workshop = UIFactory.Rect("WorkshopButton", _safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-474f, -24f), new Vector2(210f, 90f));
            UIFactory.MakeButton(workshop, "ATÖLYE", 30, Palette.PanelLight, () => _upgradePanel.Show());
        }

        private void BuildControls()
        {
            Joystick = VirtualJoystick.Create(_safe);

            // Aksiyon: saldır / topla (basılı tutulabilir).
            var act = UIFactory.Rect("ActionButton", _safe, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-230f, 230f), new Vector2(270f, 270f));
            var ai = act.gameObject.AddComponent<Image>();
            ai.sprite = UIFactory.Circle;
            ai.color = new Color(0.55f, 0.15f, 0.75f, 0.85f);
            var ao = act.gameObject.AddComponent<Outline>();
            ao.effectColor = Palette.NeonPurple;
            ao.effectDistance = new Vector2(3f, -3f);
            ActionButton = act.gameObject.AddComponent<HoldButton>();
            var cd = UIFactory.Stretch("Cooldown", act);
            _actionCooldown = cd.gameObject.AddComponent<Image>();
            _actionCooldown.sprite = UIFactory.Circle;
            _actionCooldown.type = Image.Type.Filled;
            _actionCooldown.fillMethod = Image.FillMethod.Radial360;
            _actionCooldown.fillClockwise = false;
            _actionCooldown.color = new Color(0f, 0f, 0f, 0.45f);
            _actionCooldown.raycastTarget = false;
            _actionLabel = UIFactory.Label(act, "SALDIR", 34, Palette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);

            _dashCooldown = RoundButton("DashButton", new Vector2(-470f, 130f), 170f, "ATIL", new Color(0.1f, 0.45f, 0.7f, 0.85f),
                () => _gm.Player.TryDash(), out _);
            RoundButton("EatButton", new Vector2(-440f, 340f), 150f, "YE\n<size=18>5 Biyokütle</size>", new Color(0.2f, 0.55f, 0.25f, 0.85f),
                () => _gm.TryEat(), out _);
            RoundButton("AutoButton", new Vector2(-240f, 470f), 140f, "OTO", new Color(0.2f, 0.22f, 0.35f, 0.85f),
                () => _gm.Combat.SetAutoMode(!_gm.Combat.AutoMode), out var autoBtn);
            _autoImage = autoBtn.GetComponent<Image>();
            _autoLabel = autoBtn.GetComponentInChildren<Text>();
        }

        private Image RoundButton(string name, Vector2 pos, float size, string label, Color color, System.Action onClick, out Button button)
        {
            var rt = UIFactory.Rect(name, _safe, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIFactory.Circle;
            img.color = color;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0.6f);
            o.effectDistance = new Vector2(2f, -2f);
            button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(() => onClick());
            var cd = UIFactory.Stretch("Cooldown", rt);
            var cdi = cd.gameObject.AddComponent<Image>();
            cdi.sprite = UIFactory.Circle;
            cdi.type = Image.Type.Filled;
            cdi.fillMethod = Image.FillMethod.Radial360;
            cdi.fillClockwise = false;
            cdi.fillAmount = 0f;
            cdi.color = new Color(0f, 0f, 0f, 0.5f);
            cdi.raycastTarget = false;
            var t = UIFactory.Label(rt, label, 28, Palette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.supportRichText = true;
            return cdi;
        }

        private void BuildDeathPopup()
        {
            var dim = UIFactory.Stretch("DeathPopup", _modalLayer);
            dim.gameObject.AddComponent<Image>().color = new Color(0.1f, 0f, 0.02f, 0.75f);
            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 440f));
            UIFactory.Panel(box, Palette.PanelLight);
            var title = UIFactory.Rect("Title", box, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(0f, 70f));
            UIFactory.Label(title, "SİSTEMLER ÇÖKTÜ", 46, Palette.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);
            var body = UIFactory.Rect("Body", box, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(-80f, -220f));
            _deathText = UIFactory.Label(body, "", 26, Palette.TextMain, TextAnchor.MiddleCenter);
            var btn = UIFactory.Rect("Respawn", box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(420f, 100f));
            UIFactory.MakeButton(btn, "GEMİDE YENİDEN DOĞ", 30, new Color(0.15f, 0.45f, 0.6f), () =>
            {
                _deathPopup.SetActive(false);
                _gm.Respawn();
            });
            _deathPopup = dim.gameObject;
            _deathPopup.SetActive(false);
        }

        // ---------------- Pencereler ----------------

        public void ShowDeath(string lossSummary)
        {
            _deathText.text = "Kıyafetinin yaşam desteği tükendi.\nAcil durum protokolü seni gemiye ışınlayacak.\n" + lossSummary;
            _deathPopup.SetActive(true);
            _deathPopup.transform.SetAsLastSibling();
        }

        public void ShowOfflineRewards(OfflineResult r)
        {
            var sb = new StringBuilder();
            var span = System.TimeSpan.FromSeconds(r.ElapsedSeconds);
            sb.Append("Sen yokken drone'ların ").Append((int)span.TotalHours).Append(" sa ").Append(span.Minutes).Append(" dk çalıştı");
            if (r.Capped) sb.Append(" (en fazla 8 saat)");
            sb.Append(":\n\n");
            for (int i = 0; i < r.Gains.Length; i++)
            {
                if (r.Gains[i] <= 0) continue;
                sb.Append("+").Append(Format(r.Gains[i])).Append(" ").Append(ResourceTypes.DisplayName((ResourceType)i)).Append("\n");
            }
            ShowMessage("ÇEVRİMDIŞI KAZANÇ", sb.ToString(), "TOPLA");
        }

        public void ShowMessage(string title, string body, string buttonText)
        {
            var dim = UIFactory.Stretch("Message", _modalLayer);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0.05f, 0.7f);
            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 560f));
            UIFactory.Panel(box, Palette.PanelLight);
            var t = UIFactory.Rect("Title", box, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(0f, 70f));
            UIFactory.Label(t, title, 42, Palette.NeonCyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            var b = UIFactory.Rect("Body", box, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(-80f, -240f));
            UIFactory.Label(b, body, 28, Palette.TextMain, TextAnchor.MiddleCenter);
            var btn = UIFactory.Rect("Ok", box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(340f, 100f));
            var go = dim.gameObject;
            UIFactory.MakeButton(btn, buttonText, 32, new Color(0.15f, 0.45f, 0.6f), () => Destroy(go));
        }

        // ---------------- Bildirimler ----------------

        private void ShowToast(string message, Color color)
        {
            if (_toasts.Count >= 4) { Destroy(_toasts[0].transform.parent.gameObject); _toasts.RemoveAt(0); }
            var rt = UIFactory.Rect("Toast", _toastRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 52f));
            UIFactory.Panel(rt, new Color(0f, 0f, 0f, 0.55f), outline: false, raycast: false);
            var text = UIFactory.Label(rt, message, 28, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toasts.Add(text);
            StartCoroutine(FadeToast(text));
        }

        private IEnumerator FadeToast(Text text)
        {
            yield return new WaitForSecondsRealtime(2.2f);
            for (float t = 0f; t < 0.5f && text != null; t += Time.unscaledDeltaTime)
            {
                var c = text.color;
                c.a = 1f - t / 0.5f;
                text.color = c;
                yield return null;
            }
            if (text == null) yield break;
            _toasts.Remove(text);
            Destroy(text.transform.parent.gameObject);
        }

        private void OnPlayerDamaged()
        {
            StopCoroutine(nameof(FlashDamage));
            StartCoroutine(nameof(FlashDamage));
        }

        private IEnumerator FlashDamage()
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                _damageFlash.color = new Color(1f, 0f, 0.1f, 0.28f * (1f - t / 0.35f));
                yield return null;
            }
            _damageFlash.color = new Color(1f, 0f, 0.1f, 0f);
        }

        // ---------------- Yenileme ----------------

        private IEnumerator RefreshLoop()
        {
            var wait = new WaitForSecondsRealtime(0.12f);
            while (true)
            {
                Refresh();
                yield return wait;
            }
        }

        private void Refresh()
        {
            var s = _gm.Session;
            if (s == null) return;
            var sv = s.Survival;
            _levelText.text = "Sv " + s.Levels.Level;
            _xpBar.fillAmount = s.Levels.XpToNext > 0 ? (float)s.Levels.Xp / s.Levels.XpToNext : 1f;
            _xpText.text = $"{Format(s.Levels.Xp)} / {Format(s.Levels.XpToNext)} XP";
            _hpBar.fillAmount = sv.Health / sv.MaxHealth;
            _hpText.text = $"{Mathf.CeilToInt(sv.Health)} / {Mathf.RoundToInt(sv.MaxHealth)}";
            _oxyBar.fillAmount = sv.Oxygen / sv.MaxOxygen;
            _oxyText.text = $"{Mathf.CeilToInt(sv.Oxygen)} / {Mathf.RoundToInt(sv.MaxOxygen)}";
            _foodBar.fillAmount = sv.Hunger / sv.MaxHunger;
            _foodText.text = $"{Mathf.CeilToInt(sv.Hunger)} / {Mathf.RoundToInt(sv.MaxHunger)}";

            foreach (var kv in _resTexts)
                kv.Value.text = $"{Format(s.Bank.Get(kv.Key))}  <size=20><color=#9AA8D0>{ResourceTypes.DisplayName(kv.Key)}</color></size>";

            int drones = s.Upgrades.GetLevel(UpgradeId.HarvestDrone);
            if (drones > 0)
            {
                var r = IdleProduction.RatesPerSecond(drones);
                _droneText.text = $"Drone x{drones}: +{r[(int)ResourceType.Titanium] * 60f:0} Ti/dk, +{r[(int)ResourceType.Credits] * 60f:0} Kr/dk";
            }
            else _droneText.text = "Drone yok — Atölye'den üret";

            if (_gm.Player != null)
            {
                var p = _gm.Player.transform.position;
                var biome = WorldGen.BiomeAt(p.x, p.z);
                float tier = WorldGen.DangerTier(p);
                float shipDist = new Vector2(p.x, p.z).magnitude;
                string time = _gm.DayNight != null && _gm.DayNight.IsNight ? "GECE" : "GÜNDÜZ";
                string danger = tier < 1.3f ? "<color=#66FF88>Düşük</color>" : tier < 2.2f ? "<color=#FFB833>Orta</color>" : "<color=#FF4D59>Yüksek</color>";
                _worldText.text = $"{WorldGen.BiomeName(biome)}  •  {time}\nTehlike: {danger}  •  Gemi: {Mathf.RoundToInt(shipDist)} m {Arrow(p)}";

                bool inOxy = OxygenZones.Contains(p);
                if (sv.IsDead) _warningText.text = "";
                else if (sv.Oxygen <= 0f) _warningText.text = "OKSİJEN BİTTİ! Gemiye ya da gayzere dön";
                else if (sv.Oxygen < sv.MaxOxygen * 0.25f && !inOxy) _warningText.text = "Oksijen azalıyor";
                else if (sv.Hunger <= 0f) _warningText.text = "AÇLIK! Biyokütle ye";
                else if (inOxy && sv.Oxygen < sv.MaxOxygen - 0.5f) _warningText.text = "<color=#33E6FF>Oksijen doluyor…</color>";
                else _warningText.text = "";
            }

            var c = _gm.Combat;
            if (c != null)
            {
                _actionLabel.text = c.CurrentInteraction == InteractionKind.Harvest ? "TOPLA" : "SALDIR";
                _actionCooldown.fillAmount = c.ActionCooldown01;
                _autoLabel.text = c.AutoMode ? "OTO\n<size=18>AÇIK</size>" : "OTO\n<size=18>KAPALI</size>";
                _autoLabel.supportRichText = true;
                _autoImage.color = c.AutoMode ? new Color(0.1f, 0.6f, 0.75f, 0.9f) : new Color(0.2f, 0.22f, 0.35f, 0.85f);
            }
            if (_gm.Player != null) _dashCooldown.fillAmount = _gm.Player.DashCooldown01;
            if (_upgradePanel.IsOpen) _upgradePanel.Refresh();
        }

        /// <summary>Kameraya göre gemi yönü oku.</summary>
        private string Arrow(Vector3 p)
        {
            var cam = Camera.main;
            if (cam == null || new Vector2(p.x, p.z).magnitude < 15f) return "";
            Vector3 toShip = -p;
            toShip.y = 0f;
            float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), toShip, Vector3.up);
            string[] arrows = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };
            int idx = Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 45f) % 8;
            return arrows[idx];
        }

        public static string Format(long v)
        {
            if (v < 10_000) return v.ToString();
            if (v < 1_000_000) return (v / 1000f).ToString("0.#") + "B";
            if (v < 1_000_000_000) return (v / 1_000_000f).ToString("0.##") + "Mn";
            return (v / 1_000_000_000f).ToString("0.##") + "Mr";
        }
    }
}
