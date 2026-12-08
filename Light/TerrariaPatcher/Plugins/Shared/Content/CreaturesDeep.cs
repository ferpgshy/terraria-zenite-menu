using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    // The creatures under the ground, of the infections and of the Hallow.

    /// <summary>
    /// A mole with a drill for a snout. Swims through the ground under the player and bursts up to bite.
    /// </summary>
    public sealed class ToupeiraBroca : Creature
    {
        public ToupeiraBroca()
        {
            Width = 24;
            Height = 20;
            Stats(70, 20, 10, 0.6f);
        }

        protected override void Think()
        {
            var player = Target;
            if (State == 0)
            {
                // Inside the ground.
                NoGravity = true;
                TileCollide = false;
                CanBeHit = false;
                Contact = false;
                Opacity = 0f;
                var under = player.Center + new Vector2(0f, 90f);
                FlyTo(under, 4.5f, 12f);
                Direction = Velocity.X < 0 ? -1 : 1;
                if (Collision.SolidCollision(Position, Width, Height) && Age % 3 == 0)
                    Fx.Spark(Center, new Vector2(Rand(-1f, 1f), -Rand(0.5f, 2f)), new Color(120, 90, 60), 20, 2f, 0.1f, false);
                if (Age % 20 == 0 && Collision.SolidCollision(Position, Width, Height)) Fx.Sound(Fx.Style(SoundID.Dig), Center, -0.3f);

                if (++Timer > 90 && Math.Abs(player.Center.X - Center.X) < 70f && Center.Y > player.Center.Y)
                {
                    State = 1;
                    Timer = 0;
                    Velocity = new Vector2(Direction * 1.5f, -11f);
                    Fx.Burst(Center, new Color(150, 110, 70), 20, 4f, 26, 2f, 0.15f);
                    Fx.Sound(SoundID.Item14, Center, 0.4f);
                }

                return;
            }

            // Out in the air, until it lands and digs in again.
            NoGravity = false;
            CanBeHit = true;
            Contact = true;
            Opacity = 1f;
            TileCollide = Velocity.Y > 0f;
            Rotation = Velocity.Y * 0.05f * Direction;
            if (++Timer > 20 && (OnGround || Timer > 150))
            {
                State = 0;
                Timer = 0;
                Rotation = 0f;
            }
        }

        protected override string Frame()
        {
            return Velocity.Y < 0 ? "toupeira_b" : "toupeira_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(160, 120, 80); }
        }
    }

    /// <summary>
    /// A floating sac of spores from the glowing mushrooms. Swells when near and bursts a cloud that slows.
    /// </summary>
    public sealed class Esporangio : Creature
    {
        public Esporangio()
        {
            Width = 22;
            Height = 22;
            NoGravity = true;
            Glow = true;
            Stats(50, 14, 4, 1f);
        }

        protected override void Think()
        {
            var player = Target;
            Fx.Light(Center, new Color(90, 140, 255), 0.7f);
            if (State == 0)
            {
                FlyTo(player.Center + new Vector2(0f, (float) Math.Sin(Age / 30f) * 20f), 1.6f, 40f);
                DrawScale = 1f + (float) Math.Sin(Age / 20f) * 0.04f;
                if (Distance < 130f && ++Timer > 30)
                {
                    State = 1;
                    Timer = 0;
                }

                return;
            }

            Velocity *= 0.9f;
            Timer++;
            DrawScale = 1f + Timer / 60f * 0.5f;
            if (Timer < 60) return;

            for (var i = 0; i < 10; i++)
            {
                var spore = Fire(Kit.Polar(MathHelper.TwoPi * i / 10f, Rand(1.5f, 3f)), Damage / 2, null, new Color(90, 150, 255), 150, 14);
                spore.Drag = 0.97f;
                spore.TileCollide = false;
                spore.Paint = Kit.Orb(new Color(160, 200, 255), new Color(60, 110, 255), 3, 12f);
                spore.HitPlayer = (s, p) => p.AddBuff(BuffID.Slow, 180, true);
            }

            Fx.Sound(SoundID.Item95, Center, 0.2f);
            Fx.Burst(Center, new Color(120, 170, 255), 24, 4f, 30);
            State = 0;
            Timer = -150;
            DrawScale = 1f;
        }

        protected override string Frame()
        {
            return State == 1 || Cycle(2, 25) == 1 ? "esporangio_b" : "esporangio_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(110, 160, 255); }
        }
    }

    /// <summary>
    /// A geode that walks. Closed, it is only a hard stone; open, it shows its crystals and throws them.
    /// </summary>
    public sealed class GeodoVivo : Creature
    {
        private readonly int baseDefense;

        public GeodoVivo()
        {
            Width = 26;
            Height = 20;
            Stats(95, 22, 12, 0.4f);
            baseDefense = Defense;
        }

        protected override void Think()
        {
            var player = Target;
            var near = Distance < 340f && SeesTarget;
            if (near) A[0]++;
            else A[0] = Math.Max(0, A[0] - 2);
            State = A[0] > 40 ? 1 : 0;
            Defense = State == 1 ? baseDefense : baseDefense + 30;

            if (State == 0)
            {
                Velocity.X *= 0.9f;
                return;
            }

            FaceTarget();
            Fx.Light(Center, new Color(200, 120, 255), 0.5f);
            if (OnGround && ++Timer % 70 == 0) Velocity = new Vector2(Direction * 3f, -5f);
            if (Timer % 80 == 40)
            {
                for (var i = -1; i <= 1; i++)
                {
                    var shard = Fire(Combat.Toward(Center, player.Center, 8f).RotatedBy(i * 0.18f), Damage * 3 / 4, "s_cristal", new Color(210, 140, 255), 100, 8);
                    shard.Center = Center - new Vector2(0f, 6f);
                }

                Fx.Sound(SoundID.Item101, Center, 0.2f);
            }
        }

        protected override string Frame()
        {
            return State == 1 ? "geodo_b" : "geodo_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return State == 1 ? SoundID.Item27 : Fx.Style(SoundID.Tink); }
        }

        protected override Color DeathColor
        {
            get { return new Color(200, 140, 255); }
        }
    }

    /// <summary>
    /// A creature of the deep caves made of darkness and echo. Only seen when it calls, and its call confuses.
    /// </summary>
    public sealed class EcoSombrio : Creature
    {
        public EcoSombrio()
        {
            Width = 20;
            Height = 16;
            NoGravity = true;
            Stats(50, 18, 5, 1f);
        }

        protected override void Think()
        {
            var player = Target;
            var call = Age % 150;
            Opacity = call < 45 ? MathHelper.Lerp(1f, 0.08f, call / 45f) : 0.08f;
            Contact = Opacity > 0.3f;

            var goal = player.Center + new Vector2((float) Math.Sin(Age / 21f) * 90f, (float) Math.Cos(Age / 15f) * 50f - 30f);
            FlyTo(goal, 4f, 18f);
            Direction = Velocity.X < 0 ? -1 : 1;

            if (call == 0)
            {
                Kit.Wave(Center, Damage * 2 / 3, true, 10, 260, 50, new Color(150, 120, 220), Death).HitPlayer = (s, p) => p.AddBuff(BuffID.Confused, 120, true);
                Fx.Sound(SoundID.Item103, Center, -0.4f);
            }
        }

        protected override string Frame()
        {
            return Cycle(2, 6) == 0 ? "eco_a" : "eco_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(150, 120, 220); }
        }
    }

    /// <summary>
    /// A spider of glass that hangs under the cave ceiling and stretches glass threads that cut.
    /// </summary>
    public sealed class TecelaDeVidro : Creature
    {
        public TecelaDeVidro()
        {
            Width = 24;
            Height = 18;
            NoGravity = true;
            Stats(70, 20, 8, 0.3f);
        }

        protected override void Think()
        {
            var player = Target;
            // Clings under the ceiling and walks along it.
            var x = (int) (Center.X / 16f);
            var ceiling = TileSolid(x, (int) ((Position.Y - 4f) / 16f));
            if (!ceiling) Velocity.Y = Math.Min(Velocity.Y + 0.2f, 4f);
            else Velocity.Y = 0f;
            if (!ceiling && OnGround) Velocity.Y = -6f;

            FaceTarget();
            Velocity.X = MathHelper.Lerp(Velocity.X, Direction * 1.2f, 0.05f);

            if (++Timer >= 160 && Distance < 450f)
            {
                Timer = 0;
                var aim = player.Center + new Vector2(Rand(-40f, 40f), 20f);
                var start = Center;
                var dir = Combat.Toward(start, aim, 1f);
                var end = start;
                for (var d = 0f; d < 500f; d += 8f)
                {
                    end = start + dir * d;
                    if (TileSolid((int) (end.X / 16f), (int) (end.Y / 16f))) break;
                }

                var thread = new Shot
                {
                    Center = (start + end) / 2f, Velocity = Vector2.Zero, Damage = Damage * 2 / 3, Hostile = true, Life = 300, Pierce = -1,
                    TileCollide = false, FaceVelocity = false, Size = 1, Cooldown = 40, Death = Death
                };
                thread.Paint = s =>
                {
                    var shine = 0.5f + 0.3f * (float) Math.Sin(s.Age / 6f);
                    Kit.Line(start, end, new Color(200, 240, 255) * (shine * Math.Min(1f, s.Life / 30f)), 2f);
                };
                thread.Ai = s =>
                {
                    var p = Main.LocalPlayer;
                    if (s.Age > 10 && !p.dead && Kit.Crosses(start, end, p.Hitbox) && !p.immune)
                    {
                        Combat.HurtPlayer(p, s.Damage, p.Center.X < s.Center.X ? -1 : 1, s.Death);
                        p.AddBuff(BuffID.Bleeding, 300, true);
                    }
                };
                Shots.Add(thread);
                Fx.Sound(SoundID.Item7, Center, 0.4f);
            }
        }

        protected override string Frame()
        {
            return Cycle(2, 9) == 0 ? "tecela_a" : "tecela_b";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.Item27; }
        }

        protected override Color DeathColor
        {
            get { return new Color(200, 240, 255); }
        }
    }

    /// <summary>
    /// A crawling hole in the world of the Corruption. Pulls everything toward its mouth.
    /// </summary>
    public sealed class VazioRastejante : Creature
    {
        public VazioRastejante()
        {
            Width = 30;
            Height = 16;
            Stats(90, 22, 8, 0.3f);
        }

        protected override void Think()
        {
            var player = Target;
            FaceTarget();
            Walk(Direction * 0.9f, 0.05f, 4f);

            if (Distance < 340f && !player.dead && SeesTarget)
            {
                var pull = Combat.Toward(player.Center, Center, 0.14f);
                // Never past the speeds the game itself gives, or the player sticks on single blocks.
                if (player.velocity.Length() < 7f) player.velocity += new Vector2(pull.X, pull.Y * 0.4f);
                if (Age % 3 == 0)
                {
                    var at = player.Center + new Vector2(Rand(-20f, 20f), Rand(-20f, 20f));
                    Fx.Spark(at, Combat.Toward(at, Center, 4f), new Color(140, 90, 200), 30, 2f);
                }
            }

            if (Age % 4 == 0) Fx.Spark(Center + Kit.Polar(Rand(0f, 6.28f), 22f), Combat.Toward(Center + Kit.Polar(Rand(0f, 6.28f), 22f), Center, 1f), new Color(80, 40, 120), 22, 2f);
        }

        protected override string Frame()
        {
            return Cycle(2, 12) == 0 ? "vazio_a" : "vazio_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(130, 80, 190); }
        }
    }

    /// <summary>
    /// A dark cocoon of the infections. Each hit wakes a moth that flies out at the player.
    /// </summary>
    public sealed class LarvaEclipsada : Creature
    {
        private int moths;

        public LarvaEclipsada()
        {
            Width = 18;
            Height = 26;
            Contact = false;
            Stats(110, 0, 10, 0f);
        }

        protected override void Think()
        {
            Velocity.X = 0f;
            Rotation = Distance < 300f ? (float) Math.Sin(Age / 4f) * 0.08f : 0f;
        }

        protected override void OnHurt(int damage, int direction)
        {
            if (moths >= 5) return;
            moths++;
            var moth = new Mariposinha { Kind = Creatures.Find("mariposinha") };
            moth.Death = Death;
            moth.Center = Center - new Vector2(0f, 10f);
            moth.Velocity = new Vector2(Rand(-3f, 3f), -4f);
            Creatures.All.Add(moth);
            Fx.Sound(SoundID.Item97, Center, 0.4f);
        }

        protected override string Frame()
        {
            return moths >= 3 ? "larva_b" : "larva_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit18; }
        }

        protected override Color DeathColor
        {
            get { return new Color(120, 80, 150); }
        }
    }

    /// <summary>
    /// The moth of the eclipsed cocoon: small, quick and fragile.
    /// </summary>
    public sealed class Mariposinha : Creature
    {
        public Mariposinha()
        {
            Width = 14;
            Height = 12;
            NoGravity = true;
            Stats(12, 12, 0, 1.5f);
        }

        protected override void Think()
        {
            var goal = Target.Center + new Vector2((float) Math.Sin(Age / 8f + A[0]) * 40f, (float) Math.Cos(Age / 10f) * 30f);
            FlyTo(goal, 5f, 14f);
            Direction = Velocity.X < 0 ? -1 : 1;
            if (Age > 1500) Vanish();
        }

        protected override string Frame()
        {
            return Cycle(2, 3) == 0 ? "mariposa_a" : "mariposa_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(160, 110, 190); }
        }
    }

    /// <summary>
    /// A heart that left its body in the Crimson. Each beat is a shock wave, and it mends the creatures near it.
    /// </summary>
    public sealed class CoracaoErrante : Creature
    {
        public CoracaoErrante()
        {
            Width = 22;
            Height = 22;
            NoGravity = true;
            Stats(100, 20, 8, 0.8f);
        }

        protected override void Think()
        {
            var player = Target;
            var beat = Age % 75;
            DrawScale = beat < 8 ? 1.15f : beat < 16 ? 1.05f : 1f;
            FlyTo(player.Center + new Vector2((float) Math.Sin(Age / 60f) * 120f, -50f), 2.4f, 30f);
            FaceTarget();
            if (Age % 5 == 0) Fx.Spark(Center + new Vector2(Rand(-6f, 6f), 8f), new Vector2(0f, 1.5f), new Color(180, 20, 40), 30, 2f, 0.1f, false);

            if (++Timer >= 150)
            {
                Timer = 0;
                Kit.Wave(Center, Damage * 2 / 3, true, 8, 220, 40, new Color(255, 70, 90), Death);
                foreach (var other in Creatures.All)
                    if (other != this && !other.Dead && Vector2.Distance(other.Center, Center) < 300f) other.Heal(other.LifeMax / 10);
                Fx.Sound(SoundID.Item4, Center, -0.5f);
            }
        }

        protected override string Frame()
        {
            return Age % 75 < 10 ? "coracao_b" : "coracao_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(220, 40, 60); }
        }
    }

    /// <summary>
    /// A leech of the Crimson that sings. Its notes open wounds, and its bite heals it.
    /// </summary>
    public sealed class SanguessugaCantora : Creature
    {
        public SanguessugaCantora()
        {
            Width = 32;
            Height = 12;
            Stats(85, 18, 6, 0.7f);
        }

        protected override void Think()
        {
            var player = Target;
            FaceTarget();
            Walk(Direction * (Distance > 250f ? 2.2f : 0.6f), 0.1f, 5f);

            if (Distance < 260f && ++Timer >= 50 && SeesTarget)
            {
                Timer = 0;
                var note = Fire(Combat.Toward(Center, player.Center, 4f), Damage * 2 / 3, Chance(2) ? "s_nota" : "s_nota2", new Color(255, 80, 120), 150, 10);
                note.FaceVelocity = false;
                note.TileCollide = false;
                var phase = Rand(0f, 6f);
                note.Ai = s =>
                {
                    var side = new Vector2(-s.Velocity.Y, s.Velocity.X);
                    if (side != Vector2.Zero) side.Normalize();
                    s.Center += side * (float) Math.Sin(s.Age / 6f + phase) * 1.8f;
                };
                note.HitPlayer = (s, p) => p.AddBuff(BuffID.Bleeding, 300, true);
                Fx.Sound(SoundID.Item26, Center, Rand(-0.3f, 0.5f));
            }
        }

        protected override void OnTouch(Player player)
        {
            Heal(Damage / 2);
        }

        protected override string Frame()
        {
            return Cycle(2, 10) == 0 ? "sanguessuga_a" : "sanguessuga_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(200, 40, 70); }
        }
    }

    /// <summary>
    /// A walking prism of the Hallow. Throws a fan of three lights, and a shot that hits it may come back.
    /// </summary>
    public sealed class PrismaAndante : Creature
    {
        private static readonly Color[] colors = { new Color(255, 90, 110), new Color(110, 255, 140), new Color(110, 160, 255) };

        public PrismaAndante()
        {
            Width = 20;
            Height = 32;
            Stats(120, 26, 14, 0.4f);
        }

        protected override void Think()
        {
            var player = Target;
            FaceTarget();
            Walk(Direction * 1.3f, 0.08f, 6f);
            Fx.Light(Center, Main.hslToRgb(Age / 200f % 1f, 0.8f, 0.6f), 0.6f);

            if (++Timer >= 140 && SeesTarget)
            {
                Timer = 0;
                for (var i = 0; i < 3; i++)
                {
                    var color = colors[i];
                    var ray = Fire(Combat.Toward(Center, player.Center, 9f).RotatedBy((i - 1) * 0.2f), Damage * 2 / 3, null, color, 90, 8);
                    ray.Paint = s =>
                    {
                        Kit.Line(s.Center - s.Velocity * 2.5f, s.Center, color, 3f);
                        Fx.Glow(s.Center, 10f, color);
                    };
                }

                Fx.Sound(SoundID.Item12, Center, 0.3f);
            }
        }

        protected override void OnHurt(int damage, int direction)
        {
            if (!Chance(4) || Target.dead) return;
            var color = colors[Main.rand.Next(3)];
            var back = Fire(Combat.Toward(Center, Target.Center, 10f), Damage / 2, null, color, 60, 8);
            back.Paint = s => Kit.Line(s.Center - s.Velocity * 2f, s.Center, color, 3f);
        }

        protected override string Frame()
        {
            return Math.Abs(Velocity.X) > 0.3f && Cycle(2, 9) == 1 ? "prisma_b" : "prisma_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.Item27; }
        }

        protected override Color DeathColor
        {
            get { return Main.hslToRgb(Age / 200f % 1f, 0.8f, 0.7f); }
        }
    }

    /// <summary>
    /// A dream bubble of the Hallow. Touching it, the player is stuck in a dream for a moment.
    /// </summary>
    public sealed class BolhaSonhadora : Creature
    {
        public BolhaSonhadora()
        {
            Width = 24;
            Height = 24;
            NoGravity = true;
            TileCollide = false;
            Glow = true;
            Stats(70, 12, 4, 1.4f);
        }

        protected override void Think()
        {
            Opacity = 0.85f;
            if (A[0] > 0)
            {
                A[0]--;
                FlyTo(Target.Center + new Vector2(0f, -220f), 3f, 25f);
                return;
            }

            var goal = Target.Center + new Vector2((float) Math.Sin(Age / 40f) * 80f, (float) Math.Sin(Age / 23f) * 40f);
            FlyTo(goal, 2f, 50f);
            Fx.Light(Center, new Color(255, 190, 240), 0.5f);
        }

        protected override void OnTouch(Player player)
        {
            player.AddBuff(BuffID.Webbed, 50, true);
            A[0] = 150;
            Fx.Burst(player.Center, new Color(255, 200, 250), 20, 3f, 30);
            Fx.Sound(SoundID.Item85, player.Center, 0.2f);
        }

        protected override string Frame()
        {
            return Cycle(2, 18) == 0 ? "bolha_a" : "bolha_b";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.Item85; }
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 190, 240); }
        }
    }
}
