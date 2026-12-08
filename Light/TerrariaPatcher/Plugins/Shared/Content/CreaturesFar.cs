using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    // The creatures of the Dungeon, the Underworld, the sky, the meteorites and the graveyards.

    /// <summary>
    /// A spellbook that flies by flapping its pages. Keeps its distance and casts three glyphs in turn.
    /// </summary>
    public sealed class GrimorioVoador : Creature
    {
        public GrimorioVoador()
        {
            Width = 24;
            Height = 18;
            NoGravity = true;
            TileCollide = false;
            Stats(110, 24, 10, 0.6f);
        }

        protected override void Think()
        {
            var player = Target;
            var away = Center - player.Center;
            if (away == Vector2.Zero) away = new Vector2(0f, -1f);
            away.Normalize();
            FlyTo(player.Center + away * 230f + new Vector2(0f, -40f), 3.5f, 25f);
            FaceTarget();

            if (++Timer < 110 || !SeesTarget) return;
            Timer = 0;
            var spell = State++ % 3;
            Fx.Sound(SoundID.Item8, Center, 0.1f * spell);
            if (spell == 0)
            {
                for (var i = 0; i < 3; i++)
                {
                    var bolt = Fire(Combat.Toward(Center, player.Center, 7f + i), Damage * 2 / 3, "s_runa_fogo", new Color(255, 140, 60), 120, 10);
                    bolt.HitPlayer = (s, p) => p.AddBuff(BuffID.OnFire, 180, true);
                }
            }
            else if (spell == 1)
            {
                var shard = Fire(Combat.Toward(Center, player.Center, 5f), Damage, "s_runa_gelo", new Color(150, 220, 255), 70, 14);
                shard.OnDeath = s =>
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var bit = new Shot
                        {
                            Center = s.Center, Velocity = Kit.Polar(MathHelper.PiOver4 + MathHelper.PiOver2 * i, 5f), Damage = s.Damage / 2, Hostile = true,
                            Sprite = "s_gelo", Life = 60, Size = 8, Death = s.Death
                        };
                        bit.HitPlayer = (b, p) => p.AddBuff(BuffID.Frostburn, 120, true);
                        Shots.Add(bit);
                    }

                    Fx.Burst(s.Center, new Color(190, 235, 255), 14, 3f);
                };
            }
            else
            {
                var orb = Fire(Combat.Toward(Center, player.Center, 4f), Damage, "s_runa_arcana", new Color(210, 120, 255), 240, 12);
                orb.TileCollide = false;
                orb.FaceVelocity = false;
                orb.Spin = 0.1f;
                orb.Ai = s => Kit.Homing(s, 0.04f, 600f);
            }
        }

        protected override string Frame()
        {
            return Cycle(2, 6) == 0 ? "grimorio_a" : "grimorio_b";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit15; }
        }

        protected override Color DeathColor
        {
            get { return new Color(210, 170, 110); }
        }
    }

    /// <summary>
    /// A haunted candelabrum of the Dungeon. Its three flames leave it one by one and hunt the player.
    /// </summary>
    public sealed class CasticalAssombrado : Creature
    {
        public CasticalAssombrado()
        {
            Width = 22;
            Height = 28;
            NoGravity = true;
            TileCollide = false;
            Stats(100, 22, 12, 0.5f);
            A[0] = 3;
        }

        private Vector2 FlameAt(int i)
        {
            return Center + new Vector2((i - 1) * 9f, -18f + (i == 1 ? -4f : 0f));
        }

        protected override void Think()
        {
            var player = Target;
            FlyTo(player.Center + new Vector2((float) Math.Sin(Age / 70f) * 180f, -90f), 2.2f, 40f);
            FaceTarget();
            for (var i = 0; i < (int) A[0]; i++) Fx.Light(FlameAt(i), new Color(120, 220, 255), 0.7f);

            if (A[0] < 3 && ++A[1] > 420)
            {
                A[1] = 0;
                A[0]++;
            }

            if (A[0] >= 1 && ++Timer >= 120 && SeesTarget)
            {
                Timer = 0;
                A[0]--;
                var wisp = Fire(new Vector2(Rand(-2f, 2f), -3f), Damage, null, new Color(120, 220, 255), 240, 12);
                wisp.Center = FlameAt((int) A[0]);
                wisp.TileCollide = false;
                wisp.Paint = s =>
                {
                    Fx.Glow(s.Center, 14f, new Color(80, 200, 255));
                    Kit.Sprite("s_chama", s.Center, 0f);
                };
                wisp.Ai = s =>
                {
                    if (s.Age > 20) Kit.Homing(s, 0.06f, 900f);
                    if (s.Velocity.Length() < 6f) s.Velocity *= 1.03f;
                    if (s.Age % 2 == 0) Fx.Spark(s.Center, -s.Velocity * 0.2f, new Color(120, 220, 255), 20, 2f);
                };
                Fx.Sound(SoundID.Item20, Center, 0.5f);
            }
        }

        protected override void PaintAfter()
        {
            for (var i = 0; i < (int) A[0]; i++)
            {
                var flicker = (float) Math.Sin(Age / 4f + i) * 0.1f;
                Fx.Glow(FlameAt(i), 10f, new Color(80, 200, 255) * (0.8f + flicker));
                Kit.Sprite("s_chama", FlameAt(i), 0f, 1f, true, 1f + flicker);
            }
        }

        protected override string Frame()
        {
            return "castical_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit4; }
        }

        protected override Color DeathColor
        {
            get { return new Color(150, 220, 255); }
        }
    }

    /// <summary>
    /// A salamander of living embers. Leaps in arcs over the ash and spits sparks of fire.
    /// </summary>
    public sealed class SalamandraDeBrasa : Creature
    {
        public SalamandraDeBrasa()
        {
            Width = 32;
            Height = 14;
            Stats(120, 28, 14, 0.5f);
        }

        protected override void Think()
        {
            var player = Target;
            Fx.Light(Center, new Color(255, 120, 40), 0.7f);
            if (Age % 4 == 0) Fx.Spark(Center + new Vector2(-Direction * 14f, 0f), new Vector2(0f, -1f), new Color(255, 140, 50), 20, 2f);

            if (!OnGround)
            {
                if (Age % 2 == 0) Fx.Spark(Center, -Velocity * 0.2f, new Color(255, 100, 30), 26, 2f, 0.05f);
                return;
            }

            FaceTarget();
            Walk(Direction * 2f, 0.15f, 6f);
            if (++Timer % 100 == 0)
            {
                Velocity = new Vector2(Direction * 6f, -8f);
                Fx.Sound(SoundID.Item20, Center, -0.2f);
            }

            if (Timer % 100 == 50 && SeesTarget)
            {
                for (var i = 0; i < 2; i++)
                {
                    var ember = Fire(new Vector2(Direction * Rand(3f, 6f), -Rand(4f, 7f)), Damage * 2 / 3, "s_brasa", new Color(255, 140, 50), 160, 8);
                    ember.Gravity = 0.2f;
                    ember.FaceVelocity = false;
                    ember.HitPlayer = (s, p) => p.AddBuff(BuffID.OnFire, 240, true);
                }
            }
        }

        protected override string Frame()
        {
            return !OnGround || Cycle(2, 7) == 1 ? "salamandra_b" : "salamandra_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 130, 40); }
        }
    }

    /// <summary>
    /// A golem of slag from the forges of the Underworld. Its stomp sends waves along the ground, and dead it
    /// breaks into two living lumps.
    /// </summary>
    public sealed class GolemDeEscoria : Creature
    {
        public GolemDeEscoria()
        {
            Width = 32;
            Height = 36;
            Stats(220, 32, 20, 0.15f);
        }

        protected override void Think()
        {
            var player = Target;
            Fx.Light(Center, new Color(255, 110, 40), 0.6f);
            if (State == 1)
            {
                Velocity.X *= 0.8f;
                if (++Timer == 25)
                {
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var wave = Fire(new Vector2(side * 5f, 0f), Damage * 2 / 3, null, new Color(255, 120, 40), 50, 16);
                        wave.Center = new Vector2(Center.X + side * 16f, Position.Y + Height - 8f);
                        wave.TileCollide = false;
                        wave.Paint = s =>
                        {
                            for (var i = 0; i < 3; i++)
                                Fx.Spark(s.Center + new Vector2(Rand(-6f, 6f), 4f), new Vector2(0f, -Rand(1f, 3f)), new Color(255, 120, 40), 16, 3f, 0.1f);
                        };
                        wave.HitPlayer = (s, p) => p.AddBuff(BuffID.OnFire, 180, true);
                    }

                    Fx.Sound(SoundID.Item14, Center, -0.4f);
                    Fx.Burst(new Vector2(Center.X, Position.Y + Height), new Color(255, 140, 60), 24, 4f, 26, 3f, 0.15f);
                }

                if (Timer > 60)
                {
                    State = 0;
                    Timer = 0;
                }

                return;
            }

            FaceTarget();
            Walk(Direction * 0.9f, 0.05f, 7f);
            if (OnGround && Distance < 140f && ++Timer > 40)
            {
                State = 1;
                Timer = 0;
            }
        }

        protected override void OnDeath()
        {
            for (var i = 0; i < 2; i++)
            {
                var lump = new Escorinha { Kind = Creatures.Find("escorinha"), Death = Death };
                lump.Center = Center + new Vector2((i * 2 - 1) * 10f, 0f);
                lump.Velocity = new Vector2((i * 2 - 1) * 3f, -5f);
                Creatures.All.Add(lump);
            }
        }

        protected override string Frame()
        {
            if (State == 1) return "golem_b";
            return Math.Abs(Velocity.X) > 0.2f && Cycle(2, 14) == 1 ? "golem_b" : "golem_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit41; }
        }

        protected override Terraria.Audio.LegacySoundStyle DeathSound
        {
            get { return SoundID.NPCDeath43; }
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 130, 50); }
        }
    }

    /// <summary>
    /// A hopping lump of hot slag, left by a dead golem.
    /// </summary>
    public sealed class Escorinha : Creature
    {
        public Escorinha()
        {
            Width = 18;
            Height = 14;
            Stats(45, 18, 8, 0.8f);
        }

        protected override void Think()
        {
            Fx.Light(Center, new Color(255, 110, 40), 0.4f);
            if (!OnGround) return;
            Velocity.X *= 0.8f;
            FaceTarget();
            if (++Timer > 45)
            {
                Timer = 0;
                Velocity = new Vector2(Direction * 3.5f, -6f);
            }
        }

        protected override string Frame()
        {
            return "escorinha_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 130, 50); }
        }
    }

    /// <summary>
    /// A manta ray of the high sky. Glides in long waves and calls lightning down on whoever is below it.
    /// </summary>
    public sealed class ArraiaCeleste : Creature
    {
        public ArraiaCeleste()
        {
            Width = 38;
            Height = 16;
            NoGravity = true;
            TileCollide = false;
            Stats(90, 24, 8, 0.7f);
        }

        protected override void Think()
        {
            var player = Target;
            var swoop = Age % 300 > 240;
            var goal = swoop ? player.Center : player.Center + new Vector2((float) Math.Sin(Age / 90f) * 260f, -200f + (float) Math.Sin(Age / 30f) * 20f);
            FlyTo(goal, swoop ? 8f : 4f, swoop ? 12f : 30f);
            Direction = Velocity.X < 0 ? -1 : 1;
            Rotation = Velocity.Y * 0.04f * Direction;
            Fx.Light(Center, new Color(160, 200, 255), 0.4f);

            if (++Timer >= 160 && Math.Abs(player.Center.X - Center.X) < 80f && player.Center.Y > Center.Y)
            {
                Timer = 0;
                var bolt = Fire(new Vector2(0f, 16f), Damage, null, new Color(200, 230, 255), 50, 14);
                bolt.TileCollide = true;
                var from = Center;
                bolt.Paint = s =>
                {
                    var last = from;
                    var steps = (int) Math.Max(2, (s.Center.Y - from.Y) / 24f);
                    for (var i = 1; i <= steps; i++)
                    {
                        var next = Vector2.Lerp(from, s.Center, i / (float) steps) + new Vector2(i == steps ? 0f : Rand(-10f, 10f), 0f);
                        Kit.Line(last, next, new Color(220, 240, 255), 2f);
                        last = next;
                    }

                    Fx.Glow(s.Center, 16f, new Color(160, 200, 255));
                };
                bolt.HitPlayer = (s, p) => p.AddBuff(BuffID.Electrified, 120, true);
                Fx.Sound(SoundID.Item122, Center, 0.2f);
            }
        }

        protected override string Frame()
        {
            return Cycle(2, 14) == 0 ? "arraia_a" : "arraia_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(160, 200, 255); }
        }
    }

    /// <summary>
    /// The larva of a fallen star, curled up as a burning stone. Rolls at the player and spits meteor bits.
    /// </summary>
    public sealed class Astrolarva : Creature
    {
        public Astrolarva()
        {
            Width = 22;
            Height = 20;
            Stats(80, 24, 14, 0.5f);
        }

        protected override void Think()
        {
            var player = Target;
            FaceTarget();
            Walk(Direction * 3.2f, 0.08f, 6f);
            Rotation += Velocity.X * 0.08f;
            Fx.Light(Center, new Color(255, 120, 60), 0.6f);
            if (Age % 3 == 0) Fx.Spark(Center, new Vector2(-Velocity.X * 0.2f, -1f), new Color(255, 120, 60), 22, 2f, 0.03f);

            if (++Timer >= 160 && SeesTarget)
            {
                Timer = 0;
                for (var i = 0; i < 3; i++)
                {
                    var bit = Fire(new Vector2((player.Center.X - Center.X) / 60f + Rand(-1.5f, 1.5f), -9f), Damage * 2 / 3, "s_meteoro", new Color(255, 120, 60), 200, 10);
                    bit.Gravity = 0.25f;
                    bit.HitPlayer = (s, p) => p.AddBuff(BuffID.OnFire, 180, true);
                }

                Fx.Sound(SoundID.Item45, Center, 0.2f);
            }
        }

        protected override void OnTouch(Player player)
        {
            player.AddBuff(BuffID.OnFire, 180, true);
        }

        protected override string Frame()
        {
            return "astrolarva_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return Fx.Style(SoundID.Tink); }
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 140, 70); }
        }
    }

    /// <summary>
    /// A mourner with a cold lantern, of the graveyards and the Blood Moon. Goes through walls, and its wail weighs
    /// the legs down. Hit, it fades and comes back elsewhere.
    /// </summary>
    public sealed class Lamentador : Creature
    {
        public Lamentador()
        {
            Width = 22;
            Height = 32;
            NoGravity = true;
            TileCollide = false;
            Stats(90, 22, 8, 0.4f);
        }

        protected override void Think()
        {
            var player = Target;
            Fx.Light(Center + new Vector2(Direction * 10f, 4f), new Color(150, 230, 210), 0.6f);

            if (State == 1)
            {
                Opacity = Math.Max(0f, Opacity - 0.06f);
                CanBeHit = false;
                Contact = false;
                if (++Timer > 50)
                {
                    Center = player.Center + Kit.Polar(Rand(0f, MathHelper.TwoPi), 260f);
                    State = 2;
                    Timer = 0;
                }

                return;
            }

            if (State == 2)
            {
                Opacity = Math.Min(0.75f, Opacity + 0.04f);
                if (Opacity >= 0.75f)
                {
                    State = 0;
                    CanBeHit = true;
                    Contact = true;
                }

                return;
            }

            Opacity = 0.75f + 0.1f * (float) Math.Sin(Age / 20f);
            FlyTo(player.Center, 1.4f, 40f);
            FaceTarget();

            if (++Timer >= 200)
            {
                Timer = 0;
                var wail = Fire(Combat.Toward(Center, player.Center, 3f), Damage * 2 / 3, null, new Color(150, 230, 210), 220, 18);
                wail.TileCollide = false;
                wail.Paint = s =>
                {
                    Fx.Glow(s.Center, 20f, new Color(120, 220, 200) * 1.5f);
                    Kit.Sprite("s_lamento", s.Center, 0f, 0.8f);
                };
                wail.Ai = s => Kit.Homing(s, 0.03f, 700f);
                wail.HitPlayer = (s, p) => p.AddBuff(BuffID.Slow, 240, true);
                Fx.Sound(SoundID.Item103, Center, -0.4f);
            }
        }

        protected override void OnHurt(int damage, int direction)
        {
            if (State != 0 || !Chance(3)) return;
            State = 1;
            Timer = 0;
        }

        protected override string Frame()
        {
            return Cycle(2, 16) == 0 ? "lamentador_a" : "lamentador_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(150, 230, 210); }
        }
    }
}
