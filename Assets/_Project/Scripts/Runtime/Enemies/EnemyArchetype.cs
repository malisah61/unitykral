using UnityEngine;

namespace NexusEternal.Enemies
{
    public enum EnemyKind
    {
        ScoutDrone = 0,
        AlienHunter = 1,
        PlasmaBeast = 2,
    }

    /// <summary>Düşman türünün temel değerleri. Tehlike kademesiyle çarpılır.</summary>
    public sealed class EnemyArchetype
    {
        public EnemyKind Kind;
        public string DisplayName;
        public float Health;
        public float Damage;
        public float Speed;
        public float AttackRange;
        public float AttackInterval;
        public float AggroRange;
        public float HoverHeight;     // drone havada süzülür
        public float Radius;
        public long Xp;
        public long Credits;
        public bool NightOnly;
        public Color MainColor;
        public Color GlowColor;

        public static readonly EnemyArchetype[] All =
        {
            new EnemyArchetype
            {
                Kind = EnemyKind.ScoutDrone, DisplayName = "Gözcü Drone", Health = 28f, Damage = 4f, Speed = 4.6f,
                AttackRange = 2.2f, AttackInterval = 1.1f, AggroRange = 15f, HoverHeight = 1.4f, Radius = 0.6f,
                Xp = 12, Credits = 4, MainColor = new Color(0.35f, 0.4f, 0.5f), GlowColor = new Color(1f, 0.35f, 0.3f),
            },
            new EnemyArchetype
            {
                Kind = EnemyKind.AlienHunter, DisplayName = "Uzaylı Avcı", Health = 65f, Damage = 9f, Speed = 3.7f,
                AttackRange = 1.9f, AttackInterval = 1.3f, AggroRange = 13f, HoverHeight = 0f, Radius = 0.7f,
                Xp = 26, Credits = 9, MainColor = new Color(0.25f, 0.5f, 0.2f), GlowColor = new Color(1f, 0.9f, 0.2f),
            },
            new EnemyArchetype
            {
                Kind = EnemyKind.PlasmaBeast, DisplayName = "Plazma Canavarı", Health = 220f, Damage = 20f, Speed = 2.9f,
                AttackRange = 2.6f, AttackInterval = 1.8f, AggroRange = 16f, HoverHeight = 0f, Radius = 1.3f,
                Xp = 75, Credits = 28, NightOnly = true, MainColor = new Color(0.35f, 0.12f, 0.45f), GlowColor = new Color(0.9f, 0.4f, 1f),
            },
        };

        public static EnemyArchetype Get(EnemyKind kind) => All[(int)kind];
    }
}
