using System;
using System.Collections;
using NexusEternal.Core;
using NexusEternal.Core.Economy;
using NexusEternal.Enemies;
using NexusEternal.Player;
using NexusEternal.UI;
using NexusEternal.World;
using UnityEngine;

namespace NexusEternal
{
    /// <summary>
    /// Oyunun kompozisyon kökü: kaydı yükler, dünyayı/oyuncuyu/arayüzü kurar, sistemleri
    /// birbirine bağlar ve uygulama arka plana geçince kaydeder.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        private const float AutosaveInterval = 30f;
        private const float SurvivalTickInterval = 0.2f;

        public static GameManager Instance { get; private set; }

        public GameSession Session { get; private set; }
        public SaveService Saves { get; private set; }
        public PlayerController Player { get; private set; }
        public PlayerCombat Combat { get; private set; }
        public CameraRig Rig { get; private set; }
        public WorldStreamer World { get; private set; }
        public EnemyManager Enemies { get; private set; }
        public DayNightCycle DayNight { get; private set; }
        public Hud Hud { get; private set; }

        private bool _booted;
        private bool _lowOxygenWarned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            try
            {
                Boot();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                GameEvents.RaiseToast("Başlatma hatası: " + e.Message, Palette.Danger);
            }
        }

        private void Boot()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;

            Saves = new SaveService();
            Session = new GameSession(Saves.Load(Environment.TickCount & 0x7FFFFFFF));
            WorldGen.Init(Session.Data.worldSeed);

            SetupLighting(out var sun);

            var worldRoot = new GameObject("World").transform;
            CrashedShip.Build(worldRoot);

            Vector3 spawn = CrashedShip.SpawnPoint;
            var pd = Session.Data.player;
            if (pd.hasPosition) spawn = new Vector3(pd.posX, pd.posY, pd.posZ);
            spawn.y = WorldGen.HeightAt(spawn.x, spawn.z) + 0.3f;

            World = new GameObject("WorldStreamer").AddComponent<WorldStreamer>();
            World.transform.SetParent(worldRoot, false);
            World.BuildAroundNow(spawn);

            Player = PlayerController.Create(spawn);
            Rig = CameraRig.Create(Player.transform);
            Player.SetCamera(Rig.transform);
            Player.MoveSpeed = Session.Stats.MoveSpeed;
            World.Init(Player.transform);

            DayNight = gameObject.AddComponent<DayNightCycle>();
            DayNight.Init(sun);

            Enemies = new GameObject("Enemies").AddComponent<EnemyManager>();
            Enemies.Init(Player.transform, DayNight, () => !Session.Survival.IsDead, OnEnemyAttack, OnEnemyKilled);

            Combat = Player.gameObject.AddComponent<PlayerCombat>();
            Combat.Init(this, Player);

            new GameObject("FloatingText").AddComponent<FloatingTextManager>().Init(Rig.Camera);

            Hud = Hud.Create(this);
            Player.Input.Joystick = Hud.Joystick;
            Player.Input.ActionButton = Hud.ActionButton;

            Session.Survival.Died += OnPlayerDied;
            Session.Levels.LeveledUp += OnLevelUp;
            Session.StatsChanged += s => { if (Player != null) Player.MoveSpeed = s.MoveSpeed; };

            HandleOfflineProgress();

            _booted = true;
            StartCoroutine(SurvivalLoop());
            StartCoroutine(AutosaveLoop());
            GameEvents.RaiseToast(Session.Data.stats.playSeconds < 1 ? "Kaza yaptın. Hayatta kal, kaynak topla, gemini onar!" : "Tekrar hoş geldin, kaşif.", Palette.NeonCyan);
        }

        private static void SetupLighting(out Light sun)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.32f, 0.5f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 95f;
            RenderSettings.fogColor = Palette.Fog;
            RenderSettings.skybox = null;

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, 35f, 0f);
            QualitySettings.shadowDistance = 45f;
        }

        // ---------------- Döngüler ----------------

        private IEnumerator SurvivalLoop()
        {
            var wait = new WaitForSeconds(SurvivalTickInterval);
            float last = Time.time;
            while (true)
            {
                yield return wait;
                float dt = Time.time - last;
                last = Time.time;
                if (dt <= 0f) continue;

                Session.Data.stats.playSeconds += dt;
                Session.TickIdle(dt);

                if (Session.Survival.IsDead) continue;
                bool inZone = OxygenZones.Contains(Player.transform.position);
                Session.Survival.Tick(dt, inZone);

                float oxy01 = Session.Survival.Oxygen / Session.Survival.MaxOxygen;
                if (!inZone && oxy01 < 0.25f && !_lowOxygenWarned)
                {
                    _lowOxygenWarned = true;
                    GameEvents.RaiseToast("UYARI: Oksijen %25'in altında!", Palette.Warning);
                }
                else if (oxy01 > 0.5f) _lowOxygenWarned = false;
            }
        }

        private IEnumerator AutosaveLoop()
        {
            var wait = new WaitForSecondsRealtime(AutosaveInterval);
            while (true)
            {
                yield return wait;
                SaveNow();
            }
        }

        // ---------------- Oyun olayları ----------------

        private void OnEnemyAttack(Enemy e)
        {
            if (Session.Survival.IsDead) return;
            Vector3 at = Player.transform.position + Vector3.up * 2f;
            if (Player.IsDashing)
            {
                GameEvents.RaiseFloatingText(at, "KAÇINDI", Palette.NeonCyan, 0.9f);
                return;
            }
            float dmg = Session.MitigateDamage(e.Damage * UnityEngine.Random.Range(0.85f, 1.15f));
            Session.Survival.ApplyDamage(dmg);
            GameEvents.RaiseFloatingText(at, "-" + Mathf.CeilToInt(dmg), Palette.Danger, 1f);
            GameEvents.RaisePlayerDamaged();
        }

        private void OnEnemyKilled(Enemy e)
        {
            long xp = e.XpReward, credits = e.CreditReward;
            Session.RewardKill(xp, credits);
            Vector3 at = e.transform.position + Vector3.up * 2.2f;
            GameEvents.RaiseFloatingText(at, $"+{xp} XP  +{credits} Kr", Palette.Gold, 1f);

            // Ganimet: güçlü düşmanlar değerli kaynak bırakır.
            if (e.Archetype.Kind == EnemyKind.PlasmaBeast)
            {
                long crystals = 1 + Mathf.FloorToInt(e.Tier);
                Session.Bank.Add(ResourceType.NexusCrystal, crystals);
                GameEvents.RaiseToast($"Plazma Canavarı yenildi! +{crystals} Nexus Kristali", Palette.NeonPurple);
            }
            else if (e.Archetype.Kind == EnemyKind.AlienHunter && UnityEngine.Random.value < 0.5f)
            {
                Session.Bank.Add(ResourceType.Biomass, 3);
            }
            else if (e.Archetype.Kind == EnemyKind.ScoutDrone && UnityEngine.Random.value < 0.4f)
            {
                Session.Bank.Add(ResourceType.Titanium, 2);
            }
        }

        private void OnLevelUp(int level)
        {
            GameEvents.RaiseToast($"SEVİYE ATLADIN! Seviye {level} — can yenilendi, güç arttı", Palette.Gold);
            if (Player != null) GameEvents.RaiseFloatingText(Player.transform.position + Vector3.up * 2.6f, "SEVİYE " + level, Palette.Gold, 1.6f);
        }

        private void OnPlayerDied()
        {
            Session.Data.stats.deaths++;
            Player.Frozen = true;
            Combat.SetAutoModeSilently(false);
            // Ceza: taşınan ham kaynakların bir kısmı kaybolur (kredi ve kristal güvende).
            long ti = Session.Bank.Get(ResourceType.Titanium) * 15 / 100;
            long bio = Session.Bank.Get(ResourceType.Biomass) * 15 / 100;
            Session.Bank.TrySpend(new[] { new ResourceAmount(ResourceType.Titanium, ti), new ResourceAmount(ResourceType.Biomass, bio) });
            Hud.ShowDeath(ti + bio > 0 ? $"Kaybedilen: {ti} Titanyum, {bio} Biyokütle" : "");
            SaveNow();
        }

        public void Respawn()
        {
            Session.Survival.Respawn();
            var p = CrashedShip.SpawnPoint;
            p.y = WorldGen.HeightAt(p.x, p.z) + 0.3f;
            Player.Teleport(p);
            Player.Frozen = false;
            SaveNow();
        }

        public void TryEat()
        {
            if (Session.Survival.IsDead) return;
            if (Session.TryEat())
                GameEvents.RaiseToast($"Biyokütle yedin (+{GameSession.FoodNutrition:0} tokluk)", Palette.Good);
            else if (Session.Survival.Hunger >= Session.Survival.MaxHunger - 1f)
                GameEvents.RaiseToast("Zaten toksun", Palette.TextDim);
            else
                GameEvents.RaiseToast($"{GameSession.FoodBiomassCost} Biyokütle gerekli — bitkileri topla", Palette.Danger);
        }

        // ---------------- Kayıt ----------------

        private void HandleOfflineProgress()
        {
            var r = Session.ApplyOfflineProgress(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (r.ClockTampered)
                GameEvents.RaiseToast("Cihaz saati geri alınmış: çevrimdışı kazanç verilmedi", Palette.Warning);
            else if (r.HasGains && Hud != null)
                Hud.ShowOfflineRewards(r);
        }

        public void SaveNow()
        {
            if (!_booted || Session == null) return;
            var pd = Session.Data.player;
            if (Player != null && !Session.Survival.IsDead)
            {
                var p = Player.transform.position;
                pd.posX = p.x; pd.posY = p.y; pd.posZ = p.z;
                pd.hasPosition = true;
            }
            Session.MarkTime(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Saves.Save(Session.Data);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!_booted) return;
            if (paused) SaveNow();
            else HandleOfflineProgress(); // arka plandan dönüş: geçen süre için idle kazanç
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();
    }
}
