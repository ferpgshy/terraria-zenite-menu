using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    // The creatures of the surface: forest, desert, snow, jungle and the sea.

    /// <summary>
    /// A walking seed with one leaf for an eye. Hops after the player; hurt, it buries itself and comes up behind.
    /// </summary>
    public sealed class Brotolho : Creature
    {
        public Brotolho()
        {
            Width = 20;
            Height = 22;
            Stats(45, 14, 4, 0.9f);
        }

        protected override void Think()
        {
            if (State == 1)
            {
                // Under the ground: sinks, waits, and comes up behind the player.
                CanBeHit = false;
                Contact = false;
                Timer++;
                Opacity = Math.Max(0f, 1f - Timer / 15f);
                Velocity.X *= 0.8f;
                if (Timer % 4 == 0) Fx.Spark(new Vector2(Center.X + Rand(-8, 8), Position.Y + Height), new Vector2(Rand(-1, 1), -2f), new Color(110, 80, 40), 22, 2f, 0.15f, false);
                if (Timer < 70) return;

                var player = Target;
                var behind = player.Center + new Vector2(-player.direction * 70f, 0f);
                var x = (int) (behind.X / 16f);
                for (var y = (int) (behind.Y / 16f) - 3; y < (int) (behind.Y / 16f) + 8; y++)
                {
                    if (!TileSolid(x, y + 1) || TileSolid(x, y) || TileSolid(x, y - 1)) continue;
                    Position = new Vector2(x * 16f, (y + 1) * 16f - Height);
                    break;
                }

                State = 0;
                Timer = 0;
                Opacity = 1f;
                CanBeHit = true;
                Contact = true;
                Velocity = new Vector2(0f, -7f);
                Fx.Burst(Center, new Color(120, 200, 80), 14, 3.5f, 26, 2f, 0.12f);
                Fx.Sound(Fx.Style(SoundID.Grass), Center);
                return;
            }

            if (!OnGround) return;
            FaceTarget();
            Velocity.X *= 0.85f;
            if (++Timer < 40) return;

            Timer = Main.rand.Next(0, 12);
            Velocity = new Vector2(Direction * Rand(2.5f, 3.6f), -Rand(4.5f, 6.5f));
        }

        protected override void OnHurt(int damage, int direction)
        {
            if (State != 0 || A[0] > Age || Life > LifeMax * 0.75f && !Chance(3)) return;
            State = 1;
            Timer = 0;
            A[0] = Age + 360;
        }

        protected override string Frame()
        {
            return OnGround ? (Cycle(2, 30) == 0 ? "brotolho_a" : "brotolho_a2") : "brotolho_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(120, 200, 80); }
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return Fx.Style(SoundID.Grass); }
        }
    }

    /// <summary>
    /// A little lantern spirit of the night. Lit, it dashes at the player; dark, it is almost invisible and harmless.
    /// </summary>
    public sealed class Lampejo : Creature
    {
        public Lampejo()
        {
            Width = 16;
            Height = 14;
            NoGravity = true;
            TileCollide = true;
            Stats(35, 16, 2, 1.2f);
        }

        private bool Lit
        {
            get { return Age % 180 < 90; }
        }

        protected override void Think()
        {
            var lit = Lit;
            Opacity = MathHelper.Lerp(Opacity, lit ? 1f : 0.12f, 0.12f);
            Contact = lit;
            Glow = true;
            FaceTarget();

            if (lit)
            {
                Fx.Light(Center, new Color(255, 230, 120), 1.1f);
                if (Age % 180 == 30)
                {
                    Velocity = Combat.Toward(Center, Target.Center, 7.5f);
                    Fx.Sound(SoundID.Item9, Center, 0.4f);
                }

                if (Age % 3 == 0) Fx.Spark(Center, -Velocity * 0.2f, new Color(255, 220, 110), 20, 2f);
            }

            var wobble = new Vector2((float) Math.Sin(Age / 13f) * 60f, (float) Math.Cos(Age / 17f) * 40f - 40f);
            FlyTo(Target.Center + wobble, lit ? 3.2f : 1.6f, 30f);
        }

        protected override string Frame()
        {
            return Cycle(2, 5) == 0 ? "lampejo_a" : "lampejo_b";
        }

        protected override bool PaintBefore()
        {
            if (Lit) Fx.Glow(Center, 22f, new Color(255, 220, 110) * Opacity);
            return true;
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 220, 110); }
        }
    }

    /// <summary>
    /// A crow of brass and springs. Circles high above the player and drops gear bombs that burst into cogs.
    /// </summary>
    public sealed class CorvoRelogio : Creature
    {
        public CorvoRelogio()
        {
            Width = 26;
            Height = 18;
            NoGravity = true;
            Stats(60, 18, 6, 0.8f);
        }

        protected override void Think()
        {
            var player = Target;
            var angle = Age / 70f;
            var spot = player.Center + new Vector2((float) Math.Cos(angle) * 190f, -170f + (float) Math.Sin(angle * 2f) * 30f);
            FlyTo(spot, 5f, 22f);
            Direction = Velocity.X < 0 ? -1 : 1;

            if (++Timer >= 150 && Math.Abs(Center.X - player.Center.X) < 160f && SeesTarget)
            {
                Timer = 0;
                var bomb = Fire(new Vector2(Velocity.X * 0.5f, 1f), Damage, "s_engrenagem", new Color(255, 200, 120), 240, 14);
                bomb.Gravity = 0.25f;
                bomb.FaceVelocity = false;
                bomb.Spin = 0.25f;
                bomb.OnDeath = s =>
                {
                    Fx.Sound(SoundID.Item14, s.Center, 0.2f);
                    Fx.Burst(s.Center, new Color(255, 190, 90), 18, 4f, 26, 2f, 0.1f);
                    for (var i = 0; i < 5; i++)
                    {
                        var piece = new Shot
                        {
                            Center = s.Center, Velocity = Kit.Polar(-MathHelper.Pi * (0.15f + 0.175f * i), 5f), Damage = s.Damage * 2 / 3, Hostile = true,
                            Sprite = "s_dente", Gravity = 0.2f, Life = 90, Size = 8, FaceVelocity = false, Spin = 0.3f, Death = s.Death
                        };
                        Shots.Add(piece);
                    }
                };
                Fx.Sound(SoundID.Item149, Center, 0.2f);
            }
        }

        protected override string Frame()
        {
            return Cycle(2, 8) == 0 ? "corvo_a" : "corvo_b";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit4; }
        }

        protected override Terraria.Audio.LegacySoundStyle DeathSound
        {
            get { return SoundID.NPCDeath14; }
        }

        protected override Color DeathColor
        {
            get { return new Color(220, 170, 90); }
        }
    }

    /// <summary>
    /// A beetle that pushes a little sun. Lined up with the player, it charges, leaving fire behind.
    /// </summary>
    public sealed class EscaravelhoSolar : Creature
    {
        public EscaravelhoSolar()
        {
            Width = 28;
            Height = 20;
            Stats(70, 20, 8, 0.7f);
        }

        protected override void Think()
        {
            var player = Target;
            Fx.Light(Center + new Vector2(Direction * 12f, 0f), new Color(255, 170, 60), 0.8f);

            if (State == 1)
            {
                Timer++;
                Walk(Direction * 7.5f, 0.6f, 5f);
                if (Timer % 2 == 0) Fx.Spark(new Vector2(Center.X - Direction * 10f, Position.Y + Height - 2), new Vector2(-Direction * Rand(0.5f, 2f), -Rand(0.5f, 2f)), new Color(255, 140, 40), 24, 2f, 0.05f);
                if (Timer > 70 || HitWall)
                {
                    State = 2;
                    Timer = 0;
                }

                return;
            }

            if (State == 2)
            {
                Velocity.X *= 0.9f;
                if (++Timer > 60) State = 0;
                return;
            }

            FaceTarget();
            Walk(Direction * 1.6f);
            if (OnGround && Math.Abs(player.Center.Y - Center.Y) < 60f && Math.Abs(player.Center.X - Center.X) < 420f && ++Timer > 80 && SeesTarget)
            {
                State = 1;
                Timer = 0;
                Fx.Sound(SoundID.Item34, Center, 0.1f);
            }
        }

        protected override void OnTouch(Player player)
        {
            player.AddBuff(BuffID.OnFire, 180, true);
        }

        protected override string Frame()
        {
            return Math.Abs(Velocity.X) > 0.4f && Cycle(2, State == 1 ? 3 : 8) == 1 ? "escaravelho_b" : "escaravelho_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 170, 60); }
        }
    }

    /// <summary>
    /// A shimmer of heat in a woman's shape. Splits into images every few seconds; only one of them is real, and it
    /// throws waves of heat.
    /// </summary>
    public sealed class Miragem : Creature
    {
        private bool echo;

        public Miragem() : this(false)
        {
        }

        public Miragem(bool isEcho)
        {
            echo = isEcho;
            Width = 22;
            Height = 30;
            NoGravity = true;
            TileCollide = false;
            Decoy = isEcho;
            Stats(isEcho ? 1 : 55, isEcho ? 0 : 16, 4, 0.6f);
            if (isEcho) Contact = false;
        }

        protected override void Think()
        {
            var player = Target;
            Opacity = 0.65f + 0.25f * (float) Math.Sin(Age / 9f);
            FaceTarget();
            var spot = player.Center + new Vector2((float) Math.Sin(Age / 50f + A[1]) * 160f, -60f + (float) Math.Cos(Age / 37f) * 30f);
            FlyTo(spot, 2.6f, 35f);

            if (echo)
            {
                if (Age > 420) Vanish();
                return;
            }

            if (++Timer % 120 == 0 && SeesTarget)
            {
                var wave = Fire(Combat.Toward(Center, player.Center, 4.5f), Damage, null, new Color(255, 160, 80), 150, 14);
                wave.FaceVelocity = false;
                wave.Paint = Kit.Orb(new Color(255, 230, 180), new Color(255, 140, 60), 4, 16f);
                wave.Ai = s =>
                {
                    var side = new Vector2(-s.Velocity.Y, s.Velocity.X);
                    side.Normalize();
                    s.Center += side * (float) Math.Cos(s.Age / 5f) * 2.2f;
                    if (s.Age % 2 == 0) Fx.Spark(s.Center, Vector2.Zero, new Color(255, 170, 90) * 0.7f, 14, 2f);
                };
                wave.TileCollide = false;
                Fx.Sound(SoundID.Item20, Center, 0.3f);
            }

            if (Timer >= 300)
            {
                Timer = 0;
                for (var i = 0; i < 2; i++)
                {
                    var copy = new Miragem(true) { Kind = Kind, Death = Death };
                    copy.Center = Center;
                    copy.A[1] = (i + 1) * 2.1f;
                    Creatures.All.Add(copy);
                }

                // The real one moves too, so the eye loses it.
                A[1] = Rand(0f, 6f);
                Fx.Burst(Center, new Color(255, 200, 140), 20, 3f, 30);
                Fx.Sound(SoundID.Item8, Center);
            }
        }

        protected override string Frame()
        {
            return Cycle(2, 12) == 0 ? "miragem_a" : "miragem_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 200, 140); }
        }
    }

    /// <summary>
    /// A hermit crab living in a shell of ice. The shell takes most of a hit from the front; it spits ice.
    /// </summary>
    public sealed class Geadeiro : Creature
    {
        public Geadeiro()
        {
            Width = 30;
            Height = 20;
            Stats(80, 18, 10, 0.5f);
        }

        protected override void Think()
        {
            var player = Target;
            if (Timer % 120 < 100) FaceTarget();
            Walk(Direction * 1.1f, 0.08f, 5f);

            if (++Timer % 200 == 0 && Distance < 500f && SeesTarget)
            {
                for (var i = -1; i <= 1; i++)
                {
                    var v = Combat.Toward(Center, player.Center - new Vector2(0f, 40f), 6.5f);
                    v = v.RotatedBy(i * 0.22f);
                    var shard = Fire(v, Damage * 3 / 4, "s_gelo", new Color(160, 220, 255), 150, 8);
                    shard.Gravity = 0.12f;
                    shard.HitPlayer = (s, p) => p.AddBuff(BuffID.Chilled, 120, true);
                }

                Fx.Sound(SoundID.Item28, Center, 0.2f);
            }
        }

        protected override int Shield(int damage, int direction)
        {
            // A hit pushing it backwards came from where it is looking: the shell's side.
            if (direction == -Direction)
            {
                Fx.Burst(Center + new Vector2(Direction * 12f, 0f), new Color(190, 230, 255), 6, 2.5f, 18);
                return damage / 5;
            }

            return damage;
        }

        protected override string Frame()
        {
            return Math.Abs(Velocity.X) > 0.2f && Cycle(2, 10) == 1 ? "geadeiro_b" : "geadeiro_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.Item50; }
        }

        protected override Color DeathColor
        {
            get { return new Color(180, 225, 255); }
        }
    }

    /// <summary>
    /// A wandering snowflake as big as a hand. Turns as it drifts and throws six shards at once.
    /// </summary>
    public sealed class FlocoErrante : Creature
    {
        public FlocoErrante()
        {
            Width = 20;
            Height = 20;
            NoGravity = true;
            TileCollide = false;
            Glow = true;
            Stats(45, 17, 6, 1f);
        }

        protected override void Think()
        {
            var player = Target;
            Rotation += 0.04f;
            var spot = player.Center + Kit.Polar(Age / 90f, 170f);
            FlyTo(spot, 3f, 30f);
            Fx.Light(Center, new Color(170, 220, 255), 0.6f);

            if (++Timer >= 150)
            {
                Timer = 0;
                for (var i = 0; i < 6; i++)
                {
                    var shard = Fire(Kit.Polar(Rotation + MathHelper.TwoPi * i / 6f, 5f), Damage * 3 / 4, "s_gelo", new Color(170, 220, 255), 120, 8);
                    shard.TileCollide = true;
                    shard.HitPlayer = (s, p) => p.AddBuff(BuffID.Frostburn, 120, true);
                }

                Fx.Sound(SoundID.Item27, Center, 0.2f);
                Fx.Burst(Center, new Color(200, 235, 255), 12, 3f);
            }
        }

        protected override string Frame()
        {
            return "floco_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.Item27; }
        }

        protected override Color DeathColor
        {
            get { return new Color(200, 235, 255); }
        }
    }

    /// <summary>
    /// A vine that hangs from the ceiling of the jungle and throws a lasso to pull the player in.
    /// </summary>
    public sealed class CipoLaco : Creature
    {
        private Vector2 anchor;

        public CipoLaco()
        {
            Width = 16;
            Height = 24;
            NoGravity = true;
            TileCollide = false;
            Stats(65, 16, 6, 0f);
        }

        protected override void Think()
        {
            if (anchor == Vector2.Zero) anchor = new Vector2(Center.X, Position.Y - 2f);
            var player = Target;
            var length = 40f + (float) Math.Sin(Age / 40f) * 6f;
            var sway = (float) Math.Sin(Age / 25f) * 0.25f;
            Center = anchor + Kit.Polar(MathHelper.PiOver2 + sway, length) + new Vector2(0f, Height / 2f);
            Velocity = Vector2.Zero;
            Rotation = -sway;
            FaceTarget();

            if (++Timer >= 130 && Distance < 300f && SeesTarget)
            {
                Timer = 0;
                var lasso = Fire(Combat.Toward(Center, player.Center, 11f), Damage * 2 / 3, null, Color.Transparent, 34, 12);
                lasso.TileCollide = false;
                var from = this;
                lasso.Paint = s =>
                {
                    Kit.Line(from.Center, s.Center, new Color(70, 130, 40), 3f);
                    Kit.Sprite("s_laco", s.Center, s.Age / 3f, 1f, false);
                };
                lasso.HitPlayer = (s, p) =>
                {
                    // Pulled toward the vine, as far as the game's own speeds allow.
                    var pull = Combat.Toward(p.Center, from.Center, 9f);
                    p.velocity = new Vector2(pull.X, Math.Min(pull.Y, -2f));
                    Fx.Sound(SoundID.Item64, p.Center, 0.3f);
                };
                Fx.Sound(SoundID.Item1, Center);
            }
        }

        protected override bool PaintBefore()
        {
            if (anchor != Vector2.Zero) Kit.Line(anchor, Center - new Vector2(0f, Height / 2f - 2f), Fx.Lit(new Color(60, 110, 40), Center), 4f);
            return true;
        }

        protected override string Frame()
        {
            return Cycle(2, 20) == 0 ? "cipo_a" : "cipo_b";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return Fx.Style(SoundID.Grass); }
        }

        protected override Color DeathColor
        {
            get { return new Color(90, 170, 60); }
        }
    }

    /// <summary>
    /// A frog charged with storm. Leaps high and lands with a clap of thunder that runs along the ground.
    /// </summary>
    public sealed class SapoTrovao : Creature
    {
        private bool flying;

        public SapoTrovao()
        {
            Width = 26;
            Height = 18;
            Stats(75, 20, 6, 0.7f);
        }

        protected override void Think()
        {
            if (flying && OnGround)
            {
                flying = false;
                for (var side = -1; side <= 1; side += 2)
                {
                    var wave = Fire(new Vector2(side * 6f, 0f), Damage * 2 / 3, null, new Color(150, 200, 255), 40, 14);
                    wave.TileCollide = false;
                    wave.Center = new Vector2(Center.X, Position.Y + Height - 6f);
                    wave.Paint = s =>
                    {
                        for (var i = 0; i < 3; i++)
                        {
                            var top = s.Center + new Vector2(Rand(-6f, 6f), -Rand(4f, 22f));
                            Kit.Line(s.Center, top, new Color(190, 220, 255) * (s.Life / 40f), 2f);
                        }
                    };
                    wave.HitPlayer = (s, p) => p.AddBuff(BuffID.Electrified, 60, true);
                }

                Fx.Burst(new Vector2(Center.X, Position.Y + Height), new Color(180, 220, 255), 20, 4f, 22);
                Fx.Sound(SoundID.Item122, Center, 0.3f);
            }

            if (!OnGround) return;
            Velocity.X *= 0.8f;
            FaceTarget();
            if (++Timer < (Main.raining ? 60 : 90)) return;

            Timer = 0;
            flying = true;
            var dx = MathHelper.Clamp((Target.Center.X - Center.X) / 40f, -6f, 6f);
            Velocity = new Vector2(dx, -9.5f);
            Fx.Sound(SoundID.Item13, Center, 0.4f);
        }

        protected override string Frame()
        {
            return OnGround ? "sapo_a" : "sapo_b";
        }

        protected override Color DeathColor
        {
            get { return new Color(120, 210, 230); }
        }
    }

    /// <summary>
    /// A rooted flower of the jungle. Closed until the player is near, then opens and lobs poison seeds.
    /// </summary>
    public sealed class OrquideaMordaz : Creature
    {
        public OrquideaMordaz()
        {
            Width = 24;
            Height = 30;
            Stats(90, 16, 8, 0f);
        }

        protected override void Think()
        {
            Velocity.X = 0f;
            var player = Target;
            var open = Distance < 480f && !player.dead;
            State = open ? 1 : 0;
            FaceTarget();
            if (!open) return;

            if (++Timer >= 100 && SeesTarget)
            {
                Timer = 0;
                var mouth = Center - new Vector2(0f, 8f);
                var dx = player.Center.X - mouth.X;
                for (var i = 0; i < 3; i++)
                {
                    var time = 40f + i * 8f;
                    var v = new Vector2(dx / time, -5.5f - i * 0.6f);
                    var seed = Fire(v, Damage * 3 / 4, "s_semente_roxa", new Color(200, 90, 255), 200, 8);
                    seed.Center = mouth;
                    seed.Gravity = 0.18f;
                    seed.HitPlayer = (s, p) => p.AddBuff(BuffID.Poisoned, 300, true);
                }

                Fx.Sound(SoundID.Item17, Center, 0.2f);
            }
        }

        protected override string Frame()
        {
            return State == 1 ? "orquidea_b" : "orquidea_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return Fx.Style(SoundID.Grass); }
        }

        protected override Color DeathColor
        {
            get { return new Color(210, 110, 255); }
        }
    }

    /// <summary>
    /// A crab that carries a lighthouse on its shell. Its beam sweeps the beach; caught in it, the player is charged.
    /// </summary>
    public sealed class CaranguejoFarol : Creature
    {
        private float beam;

        public CaranguejoFarol()
        {
            Width = 30;
            Height = 22;
            Stats(85, 20, 10, 0.5f);
        }

        private Vector2 Lamp
        {
            get { return Center + new Vector2(0f, -16f); }
        }

        protected override void Think()
        {
            var player = Target;
            beam = (float) Math.Sin(Age / 45f) * 1.1f + (Direction < 0 ? MathHelper.Pi : 0f);
            Fx.Light(Lamp, new Color(255, 240, 170), 1.2f);
            for (var d = 40f; d < 380f; d += 60f) Fx.Light(Lamp + Kit.Polar(beam, d), new Color(255, 240, 170), 0.6f);

            if (State == 1)
            {
                Walk(Direction * 6f, 0.5f, 6f);
                if (++Timer > 60 || HitWall) State = 0;
                return;
            }

            Walk((float) Math.Sin(Age / 60f) * 1.4f, 0.1f);
            Direction = Velocity.X < 0 ? -1 : 1;

            var toPlayer = player.Center - Lamp;
            var angle = Kit.Angle(toPlayer);
            var off = Math.Abs(MathHelper.WrapAngle(angle - beam));
            if (toPlayer.Length() < 380f && off < 0.18f && SeesTarget)
            {
                FaceTarget();
                State = 1;
                Timer = 0;
                Fx.Sound(SoundID.Item25, Center, 0.2f);
            }
        }

        protected override bool PaintBefore()
        {
            // The beam: a fan of faint lines.
            for (var i = -2; i <= 2; i++)
                Kit.Line(Lamp, Lamp + Kit.Polar(beam + i * 0.05f, 360f), new Color(255, 245, 190) * (0.07f - Math.Abs(i) * 0.01f), 6f);
            return true;
        }

        protected override string Frame()
        {
            return Math.Abs(Velocity.X) > 0.3f && Cycle(2, State == 1 ? 3 : 7) == 1 ? "farol_b" : "farol_a";
        }

        protected override Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit2; }
        }

        protected override Color DeathColor
        {
            get { return new Color(255, 120, 90); }
        }
    }

    /// <summary>
    /// An octopus with an inkwell for a head. Jets through the sea and sprays ink that darkens the eyes.
    /// </summary>
    public sealed class PolvoTinteiro : Creature
    {
        public PolvoTinteiro()
        {
            Width = 24;
            Height = 24;
            Stats(80, 18, 6, 0.8f);
        }

        protected override void Think()
        {
            var player = Target;
            NoGravity = Wet;
            if (!Wet)
            {
                // Out of the water it flops back.
                if (OnGround && Chance(30)) Velocity = new Vector2(Rand(-3f, 3f), -4f);
                return;
            }

            Velocity *= 0.97f;
            FaceTarget();
            if (++Timer % 70 == 0)
            {
                var goal = player.Center;
                if (!Collision.WetCollision(player.position, player.width, player.height)) goal.Y = Math.Max(goal.Y, Center.Y);
                Velocity = Combat.Toward(Center, goal, 6.5f);
                for (var i = 0; i < 6; i++) Fx.Spark(Center, -Velocity * Rand(0.1f, 0.4f), new Color(40, 30, 60), 30, 3f, 0f, false);
            }

            if (Timer >= 210 && Distance < 400f)
            {
                Timer = 0;
                for (var i = 0; i < 5; i++)
                {
                    var ink = Fire(Combat.Toward(Center, player.Center, 3f).RotatedBy(Rand(-0.5f, 0.5f)), Damage / 2, null, Color.Transparent, 120, 16);
                    ink.Drag = 0.98f;
                    ink.Paint = s => Fx.Glow(s.Center, 18f, new Color(20, 10, 40) * 3f);
                    ink.HitPlayer = (s, p) => p.AddBuff(BuffID.Darkness, 240, true);
                }

                Fx.Sound(SoundID.Item111, Center, 0.2f);
            }
        }

        protected override string Frame()
        {
            return Velocity.Length() > 3f ? "polvo_b" : "polvo_a";
        }

        protected override Color DeathColor
        {
            get { return new Color(120, 90, 170); }
        }
    }
}
