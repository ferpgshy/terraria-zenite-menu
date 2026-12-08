using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// The thirty relics, one for each creature, and what each one does.
    /// </summary>
    public static partial class Relics
    {
        // ---------------------------------------------------------------- Helpers

        private static Vector2 Hand(Player player)
        {
            return player.RotatedRelativePoint(player.MountedCenter, true);
        }

        /// <summary>
        /// A shot of the local player's, with the weapon's damage after every bonus the game gives the player.
        /// </summary>
        private static Shot Friendly(Player player, Item item, int relic, Vector2 from, Vector2 velocity, float share = 1f)
        {
            var shot = new Shot
            {
                Center = from, Velocity = velocity, Damage = Math.Max(1, (int) (player.GetWeaponDamage(item) * share)),
                Crit = player.GetWeaponCrit(item), Knockback = player.GetWeaponKnockback(item, item.knockBack), ItemType = item.type,
                Relic = relic, Owner = player.whoAmI
            };
            return Shots.Add(shot);
        }

        private static int Count(int relic, int owner)
        {
            return Shots.All.Count(shot => !shot.Dead && shot.Relic == relic && !shot.Hostile && shot.Owner == owner);
        }

        /// <summary>
        /// Hits a creature or one of the game's enemies with a shot's numbers, for hits a shot does by itself.
        /// </summary>
        private static void Strike(Shot s, Rectangle box, Dictionary<object, int> wait, int cooldown, Func<Rectangle, bool> touches)
        {
            var player = Main.LocalPlayer;
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (!Combat.CanHit(npc) || !touches(npc.Hitbox)) continue;
                int left;
                if (wait.TryGetValue(npc, out left) && left > s.Age) continue;
                wait[npc] = s.Age + cooldown;
                Combat.HitNpc(npc, s.Damage, s.Knockback, npc.Center.X < player.Center.X ? -1 : 1, Main.rand.Next(100) < s.Crit, s.ItemType);
            }

            foreach (var creature in Creatures.All)
            {
                if (creature.Dead || !creature.CanBeHit || !touches(creature.Hitbox)) continue;
                int left;
                if (wait.TryGetValue(creature, out left) && left > s.Age) continue;
                wait[creature] = s.Age + cooldown;
                creature.TakeHit(s.Damage, s.Knockback, creature.Center.X < player.Center.X ? -1 : 1, Main.rand.Next(100) < s.Crit);
            }
        }

        private static int Every(int ticks)
        {
            return (int) (Main.GameUpdateCount % (uint) ticks);
        }

        private const int RareBlue = 1, RareGreen = 2, RareOrange = 3, RareLightRed = 4;

        // Timers of the worn relics, for the local player.
        private static int flashWait, heartWait, cocoonWait, cocoonLeft, emberWait, mirrorImmune;
        private static float fallFrom;
        private static bool falling;
        private static int glyph;
        private static int lyreHeal;

        private static void Register()
        {
            list.Clear();
            byId.Clear();

            // 1 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 1, Name = "Cajado Brotante", Sprite = "r_cajado", Type = RelicType.Staff, Class = DamageKind.Magic, From = "Brotolho",
                Damage = 14, UseTime = 30, Mana = 7, Knockback = 3f, Rare = RareBlue, Value = 20000, UseSound = SoundID.Item8,
                Tip = new[] { "Lança uma semente que brota num espinheiro onde cair.", "O espinheiro fere quem passar por ele. Até três de uma vez." },
                Use = (player, item, aim) =>
                {
                    var seed = Friendly(player, item, 1, Hand(player), Combat.Toward(Hand(player), aim, 9f));
                    seed.Sprite = "s_semente";
                    seed.Gravity = 0.18f;
                    seed.Size = 8;
                    seed.Life = 120;
                    seed.OnDeath = s =>
                    {
                        if (Count(101, s.Owner) >= 3) Shots.All.First(o => !o.Dead && o.Relic == 101 && o.Owner == s.Owner).Kill();
                        var bush = new Shot
                        {
                            Center = s.Center + new Vector2(0f, -6f), Velocity = Vector2.Zero, Damage = Math.Max(1, s.Damage * 3 / 4), Crit = s.Crit,
                            Knockback = 1f, ItemType = s.ItemType, Life = 240, Pierce = -1, Cooldown = 25, Size = 36, TileCollide = false,
                            FaceVelocity = false, Relic = 101
                        };
                        bush.Paint = b =>
                        {
                            var grow = Math.Min(1f, b.Age / 12f) * Math.Min(1f, b.Life / 20f);
                            Sprites.World("s_espinheiro", b.Center + new Vector2(0f, 18f * (1f - grow)), 0f, false, grow, false, 1f);
                        };
                        Shots.Add(bush);
                        Fx.Burst(s.Center, new Color(110, 200, 70), 12, 3f, 22, 2f, 0.1f);
                        Fx.Sound(Fx.Style(SoundID.Grass), s.Center);
                    };
                }
            });

            // 2 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 2, Name = "Lanterna Piscante", Sprite = "r_lanterna", Type = RelicType.Accessory, From = "Lampejo",
                Defense = 1, Rare = RareBlue, Value = 20000,
                Tip = new[] { "Ilumina em volta de você.", "A cada 4 segundos pisca: inimigos perto ficam confusos e criaturas, tontas." },
                Equip = player =>
                {
                    Fx.Light(player.Center, new Color(255, 230, 140), 1f);
                    if (++flashWait < 240) return;
                    flashWait = 0;
                    Echoes.Send(Echoes.Flash, player.Center, player.Center);
                    Fx.Burst(player.Center, new Color(255, 235, 150), 30, 6f, 24);
                    Fx.Sound(SoundID.Item9, player.Center, 0.5f);
                    for (var i = 0; i < Main.maxNPCs; i++)
                        if (Combat.CanHit(Main.npc[i]) && !Main.npc[i].boss && Vector2.Distance(Main.npc[i].Center, player.Center) < 280f)
                            Kit.Debuff(Main.npc[i], BuffID.Confused, 90);
                    foreach (var creature in Creatures.All)
                        if (Vector2.Distance(creature.Center, player.Center) < 280f) creature.Stunned = Math.Max(creature.Stunned, 60);
                }
            });

            // 3 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 3, Name = "Engrenagem Bumerangue", Sprite = "r_engrenagem", Type = RelicType.Thrown, Class = DamageKind.Melee, From = "Corvo-Relógio",
                Damage = 17, UseTime = 22, Knockback = 4f, Rare = RareBlue, Value = 25000, UseSound = SoundID.Item1,
                Tip = new[] { "Atira uma engrenagem que ricocheteia entre até três alvos", "e volta para a sua mão." },
                Use = (player, item, aim) =>
                {
                    if (Count(3, player.whoAmI) > 0) return;
                    var gear = Friendly(player, item, 3, Hand(player), Combat.Toward(Hand(player), aim, 13f));
                    gear.Sprite = "s_engrenagem";
                    gear.FaceVelocity = false;
                    gear.Spin = 0.35f;
                    gear.Size = 16;
                    gear.Pierce = -1;
                    gear.Life = 300;
                    gear.TileCollide = false;
                    gear.Cooldown = 30;
                    gear.OnHit = (s, at) =>
                    {
                        s.A[0]++;
                        Fx.Sound(SoundID.Item52, at, 0.3f);
                        var next = Combat.NearestTarget(at + s.Velocity * 6f, 380f, true);
                        if (s.A[0] < 3 && next.HasValue && Vector2.Distance(next.Value, at) > 20f) s.Velocity = Combat.Toward(at, next.Value, 13f);
                        else s.A[1] = 1;
                    };
                    gear.Ai = s =>
                    {
                        var owner = Main.player[s.Owner];
                        if (s.Age > 40) s.A[1] = 1;
                        if (s.A[1] == 1)
                        {
                            s.Velocity = Combat.Toward(s.Center, owner.Center, 15f);
                            if (Vector2.Distance(s.Center, owner.Center) < 24f) s.Kill();
                        }
                        else if (Collision.SolidCollision(s.Center - new Vector2(6f), 12, 12)) s.A[1] = 1;
                    };
                }
            });

            // 4 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 4, Name = "Rolo Solar", Sprite = "r_rolo", Type = RelicType.Thrown, Class = DamageKind.Melee, From = "Escaravelho Solar",
                Damage = 20, UseTime = 30, Knockback = 5f, Rare = RareGreen, Value = 30000, UseSound = SoundID.Item1,
                Tip = new[] { "Joga um pequeno sol que quica e rola pelo chão,", "queimando o que tocar e deixando faíscas." },
                Use = (player, item, aim) =>
                {
                    var sun = Friendly(player, item, 4, Hand(player), Combat.Toward(Hand(player), aim, 9f));
                    sun.Sprite = "s_sol";
                    sun.FaceVelocity = false;
                    sun.Gravity = 0.3f;
                    sun.Bounces = 40;
                    sun.Pierce = 6;
                    sun.Size = 16;
                    sun.Life = 200;
                    sun.Cooldown = 20;
                    sun.Light = new Color(255, 170, 60);
                    sun.Trail = new Color(255, 140, 40);
                    sun.Ai = s => s.Spin = s.Velocity.X * 0.06f;
                    sun.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.OnFire, 240);
                }
            });

            // 5 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 5, Name = "Espelho de Miragem", Sprite = "r_espelho", Type = RelicType.Accessory, From = "Miragem",
                Defense = 2, Rare = RareGreen, Value = 30000,
                Tip = new[] { "8% de chance de um golpe acertar só a sua imagem.", "Depois de ferido, fica invencível um pouco mais." },
                Equip = player =>
                {
                    if (mirrorImmune > 0 && player.immune)
                    {
                        player.immuneTime += mirrorImmune;
                        mirrorImmune = 0;
                    }
                }
            });

            // 6 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 6, Name = "Concha Gélida", Sprite = "r_concha", Type = RelicType.Accessory, From = "Geadeiro",
                Defense = 4, Rare = RareGreen, Value = 30000,
                Tip = new[] { "Golpes que vêm da frente tiram 25% menos.", "Imunidade a calafrio e congelamento." },
                Equip = player =>
                {
                    player.buffImmune[BuffID.Chilled] = true;
                    player.buffImmune[BuffID.Frozen] = true;
                }
            });

            // 7 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 7, Name = "Floco Hexagonal", Sprite = "r_floco", Type = RelicType.Staff, Class = DamageKind.Magic, From = "Floco Errante",
                Damage = 15, UseTime = 32, Mana = 9, Knockback = 2f, Rare = RareGreen, Value = 30000, UseSound = SoundID.Item28,
                Tip = new[] { "Seis lascas de gelo surgem em volta do cursor", "e se fecham no centro. Queimadura de gelo." },
                Use = (player, item, aim) =>
                {
                    var spin = Fx.Next(0f, 1f);
                    for (var i = 0; i < 6; i++)
                    {
                        var spot = aim + Kit.Polar(spin + MathHelper.TwoPi * i / 6f, 90f);
                        var shard = Friendly(player, item, 7, spot, Vector2.Zero);
                        shard.Sprite = "s_gelo";
                        shard.TileCollide = false;
                        shard.Life = 60;
                        shard.Pierce = 2;
                        shard.Size = 10;
                        shard.FaceVelocity = false;
                        shard.Rotation = Kit.Angle(aim - spot);
                        var center = aim;
                        shard.Ai = s =>
                        {
                            if (s.Age == 1) Fx.Burst(s.Center, new Color(190, 235, 255), 5, 1.5f, 14);
                            if (s.Age == 15) s.Velocity = Combat.Toward(s.Center, center, 8f);
                            if (s.Age > 15) s.FaceVelocity = true;
                        };
                        shard.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.Frostburn, 180);
                    }
                }
            });

            // 8 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 8, Name = "Laço de Cipó", Sprite = "r_laco", Type = RelicType.Thrown, Class = DamageKind.Melee, From = "Cipó-Laço",
                Damage = 13, UseTime = 26, Knockback = 8f, Rare = RareGreen, Value = 30000, UseSound = SoundID.Item1,
                Tip = new[] { "Laça o primeiro inimigo e o puxa até você.", "Criaturas sem raiz voam direto para a sua mão." },
                Use = (player, item, aim) =>
                {
                    var lasso = Friendly(player, item, 8, Hand(player), Combat.Toward(Hand(player), aim, 15f));
                    lasso.Life = 26;
                    lasso.Size = 14;
                    lasso.Pull = true;
                    lasso.TileCollide = true;
                    lasso.Paint = s =>
                    {
                        Kit.Line(Hand(Main.player[s.Owner]), s.Center, new Color(70, 140, 50), 3f);
                        Kit.Sprite("s_laco", s.Center, s.Age / 3f, 1f, false);
                    };
                    lasso.HitCreature = (s, c) => c.Velocity = Combat.Toward(c.Center, Main.LocalPlayer.Center, 9f * Math.Max(0.2f, c.KnockbackTaken));
                }
            });

            // 9 ---------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 9, Name = "Botas do Trovão", Sprite = "r_botas", Type = RelicType.Accessory, From = "Sapo-Trovão",
                Defense = 2, Rare = RareGreen, Value = 35000,
                Tip = new[] { "Pulo mais alto.", "Cair de mais de 6 blocos solta um trovão que fere quem estiver perto." },
                Equip = player =>
                {
                    player.jumpSpeedBoost += 1.6f;
                    if (player.velocity.Y > 0.5f && !falling)
                    {
                        falling = true;
                        fallFrom = player.position.Y;
                    }
                    else if (player.velocity.Y < -0.5f) falling = false;

                    if (!falling || player.velocity.Y != 0f) return;
                    falling = false;
                    if (player.position.Y - fallFrom < 6 * 16) return;

                    var feet = new Vector2(player.Center.X, player.position.Y + player.height);
                    Echoes.Send(Echoes.Thunder, feet, feet);
                    var wave = Kit.Wave(feet, 22 + (Main.hardMode ? 30 : 0), false, 10, 200, 24, new Color(170, 220, 255), "");
                    wave.Crit = 4;
                    wave.Knockback = 6f;
                    wave.ItemType = ItemID.Shackle;
                    Fx.Burst(feet, new Color(190, 225, 255), 30, 6f, 24);
                    Fx.Sound(SoundID.Item122, feet, 0.4f);
                }
            });

            // 10 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 10, Name = "Arco de Orquídea", Sprite = "r_arco", Type = RelicType.Bow, Class = DamageKind.Ranged, From = "Orquídea Mordaz",
                Damage = 16, UseTime = 24, Knockback = 2f, Rare = RareGreen, Value = 35000, UseSound = SoundID.Item5,
                Tip = new[] { "Não precisa de flechas: atira pétalas.", "Cada pétala estoura em quatro e envenena." },
                Use = (player, item, aim) =>
                {
                    var petal = Friendly(player, item, 10, Hand(player), Combat.Toward(Hand(player), aim, 11f));
                    petal.Sprite = "s_petala";
                    petal.Gravity = 0.06f;
                    petal.Size = 10;
                    petal.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.Poisoned, 300);
                    petal.OnDeath = s =>
                    {
                        for (var i = 0; i < 4; i++)
                        {
                            var bit = new Shot
                            {
                                Center = s.Center, Velocity = Kit.Polar(MathHelper.PiOver2 * i + 0.4f, 4f), Damage = Math.Max(1, s.Damage / 3),
                                Crit = s.Crit, ItemType = s.ItemType, Sprite = "s_petala", Life = 30, Size = 8, Scale = 0.7f
                            };
                            bit.HitNpc = (b, npc) => Kit.Debuff(npc, BuffID.Poisoned, 180);
                            Shots.Add(bit);
                        }

                        Fx.Burst(s.Center, new Color(220, 120, 255), 8, 2.5f, 18);
                    };
                }
            });

            // 11 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 11, Name = "Farol de Bolso", Sprite = "r_farol", Type = RelicType.Gadget, From = "Caranguejo-Farol",
                UseTime = 30, Rare = RareGreen, Value = 30000, UseSound = SoundID.Item25,
                Tip = new[] { "Segurando: um facho de luz segue o cursor", "e faz brilhar minérios, joias e tesouros no caminho." },
                Held = player =>
                {
                    var from = Hand(player);
                    var angle = Kit.Angle(Main.MouseWorld - from);
                    for (var d = 32f; d < 520f; d += 48f)
                        Fx.Light(from + Kit.Polar(angle, d), new Color(255, 245, 200), 1.1f - d / 700f);
                    if (Every(8) != 0) return;
                    for (var tries = 0; tries < 40; tries++)
                    {
                        var at = from + Kit.Polar(angle + Fx.Next(-0.25f, 0.25f), Fx.Next(30f, 520f));
                        int x = (int) (at.X / 16f), y = (int) (at.Y / 16f);
                        if (!WorldGen.InWorld(x, y, 2) || Main.tile[x, y] == null || !Main.tile[x, y].active()) continue;
                        if (!Main.tileSpelunker[Main.tile[x, y].type]) continue;
                        Fx.Spark(new Vector2(x * 16 + 8, y * 16 + 8), new Vector2(0f, -0.3f), new Color(255, 225, 120), 30, 2f);
                    }
                },
                Use = (player, item, aim) => Fx.Burst(Hand(player) + Kit.Polar(Kit.Angle(aim - Hand(player)), 30f), new Color(255, 245, 200), 10, 3f)
            });

            // 12 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 12, Name = "Pena de Tinta", Sprite = "r_pena", Type = RelicType.Staff, Class = DamageKind.Magic, From = "Polvo Tinteiro",
                Damage = 12, UseTime = 10, Mana = 3, Knockback = 0.5f, AutoReuse = true, Rare = RareGreen, Value = 35000,
                UseSound = SoundID.Item111,
                Tip = new[] { "Escreve borrões de tinta onde está o cursor.", "Segure para desenhar uma linha que fere quem passar." },
                Use = (player, item, aim) =>
                {
                    var blot = Friendly(player, item, 12, aim, Vector2.Zero);
                    blot.TileCollide = false;
                    blot.Life = 80;
                    blot.Pierce = -1;
                    blot.Cooldown = 30;
                    blot.Size = 18;
                    blot.FaceVelocity = false;
                    var seed = Fx.Next(0f, 6f);
                    blot.Paint = s =>
                    {
                        var fade = Math.Min(1f, s.Life / 20f);
                        Sprites.World("s_tinta", s.Center, seed, false, fade, true);
                    };
                }
            });

            // 13 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 13, Name = "Broca Toupeira", Sprite = "r_broca", Type = RelicType.Pickaxe, Class = DamageKind.Melee, From = "Toupeira-Broca",
                Damage = 9, UseTime = 14, Pick = 70, Knockback = 2f, AutoReuse = true, TileBoost = 1, Rare = RareGreen, Value = 40000,
                UseSound = SoundID.Item23,
                Tip = new[] { "Força de picareta: 70%.", "Ao quebrar um bloco, cava mais dois do mesmo material para a frente." }
            });

            // 14 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 14, Name = "Saco de Esporos", Sprite = "r_esporos", Type = RelicType.Accessory, From = "Esporângio",
                Defense = 1, Rare = RareGreen, Value = 30000,
                Tip = new[] { "Ao ser ferido, solta uma nuvem de esporos", "que envenena quem estiver perto." }
            });

            // 15 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 15, Name = "Picareta Geódica", Sprite = "r_picareta", Type = RelicType.Pickaxe, Class = DamageKind.Melee, From = "Geodo Vivo",
                Damage = 8, UseTime = 16, Pick = 60, Knockback = 2f, AutoReuse = true, Rare = RareGreen, Value = 40000,
                UseSound = SoundID.Item1,
                Tip = new[] { "Força de picareta: 60%.", "Pedras quebradas às vezes guardam uma joia." }
            });

            // 16 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 16, Name = "Sino do Eco", Sprite = "r_sino", Type = RelicType.Gadget, From = "Eco Sombrio",
                UseTime = 45, Rare = RareOrange, Value = 40000, UseSound = SoundID.Item35,
                Tip = new[] { "Toque para mandar um eco: por 6 segundos,", "inimigos e baús em volta aparecem através das paredes." },
                Use = (player, item, aim) =>
                {
                    if (!Echoes.Replaying) Echo.Ring(player);
                    var ring = new Shot
                    {
                        Center = player.Center, Velocity = Vector2.Zero, Life = 40, Size = 10, TileCollide = false, FaceVelocity = false,
                        VisualOnly = true, Paint = Kit.Ring(new Color(170, 150, 255))
                    };
                    ring.Ai = s =>
                    {
                        s.Size = 10 + s.Age * 24;
                        s.Center = Main.player[s.Owner].Center;
                    };
                    Shots.Add(ring);
                }
            });

            // 17 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 17, Name = "Fuso de Vidro", Sprite = "r_fuso", Type = RelicType.Staff, Class = DamageKind.Magic, From = "Tecelã de Vidro",
                Damage = 20, UseTime = 24, Mana = 7, Knockback = 1f, Rare = RareOrange, Value = 45000, UseSound = SoundID.Item7,
                Tip = new[] { "Agulhas de vidro presas nas paredes", "se ligam por fios que cortam quem atravessar." },
                Use = (player, item, aim) =>
                {
                    var needle = Friendly(player, item, 17, Hand(player), Combat.Toward(Hand(player), aim, 14f));
                    needle.Sprite = "s_agulha";
                    needle.Size = 8;
                    needle.Life = 60;
                    needle.HitNpc = (s, npc) => s.A[0] = 1;
                    needle.HitCreature = (s, c) => s.A[0] = 1;
                    needle.OnDeath = s =>
                    {
                        if (s.A[0] == 1 || s.Life <= 0) return;
                        Glass.Anchor(s);
                    };
                }
            });

            // 18 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 18, Name = "Âncora do Vazio", Sprite = "r_ancora", Type = RelicType.Staff, Class = DamageKind.Magic, From = "Vazio Rastejante",
                Damage = 24, UseTime = 40, Mana = 14, Knockback = 3f, Rare = RareOrange, Value = 50000, UseSound = SoundID.Item113,
                Tip = new[] { "Abre um vazio no cursor que puxa os inimigos", "por dois segundos e então implode." },
                Use = (player, item, aim) =>
                {
                    var hole = Friendly(player, item, 18, Hand(player), Combat.Toward(Hand(player), aim, 7f));
                    hole.TileCollide = false;
                    hole.Life = 160;
                    hole.Pierce = -1;
                    hole.Damage = 0;
                    hole.Size = 20;
                    hole.FaceVelocity = false;
                    var target = aim;
                    var damage = Math.Max(1, player.GetWeaponDamage(item));
                    var waits = new Dictionary<object, int>();
                    hole.Paint = s =>
                    {
                        var r = 22f + (float) Math.Sin(s.Age / 4f) * 3f;
                        Fx.Glow(s.Center, r * 2f, new Color(120, 60, 200));
                        Sprites.World("s_vazio", s.Center, s.Age / 8f, false, 1f, true);
                    };
                    hole.Ai = s =>
                    {
                        if (Vector2.Distance(s.Center, target) < 10f || s.Age > 30) s.Velocity *= 0.8f;
                        if (s.Age % 2 == 0)
                        {
                            var at = s.Center + Kit.Polar(Fx.Next(0f, 6.28f), 90f);
                            Fx.Spark(at, Combat.Toward(at, s.Center, 3f), new Color(160, 100, 255), 28, 2f);
                        }

                        // Another player's void is only a picture here: that player's game does the pulling and the hits.
                        if (s.VisualOnly)
                        {
                            if (s.Life == 1) Fx.Burst(s.Center, new Color(170, 110, 255), 40, 7f, 30);
                            return;
                        }

                        foreach (var c in Creatures.All)
                            if (!c.Dead && Vector2.Distance(c.Center, s.Center) < 240f)
                                c.Velocity = Vector2.Lerp(c.Velocity, Combat.Toward(c.Center, s.Center, 5f * Math.Max(0.3f, c.KnockbackTaken)), 0.15f);

                        // The game's enemies come along through the game's own knockback, as small hits.
                        if (s.Age % 20 == 0)
                            for (var i = 0; i < Main.maxNPCs; i++)
                            {
                                var npc = Main.npc[i];
                                if (!Combat.CanHit(npc) || npc.boss || Vector2.Distance(npc.Center, s.Center) > 240f) continue;
                                Combat.HitNpc(npc, 1, 4f, npc.Center.X < s.Center.X ? 1 : -1, false, s.ItemType);
                            }

                        if (s.Life == 1)
                        {
                            s.Damage = damage;
                            Strike(s, s.Hitbox, waits, 999, box => Vector2.Distance(box.Center.ToVector2(), s.Center) < 160f);
                            Fx.Burst(s.Center, new Color(170, 110, 255), 40, 7f, 30);
                            Fx.Sound(SoundID.Item14, s.Center, -0.3f);
                        }
                    };
                }
            });

            // 19 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 19, Name = "Casulo Eclipsado", Sprite = "r_casulo", Type = RelicType.Accessory, From = "Larva Eclipsada",
                Defense = 3, Rare = RareOrange, Value = 45000,
                Tip = new[] { "Com menos de 25% de vida, você se fecha num casulo:", "3 segundos invencível e se curando. Uma vez por minuto." },
                Equip = player =>
                {
                    if (cocoonWait > 0) cocoonWait--;
                    if (cocoonLeft > 0 || cocoonWait > 0 || player.statLife >= player.statLifeMax2 / 4 || player.dead) return;
                    cocoonLeft = 180;
                    Echoes.StartCocoon(player.whoAmI);
                    Echoes.Send(Echoes.Cocoon, player.Center, player.Center);
                    cocoonWait = 3600;
                    Fx.Sound(SoundID.Item97, player.Center, -0.3f);
                }
            });

            // 20 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 20, Name = "Coração Andarilho", Sprite = "r_coracao", Type = RelicType.Accessory, From = "Coração Errante",
                Defense = 2, Rare = RareOrange, Value = 45000,
                Tip = new[] { "A cada 6 segundos, uma batida: cura 6 de vida", "e fere os inimigos encostados em você." },
                Equip = player =>
                {
                    if (++heartWait < 360) return;
                    heartWait = 0;
                    Echoes.Send(Echoes.Heartbeat, player.Center, player.Center);
                    if (player.statLife < player.statLifeMax2)
                    {
                        player.statLife = Math.Min(player.statLifeMax2, player.statLife + 6);
                        player.HealEffect(6, true);
                    }

                    var wave = Kit.Wave(player.Center, 15 + (Main.hardMode ? 20 : 0), false, 10, 150, 20, new Color(255, 90, 110), "");
                    wave.ItemType = ItemID.Shackle;
                    Fx.Sound(SoundID.Item4, player.Center, -0.6f);
                }
            });

            // 21 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 21, Name = "Lira Sanguínea", Sprite = "r_lira", Type = RelicType.Book, Class = DamageKind.Magic, From = "Sanguessuga Cantora",
                Damage = 18, UseTime = 20, Mana = 5, Knockback = 1f, AutoReuse = true, Rare = RareOrange, Value = 45000,
                UseSound = SoundID.Item26,
                Tip = new[] { "Toca notas que ondulam até o inimigo.", "Cada nota que acerta devolve 1 de vida." },
                Use = (player, item, aim) =>
                {
                    var note = Friendly(player, item, 21, Hand(player), Combat.Toward(Hand(player), aim, 8f));
                    note.Sprite = Main.rand.Next(2) == 0 ? "s_nota" : "s_nota2";
                    note.FaceVelocity = false;
                    note.Life = 90;
                    note.Size = 10;
                    var phase = Fx.Next(0f, 6f);
                    note.Ai = s =>
                    {
                        var side = new Vector2(-s.Velocity.Y, s.Velocity.X);
                        if (side != Vector2.Zero) side.Normalize();
                        s.Center += side * (float) Math.Sin(s.Age / 5f + phase) * 2f;
                        if (s.Age > 10) Kit.Homing(s, 0.05f, 400f);
                    };
                    note.OnHit = (s, at) =>
                    {
                        var p = Main.LocalPlayer;
                        if (Main.GameUpdateCount < lyreHeal || p.statLife >= p.statLifeMax2) return;
                        lyreHeal = (int) Main.GameUpdateCount + 15;
                        p.statLife += 1;
                        p.HealEffect(1, true);
                    };
                }
            });

            // 22 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 22, Name = "Lâmina Prismática", Sprite = "r_lamina", Type = RelicType.Sword, Class = DamageKind.Melee, From = "Prisma Andante",
                Damage = 36, UseTime = 22, Knockback = 5f, Scale = 1.1f, AutoReuse = true, Rare = RareLightRed, Value = 100000,
                UseSound = SoundID.Item1,
                Tip = new[] { "Cada golpe solta três lascas de luz", "vermelha, verde e azul na direção do cursor." },
                Use = (player, item, aim) =>
                {
                    var colors = new[] { new Color(255, 90, 110), new Color(110, 255, 140), new Color(110, 160, 255) };
                    for (var i = 0; i < 3; i++)
                    {
                        var color = colors[i];
                        var ray = Friendly(player, item, 22, player.Center, Combat.Toward(player.Center, aim, 11f).RotatedBy((i - 1) * 0.15f), 0.45f);
                        ray.Size = 10;
                        ray.Life = 50;
                        ray.Light = color;
                        ray.Paint = s =>
                        {
                            Kit.Line(s.Center - s.Velocity * 2f, s.Center, color, 3f);
                            Fx.Glow(s.Center, 10f, color);
                        };
                    }
                }
            });

            // 23 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 23, Name = "Varinha de Bolhas", Sprite = "r_varinha", Type = RelicType.Staff, Class = DamageKind.Magic, From = "Bolha Sonhadora",
                Damage = 26, UseTime = 26, Mana = 8, Knockback = 1f, Rare = RareLightRed, Value = 90000, UseSound = SoundID.Item85,
                Tip = new[] { "Sopra uma bolha de sonho lenta.", "Quem ela prende fica tonto e confuso até ela estourar." },
                Use = (player, item, aim) =>
                {
                    var bubble = Friendly(player, item, 23, Hand(player), Combat.Toward(Hand(player), aim, 4.5f));
                    bubble.Sprite = "s_bolha";
                    bubble.FaceVelocity = false;
                    bubble.Size = 22;
                    bubble.Life = 150;
                    bubble.Ai = s => s.Center += new Vector2(0f, (float) Math.Sin(s.Age / 8f) * 0.6f);
                    bubble.HitCreature = (s, c) => c.Stunned = Math.Max(c.Stunned, 90);
                    bubble.HitNpc = (s, npc) =>
                    {
                        Kit.Debuff(npc, BuffID.Confused, 150);
                        Kit.Debuff(npc, BuffID.Wet, 300);
                    };
                    bubble.OnDeath = s =>
                    {
                        Fx.Burst(s.Center, new Color(255, 200, 250), 16, 3f, 24);
                        Fx.Sound(SoundID.Item54, s.Center, 0.2f);
                    };
                }
            });

            // 24 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 24, Name = "Grimório Errante", Sprite = "r_grimorio", Type = RelicType.Book, Class = DamageKind.Magic, From = "Grimório Voador",
                Damage = 28, UseTime = 24, Mana = 9, Knockback = 3f, AutoReuse = true, Rare = RareLightRed, Value = 100000,
                UseSound = SoundID.Item8,
                Tip = new[] { "Cada uso lança a próxima runa: fogo (três chamas),", "gelo (estilhaça em quatro) e arcana (persegue)." },
                Use = (player, item, aim) =>
                {
                    var hand = Hand(player);
                    var spell = Echoes.Replaying ? (int) Echoes.ReplayVariant % 3 : glyph++ % 3;
                    Echoes.LastVariant = spell;
                    if (spell == 0)
                    {
                        for (var i = -1; i <= 1; i++)
                        {
                            var bolt = Friendly(player, item, 24, hand, Combat.Toward(hand, aim, 10f).RotatedBy(i * 0.12f), 0.5f);
                            bolt.Sprite = "s_runa_fogo";
                            bolt.Light = new Color(255, 140, 60);
                            bolt.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.OnFire, 240);
                        }
                    }
                    else if (spell == 1)
                    {
                        var shard = Friendly(player, item, 24, hand, Combat.Toward(hand, aim, 8f));
                        shard.Sprite = "s_runa_gelo";
                        shard.Size = 14;
                        shard.Light = new Color(150, 220, 255);
                        shard.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.Frostburn, 240);
                        shard.OnDeath = s =>
                        {
                            for (var i = 0; i < 4; i++)
                                Shots.Add(new Shot
                                {
                                    Center = s.Center, Velocity = Kit.Polar(MathHelper.PiOver4 + MathHelper.PiOver2 * i, 6f), Damage = Math.Max(1, s.Damage / 3),
                                    Crit = s.Crit, ItemType = s.ItemType, Sprite = "s_gelo", Life = 40, Size = 8
                                });
                            Fx.Burst(s.Center, new Color(190, 235, 255), 12, 3f);
                        };
                    }
                    else
                    {
                        var orb = Friendly(player, item, 24, hand, Combat.Toward(hand, aim, 7f), 1.2f);
                        orb.Sprite = "s_runa_arcana";
                        orb.FaceVelocity = false;
                        orb.Spin = 0.12f;
                        orb.Pierce = 2;
                        orb.Size = 14;
                        orb.Life = 150;
                        orb.Light = new Color(210, 120, 255);
                        orb.Ai = s => Kit.Homing(s, 0.08f, 500f);
                    }
                }
            });

            // 25 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 25, Name = "Castiçal das Almas", Sprite = "r_castical", Type = RelicType.Staff, Class = DamageKind.Summon, From = "Castiçal Assombrado",
                Damage = 22, UseTime = 36, Mana = 10, Knockback = 2f, Rare = RareLightRed, Value = 100000, UseSound = SoundID.Item44,
                Tip = new[] { "Acende uma chama-alma que gira em volta de você", "e se lança nos inimigos. Até três, por um minuto." },
                Use = (player, item, aim) =>
                {
                    var flames = Shots.All.Where(s => !s.Dead && s.Relic == 25 && s.Owner == player.whoAmI).ToList();
                    if (flames.Count >= 3)
                    {
                        foreach (var old in flames) old.Life = 3600;
                        return;
                    }

                    var flame = Friendly(player, item, 25, player.Center, Vector2.Zero);
                    flame.TileCollide = false;
                    flame.Life = 3600;
                    flame.Pierce = -1;
                    flame.Cooldown = 30;
                    flame.Size = 14;
                    flame.FaceVelocity = false;
                    flame.Paint = s =>
                    {
                        Fx.Glow(s.Center, 14f, new Color(80, 200, 255));
                        Kit.Sprite("s_chama", s.Center, 0f, 1f, true, 1f + (float) Math.Sin(s.Age / 4f) * 0.1f);
                    };
                    flame.Ai = s =>
                    {
                        var owner = Main.player[s.Owner];
                        var mine = Shots.All.Where(o => !o.Dead && o.Relic == 25 && o.Owner == s.Owner).ToList();
                        var index = Math.Max(0, mine.IndexOf(s));
                        Fx.Light(s.Center, new Color(120, 220, 255), 0.6f);
                        if (s.A[0] > 0)
                        {
                            // Dashing at a target, then back.
                            s.A[0]--;
                            if (s.A[0] <= 0) s.Velocity = Vector2.Zero;
                            return;
                        }

                        var spot = owner.Center + Kit.Polar(Main.GameUpdateCount / 30f + MathHelper.TwoPi * index / Math.Max(1, mine.Count), 50f);
                        s.Velocity = Vector2.Lerp(s.Velocity, (spot - s.Center) * 0.2f, 0.3f);
                        if ((s.Age + index * 20) % 60 != 0) return;
                        var target = Combat.NearestTarget(s.Center, 420f, true);
                        if (!target.HasValue) return;
                        s.Velocity = Combat.Toward(s.Center, target.Value, 14f);
                        s.A[0] = 22;
                        Fx.Sound(SoundID.Item20, s.Center, 0.5f);
                    };
                }
            });

            // 26 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 26, Name = "Elmo de Brasa", Sprite = "r_elmo", Type = RelicType.Head, From = "Salamandra de Brasa",
                Defense = 7, Rare = RareOrange, Value = 60000,
                Tip = new[] { "6% de chance de crítico a mais.", "Imune a queimaduras.", SetLine },
                Equip = player =>
                {
                    player.meleeCrit += 6;
                    player.rangedCrit += 6;
                    player.magicCrit += 6;
                    player.buffImmune[BuffID.OnFire] = true;
                }
            });

            // 27 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 27, Name = "Couraça de Escória", Sprite = "r_couraca", Type = RelicType.Body, From = "Golem de Escória",
                Defense = 9, Rare = RareOrange, Value = 60000,
                Tip = new[] { "+20 de vida máxima.", "Recebe 6% menos de dano.", SetLine },
                Equip = player =>
                {
                    player.statLifeMax2 += 20;
                    player.endurance += 0.06f;
                }
            });

            // 28 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 28, Name = "Capa da Arraia", Sprite = "r_capa", Type = RelicType.Accessory, From = "Arraia Celeste",
                Defense = 1, Rare = RareOrange, Value = 50000,
                Tip = new[] { "Segure Pular enquanto cai para planar:", "cai devagar, corre mais e não leva dano de queda." },
                Equip = player =>
                {
                    if (!player.controlJump || player.velocity.Y <= 0f || player.wingTime > 0f && player.wings > 0 || player.mount.Active) return;
                    player.velocity.Y = Math.Min(player.velocity.Y, 1.6f);
                    player.moveSpeed += 0.3f;
                    player.fallStart = (int) (player.position.Y / 16f);
                    if (Every(3) == 0)
                        Fx.Spark(player.Center + new Vector2(-player.direction * 14f, 4f), new Vector2(-player.direction, 0.5f), new Color(170, 210, 255), 18, 2f);
                }
            });

            // 29 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 29, Name = "Grevas Meteóricas", Sprite = "r_grevas", Type = RelicType.Legs, From = "Astrolarva",
                Defense = 6, Rare = RareOrange, Value = 60000,
                Tip = new[] { "12% mais velocidade.", "Sem dano de queda.", SetLine },
                Equip = player =>
                {
                    player.moveSpeed += 0.12f;
                    player.noFallDmg = true;
                }
            });

            // 30 --------------------------------------------------------------------------------------------------
            Add(new Relic
            {
                Id = 30, Name = "Foice do Lamento", Sprite = "r_foice", Type = RelicType.Sword, Class = DamageKind.Melee, From = "Lamentador",
                Damage = 30, UseTime = 26, Knockback = 6f, Scale = 1.15f, AutoReuse = true, Rare = RareOrange, Value = 70000,
                UseSound = SoundID.Item71,
                Tip = new[] { "Cada golpe solta um lamento", "que persegue o inimigo mais perto." },
                Use = (player, item, aim) =>
                {
                    var wail = Friendly(player, item, 30, player.Center, Combat.Toward(player.Center, aim, 7f), 0.5f);
                    wail.TileCollide = false;
                    wail.Life = 90;
                    wail.Size = 14;
                    wail.FaceVelocity = false;
                    wail.Paint = s =>
                    {
                        Fx.Glow(s.Center, 14f, new Color(120, 220, 200) * Math.Min(1f, s.Life / 20f));
                        Kit.Sprite("s_lamento", s.Center, 0f, 0.9f * Math.Min(1f, s.Life / 20f));
                    };
                    wail.Ai = s => Kit.Homing(s, 0.08f, 450f);
                }
            });
        }

        // ---------------------------------------------------------------- The forge set

        public const string SetLine = "Conjunto Forjacinza (as 3 peças): pisa em blocos quentes, 7 s na lava e a cada 6 s explode em brasas.";

        /// <summary>
        /// The three pieces of the forge, worn together.
        /// </summary>
        public static void UpdateArmorSet(Player player)
        {
            if (!On || player.whoAmI != Main.myPlayer) return;
            if (Of(player.armor[0]) == null || Of(player.armor[0]).Id != 26 || Of(player.armor[1]) == null || Of(player.armor[1]).Id != 27 ||
                Of(player.armor[2]) == null || Of(player.armor[2]).Id != 29)
                return;

            player.fireWalk = true;
            player.lavaMax += 420;
            if (++emberWait < 360) return;
            emberWait = 0;
            Echoes.Send(Echoes.Embers, player.Center, player.Center);
            var burst = Kit.Wave(player.Center, 30 + (Main.hardMode ? 30 : 0), false, 10, 220, 22, new Color(255, 130, 50), "");
            burst.ItemType = ItemID.Shackle;
            burst.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.OnFire, 240);
            Fx.Burst(player.Center, new Color(255, 140, 50), 36, 6f, 30, 2f, 0.05f);
            Fx.Sound(SoundID.Item74, player.Center, 0.2f);
        }

        // ---------------------------------------------------------------- Hits taken

        private static bool hurting;

        /// <summary>
        /// What the worn relics do to a hit the local player is about to take. True when the hit was handled here.
        /// </summary>
        public static bool BeforeHurt(Player player, Terraria.DataStructures.PlayerDeathReason reason, int damage, int direction, bool pvp,
            bool quiet, bool crit, int cooldown, bool dodgeable, out double result)
        {
            result = 0;
            if (!On || hurting || player.whoAmI != Main.myPlayer || player.immune || damage <= 0) return false;

            if (Wears(player, 5) && dodgeable && Main.rand.Next(100) < 8)
            {
                player.NinjaDodge();
                Echoes.Send(Echoes.Dodge, player.Center, player.Center);
                Fx.Burst(player.Center, new Color(255, 220, 170), 24, 4f, 26);
                return true;
            }

            if (Wears(player, 5)) mirrorImmune = 30;

            if (Wears(player, 14)) Echoes.Send(Echoes.Spores, player.Center, player.Center);
            if (Wears(player, 14))
                for (var i = 0; i < 8; i++)
                {
                    var spore = new Shot
                    {
                        Center = player.Center, Velocity = Kit.Polar(MathHelper.TwoPi * i / 8f, Fx.Next(2f, 3.5f)), Damage = 14 + (Main.hardMode ? 16 : 0),
                        Crit = 4, ItemType = ItemID.Shackle, Life = 90, Pierce = 3, Size = 14, Drag = 0.96f, TileCollide = false,
                        Paint = Kit.Orb(new Color(160, 200, 255), new Color(60, 110, 255), 3, 12f)
                    };
                    spore.HitNpc = (s, npc) => Kit.Debuff(npc, BuffID.Poisoned, 240);
                    Shots.Add(spore);
                }

            // The shell is turned to where the player looks: a hit pushing the player backwards came from the front.
            if (Wears(player, 6) && direction == -player.direction && damage > 1)
            {
                hurting = true;
                try
                {
                    result = player.Hurt(reason, Math.Max(1, damage * 3 / 4), direction, pvp, quiet, crit, cooldown, dodgeable);
                }
                finally
                {
                    hurting = false;
                }

                Fx.Burst(player.Center + new Vector2(player.direction * 12f, 0f), new Color(190, 230, 255), 10, 3f);
                return true;
            }

            return false;
        }

        /// <summary>
        /// The cocoon of the eclipsed moth, while it lasts.
        /// </summary>
        private static void Cocoon(Player player)
        {
            if (cocoonLeft <= 0) return;
            cocoonLeft--;
            player.immune = true;
            player.immuneTime = Math.Max(player.immuneTime, 2);
            player.velocity *= 0.85f;
            if (cocoonLeft % 6 == 0 && player.statLife < player.statLifeMax2)
            {
                player.statLife = Math.Min(player.statLifeMax2, player.statLife + 2);
                if (cocoonLeft % 30 == 0) player.HealEffect(10, true);
            }

            if (cocoonLeft % 4 == 0) Fx.Spark(player.Center + Kit.Polar(Fx.Next(0f, 6.28f), 22f), Vector2.Zero, new Color(150, 100, 190), 24, 2f);
        }

        internal static void DrawCocoon()
        {
            if (cocoonLeft > 0)
                Sprites.World("s_casulo", Main.LocalPlayer.Center, 0f, false, Math.Min(1f, cocoonLeft / 20f) * 0.9f, false);

            // The others' cocoons, as their games said.
            for (var p = 0; p < Main.maxPlayers; p++)
                if (p != Main.myPlayer && Main.player[p] != null && Main.player[p].active && !Main.player[p].dead && Echoes.InCocoon(p))
                    Sprites.World("s_casulo", Main.player[p].Center, 0f, false, 0.9f, false);
        }

        // ---------------------------------------------------------------- Mining

        private static Point swung = new Point(-1, -1);
        private static int swungType = -1;
        private static int swungRelic;

        /// <summary>
        /// Notes the block a relic pickaxe just hit, to see next update whether it broke.
        /// </summary>
        public static void PickTile(Player player, int x, int y)
        {
            if (!On || player.whoAmI != Main.myPlayer || !WorldGen.InWorld(x, y, 2)) return;
            var relic = Of(player.HeldItem);
            if (relic == null || relic.Type != RelicType.Pickaxe) return;
            var tile = Main.tile[x, y];
            if (tile == null || !tile.active()) return;
            swung = new Point(x, y);
            swungType = tile.type;
            swungRelic = relic.Id;
        }

        private static void Mined(Player player)
        {
            if (swungType < 0) return;
            var at = swung;
            var type = swungType;
            var relic = swungRelic;
            swungType = -1;

            var tile = Main.tile[at.X, at.Y];
            if (tile != null && tile.active() && tile.type == type) return;

            if (relic == 13)
            {
                // Two more of the same material, straight ahead from the player.
                var delta = new Vector2(at.X * 16 + 8, at.Y * 16 + 8) - player.Center;
                int dx = 0, dy = 0;
                if (Math.Abs(delta.X) >= Math.Abs(delta.Y)) dx = Math.Sign(delta.X);
                else dy = Math.Sign(delta.Y);
                for (var step = 1; step <= 2; step++)
                {
                    int x = at.X + dx * step, y = at.Y + dy * step;
                    if (!WorldGen.InWorld(x, y, 2)) break;
                    var next = Main.tile[x, y];
                    if (next == null || !next.active() || next.type != type || Shared.Storage.Guard.Stops(x, y)) break;
                    if (Main.tileContainer[type] || TileID.Sets.BasicChest[type]) break;
                    WorldGen.KillTile(x, y, false, false, Main.netMode == 1);
                    if (Main.netMode != 0) NetMessage.SendData(17, -1, -1, null, 0, x, y, 0f, 0, 0, 0);
                    Fx.Burst(new Vector2(x * 16 + 8, y * 16 + 8), new Color(170, 130, 90), 6, 2f, 16, 2f, 0.1f);
                }
            }
            else if (relic == 15 && IsStone(type) && Main.rand.Next(25) == 0)
            {
                var gems = new[] { ItemID.Amethyst, ItemID.Topaz, ItemID.Sapphire, ItemID.Emerald, ItemID.Ruby, ItemID.Diamond, ItemID.Amber };
                var gem = gems[Math.Min(gems.Length - 1, (int) Math.Floor(Math.Pow(Main.rand.NextDouble(), 1.8) * gems.Length))];
                Creatures.Drop(new Vector2(at.X * 16 + 8, at.Y * 16 + 8), gem, 1, 0);
                Fx.Burst(new Vector2(at.X * 16 + 8, at.Y * 16 + 8), new Color(220, 160, 255), 14, 3f);
                Fx.Sound(SoundID.Item35, new Vector2(at.X * 16, at.Y * 16), 0.6f);
            }
        }

        private static bool IsStone(int type)
        {
            return type == TileID.Stone || type == TileID.Ebonstone || type == TileID.Crimstone || type == TileID.Pearlstone ||
                   type == TileID.Granite || type == TileID.Marble || type == TileID.Sandstone || type == TileID.HardenedSand ||
                   type == TileID.IceBlock;
        }
    }

    /// <summary>
    /// The threads of the glass spindle: each needle stuck in a wall ties a thread to the one before it.
    /// </summary>
    public static class Glass
    {
        private static readonly Dictionary<int, Vector2> last = new Dictionary<int, Vector2>();
        private static readonly Dictionary<int, uint> lastAt = new Dictionary<int, uint>();

        public static void Anchor(Shot needle)
        {
            var here = needle.Center;
            Fx.Burst(here, new Color(200, 240, 255), 8, 2f, 16);
            // Each player ties threads to their own needles.
            Vector2 a;
            uint at;
            var had = last.TryGetValue(needle.Owner, out a) & lastAt.TryGetValue(needle.Owner, out at);
            last[needle.Owner] = here;
            lastAt[needle.Owner] = Main.GameUpdateCount;
            if (!had || Main.GameUpdateCount - at > 600 || Vector2.Distance(a, here) > 480f || Vector2.Distance(a, here) < 24f) return;

            var waits = new Dictionary<object, int>();
            var thread = new Shot
            {
                Center = (a + here) / 2f, Velocity = Vector2.Zero, Damage = needle.Damage, Crit = needle.Crit, Knockback = 1f,
                ItemType = needle.ItemType, Life = 360, Pierce = -1, TileCollide = false, FaceVelocity = false, Size = 1, Relic = 117
            };
            thread.Paint = s =>
            {
                var shine = 0.6f + 0.3f * (float) Math.Sin(s.Age / 5f);
                Kit.Line(a, here, new Color(210, 245, 255) * (shine * Math.Min(1f, s.Life / 30f)), 2f);
            };
            thread.Ai = s =>
            {
                if (s.VisualOnly) return;
                var hit = false;
                RelicsStrike(s, waits, box => Kit.Crosses(a, here, box), ref hit);
            };
            Shots.Add(thread);
            Fx.Sound(SoundID.Item29, here, 0.6f);
            last.Remove(needle.Owner);
        }

        private static void RelicsStrike(Shot s, Dictionary<object, int> waits, Func<Rectangle, bool> touches, ref bool hit)
        {
            var player = Main.LocalPlayer;
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (!Combat.CanHit(npc) || !touches(npc.Hitbox)) continue;
                int until;
                if (waits.TryGetValue(npc, out until) && until > s.Age) continue;
                waits[npc] = s.Age + 20;
                Combat.HitNpc(npc, s.Damage, s.Knockback, npc.Center.X < player.Center.X ? -1 : 1, Main.rand.Next(100) < s.Crit, s.ItemType);
                hit = true;
            }

            foreach (var creature in Creatures.All)
            {
                if (creature.Dead || !creature.CanBeHit || !touches(creature.Hitbox)) continue;
                int until;
                if (waits.TryGetValue(creature, out until) && until > s.Age) continue;
                waits[creature] = s.Age + 20;
                creature.TakeHit(s.Damage, s.Knockback, creature.Center.X < player.Center.X ? -1 : 1, Main.rand.Next(100) < s.Crit);
                hit = true;
            }
        }
    }

    /// <summary>
    /// The echo bell's marks: where the enemies and chests were when it rang.
    /// </summary>
    public static class Echo
    {
        private static readonly List<Vector2> enemies = new List<Vector2>();
        private static readonly List<Vector2> chests = new List<Vector2>();
        private static uint until;

        public static void Ring(Player player)
        {
            enemies.Clear();
            chests.Clear();
            until = Main.GameUpdateCount + 360;
            for (var i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && !Main.npc[i].friendly && Main.npc[i].lifeMax > 5 && Vector2.Distance(Main.npc[i].Center, player.Center) < 1600f)
                    enemies.Add(Main.npc[i].Center);
            foreach (var creature in Creatures.All)
                if (!creature.Dead && Vector2.Distance(creature.Center, player.Center) < 1600f) enemies.Add(creature.Center);
            for (var i = 0; i < Main.maxChests; i++)
            {
                var chest = Main.chest[i];
                if (chest == null) continue;
                var at = new Vector2(chest.x * 16 + 16, chest.y * 16 + 16);
                if (Vector2.Distance(at, player.Center) < 800f) chests.Add(at);
            }
        }

        public static void Draw()
        {
            if (Main.GameUpdateCount > until) return;
            var fade = Math.Min(1f, (until - Main.GameUpdateCount) / 60f);
            foreach (var at in enemies) Mark(at, new Color(255, 90, 110) * fade, 5);
            foreach (var at in chests) Mark(at, new Color(255, 210, 80) * fade, 4);
        }

        private static void Mark(Vector2 at, Color color, int size)
        {
            var pulse = (int) (Math.Sin(Main.GameUpdateCount / 6f) * 2f);
            var s = size + pulse;
            var x = (int) (at.X - Main.screenPosition.X);
            var y = (int) (at.Y - Main.screenPosition.Y);
            Main.spriteBatch.Draw(Fx.Dot, new Rectangle(x - s, y - 1, s * 2, 2), color);
            Main.spriteBatch.Draw(Fx.Dot, new Rectangle(x - 1, y - s, 2, s * 2), color);
            Main.spriteBatch.Draw(Fx.Dot, new Rectangle(x - s, y - s, s * 2, s * 2), color * 0.25f);
        }
    }
}
