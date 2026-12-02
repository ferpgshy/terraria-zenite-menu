using System;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Faster movement and flight, higher and endless jumps, no fall damage, flying through blocks, " +
                       "walking on liquids and dashing without an accessory. Faster movement and " +
                       "flight only add to what the keys ask for, so letting go stops you as quickly as ever. Works " +
                       "on a server, which takes each player's word for where they are. While something here moves " +
                       "you, your position is sent 12 times a second, so that the server sends the world around you " +
                       "in time and everyone sees you in the right place. PassThroughBlocks is off during PvP.")]
    public class Movement : PluginBase, IPluginPlayerSpawn, IPluginPlayerUpdateArmorSets, IPluginPlayerUpdate
    {
        [SettingDescription("Whether you go sideways faster, on foot, in the air, in liquids and on mounts.")]
        private static readonly Setting<bool> FasterMovement = false;

        [SettingRange(LeastTimes, MostTimes)]
        [SettingDescription("How many times faster you go sideways.")]
        private static readonly Setting<float> MovementSpeed = 2f;

        [SettingDescription("Whether wings, rocket boots, carpets and flying mounts are faster in every direction.")]
        private static readonly Setting<bool> FasterFlight = false;

        [SettingRange(LeastTimes, MostFlightTimes)]
        [SettingDescription("How many times faster you fly.")]
        private static readonly Setting<float> FlightSpeed = 2f;

        [SettingDescription("Whether holding the jump key takes you higher. Falls do no damage while this is on.")]
        private static readonly Setting<bool> HigherJumps = false;

        [SettingRange(LeastTimes, MostTimes)]
        [SettingDescription("How many times higher you jump.")]
        private static readonly Setting<float> JumpHeight = 2f;

        [SettingDescription("Whether you can keep jumping in the air, after wings, rocket boots and extra jumps.")]
        private static readonly Setting<bool> InfiniteJumps = false;

        [SettingDescription("Whether falls do no damage.")]
        private static readonly Setting<bool> NoFallDamage = false;

        [SettingDescription("Whether the movement keys fly you anywhere, through blocks too.")]
        private static readonly Setting<bool> PassThroughBlocks = false;

        [SettingRange(LeastPassingSpeed, MostPassingSpeed)]
        [SettingDescription("How many blocks a second you fly while passing through blocks.")]
        private static readonly Setting<int> PassingSpeed = 40;

        [SettingDescription("Whether you can stand on every liquid, lava included. Hold down to go in.")]
        private static readonly Setting<bool> WalkOnLiquids = false;

        [SettingDescription("Whether you can dash without an accessory, the way the Tabi lets you.")]
        private static readonly Setting<bool> DashAnytime = false;

        private const float LeastTimes = 1.5f;
        private const float MostTimes = 10f;
        private const float MostFlightTimes = 5f;
        private const int LeastPassingSpeed = 10;
        private const int MostPassingSpeed = 150;

        /// <summary>
        /// The most pixels the player goes in one update when made faster.
        /// </summary>
        private const float Fastest = 60;

        /// <summary>
        /// The most pixels a longer jump goes up in one update.
        /// </summary>
        private const float FastestJump = 20;

        /// <summary>
        /// The game's collisions start missing blocks in steps longer than one block.
        /// </summary>
        private const float LongestStep = 15;

        /// <summary>
        /// More pixels than the game moves the player in one update, other than by teleporting them.
        /// </summary>
        private const float LongestMove = 40;

        /// <summary>
        /// A fall too slow to notice, which keeps the game from taking the player to be standing on something.
        /// </summary>
        private const float Adrift = 1E-05f;

        /// <summary>
        /// How close to the edges of the world the game lets players go, and how far above the lowest of that it
        /// takes them to have reached the bottom, for an achievement.
        /// </summary>
        private const int WorldEdge = 640;
        private const int WorldBottom = 118;

        /// <summary>
        /// How many blocks away to look for somewhere the player fits.
        /// </summary>
        private const int SearchReach = 60;

        private const int TabiDash = 1;
        private const int UpdatesPerSync = 5;

        /// <summary>
        /// Mounts that the game does not take up or down single blocks.
        /// </summary>
        private static readonly int[] StepNowhere =
        {
            MountID.UFO, MountID.Drill, MountID.CuteFishron, MountID.PirateShip, MountID.LavaShark
        };

        /// <summary>
        /// Mounts that go through platforms.
        /// </summary>
        private static readonly int[] IgnorePlatforms =
        {
            MountID.UFO, MountID.Drill, MountID.CuteFishron, MountID.WitchBroom, MountID.PirateShip,
            MountID.DarkMageBook
        };

        /// <summary>
        /// Where the game started moving the player from in this update, and how far it moved them in the last one.
        /// </summary>
        private Vector2 start, moved;

        /// <summary>
        /// How much further the player was taken in this update.
        /// </summary>
        private Vector2 carried;

        private int jumpBefore;
        private bool jumpedInAir;

        /// <summary>
        /// How many times faster than usual the jump under way goes up, so that a much longer one does not take
        /// forever.
        /// </summary>
        private float jumpPace = 1;

        /// <summary>
        /// Whether the player is passing through blocks, and whether this update is holding them in place for it.
        /// </summary>
        private bool passing, holding;

        /// <summary>
        /// Where the player is being held, how they got there, and the last place they fitted in.
        /// </summary>
        private Vector2 place, heading, opening;
        private bool jumpKey;

        private bool fallsAreSafe;
        private int updatesToSync;

        public Movement() : base(enabledByDefault: false)
        {
            EnabledChanged += OnEnabledChanged;
        }

        private void OnEnabledChanged()
        {
            if (Enabled) return;

            var player = Main.gameMenu ? null : Player;

            if (player != null && player.active && !player.dead)
            {
                if (passing) StopPassing(player);
                EndLongJump(player);
                if (fallsAreSafe) EndFallSafely(player);
            }

            Forget();
        }

        /// <summary>
        /// Starts over when the player comes back to life, enters a world or goes home with a Magic Mirror, which
        /// happens halfway through an update.
        /// </summary>
        public void OnPlayerSpawn(Player player)
        {
            if (player.whoAmI == Main.myPlayer) Forget();
        }

        private void Forget()
        {
            passing = fallsAreSafe = false;
            moved = Vector2.Zero;
            jumpPace = 1;
        }

        /// <summary>
        /// Does what has to be done before the game moves the player.
        /// </summary>
        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            jumpBefore = player.jump;
            jumpedInAir = holding = false;
            carried = Vector2.Zero;

            GrantAbilities(player);
            if (!HigherJumps) EndLongJump(player);

            var pass = PassThroughBlocks && !player.hostile;
            if (passing && !pass) StopPassing(player);

            // The Wall of Flesh kills whoever gets away from its tongue, which goes through blocks anyway.
            if (pass && !player.tongued)
            {
                Pass(player);
            }
            else if (!IsTaken(player))
            {
                if (InfiniteJumps && CanJumpInAir(player)) JumpInAir(player);

                Hasten(player);
            }

            start = player.position;
        }

        /// <summary>
        /// Does what has to be done once the game has moved the player.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            moved = player.position - start;

            if (holding || moved.Length() > LongestMove) moved = Vector2.Zero;
            if (holding) Hold(player);

            FollowJump(player);

            var safe = passing || NoFallDamage || HigherJumps;

            // Where the fall is measured from. Landing while turned to stone hurts even without fall damage.
            if (safe) player.fallStart = (int) (player.position.Y / 16f);
            else if (fallsAreSafe) EndFallSafely(player);

            fallsAreSafe = safe;

            Sync(player);
        }

        private void GrantAbilities(Player player)
        {
            // The game takes this away from the mount made for swimming in lava.
            if (WalkOnLiquids && player.mount.Type != MountID.LavaShark) player.waterWalk = true;

            // Everyone else takes the player to be sinking.
            if (WalkOnLiquids && IsAtLiquid(player)) SyncSoon();

            if (DashAnytime && player.dashType == 0)
            {
                player.dashType = TabiDash;
                if (player.dashDelay < 0) SyncSoon();
            }
        }

        /// <summary>
        /// Whether the player is in a liquid or on top of one. The game only looks at the middle of what it is given,
        /// which is moved down here to reach just under the feet.
        /// </summary>
        private static bool IsAtLiquid(Player player)
        {
            return player.wet || Collision.WetCollision(player.position + new Vector2(0, player.height / 2),
                player.width, player.height);
        }

        /// <summary>
        /// Whether something other than the keys decides where the player goes.
        /// </summary>
        private static bool IsTaken(Player player)
        {
            return player.grappling[0] >= 0 || player.tongued || player.pulley || player.IsRidingTracks;
        }

        private static int Direction(bool back, bool forward)
        {
            return (forward ? 1 : 0) - (back ? 1 : 0);
        }

        /// <summary>
        /// A multiplier, or one while it is switched off. Anything could be written in Plugins.ini.
        /// </summary>
        private static float Times(bool isOn, float times, float most)
        {
            return isOn && times > 1 ? Math.Min(times, most) : 1;
        }

        #region Going faster

        /// <summary>
        /// Takes the player however much further the settings call for than the game does. That is worked out from how
        /// far it last moved them, so boots, potions, mounts and everything that slows the player down still count,
        /// and only in the direction the keys ask for, so that knockback is not made worse and letting go still stops
        /// the player in the usual distance.
        /// </summary>
        private void Hasten(Player player)
        {
            var hovers = player.mount.CanHover();
            var flight = IsFlying(player) ? Times(FasterFlight, FlightSpeed, MostFlightTimes) : 1;
            var sideways = Math.Max(flight, Times(FasterMovement, MovementSpeed, MostTimes));

            // The game has a merman swim up for as long as the key is held with a jump that never ends.
            var upwards = player.jump <= 0 ? flight : player.merman ? 1 : jumpPace;

            var right = Direction(player.controlLeft, player.controlRight);
            var down = Direction(player.controlJump || hovers && player.controlUp, hovers && player.controlDown) *
                       (int) player.gravDir;

            // One direction at a time, so that a wall does not get in the way of going up beside it.
            carried.Y = Carry(player, new Vector2(0, Missing(moved.Y, down, upwards))).Y;
            carried.X = Carry(player, new Vector2(Missing(moved.X, right, sideways), 0)).X;

            if (carried != Vector2.Zero) SyncSoon();
        }

        private static float Missing(float distance, int direction, float times)
        {
            distance *= direction;

            return distance > 0 ? direction * Math.Min(distance * (times - 1), Math.Max(Fastest - distance, 0)) : 0;
        }

        private static bool IsFlying(Player player)
        {
            if (player.velocity.Y == 0f || player.jump > 0) return false;

            return player.mount.CanHover() ||
                   player.controlJump && (HasFlightLeft(player) || player.rocketDelay > 0 || player.carpetFrame >= 0);
        }

        /// <summary>
        /// Whether wings, or a mount that flies, have any time left.
        /// </summary>
        private static bool HasFlightLeft(Player player)
        {
            return player.mount.CanFly(player)
                ? player.mount.FlyTime > 0
                : player.mount.CanUseWings && player.wingsLogic > 0 && player.wingTime > 0;
        }

        /// <summary>
        /// Moves the player in one direction, the way the game does, and returns how far they got. It goes in steps
        /// short enough to never miss a block, taking slopes and single blocks in its stride. Giving the player more
        /// velocity would be simpler, but past 16 pixels an update the game stops them at every block it should step
        /// up, and past 32 it lets them through walls in liquids.
        /// </summary>
        private static Vector2 Carry(Player player, Vector2 distance)
        {
            if (distance == Vector2.Zero) return distance;

            var from = player.position;
            var velocity = player.velocity;

            var steps = (int) Math.Ceiling(distance.Length() /
                                           Math.Min(LongestStep, Math.Min(player.width, player.height) - 1));
            var step = distance / steps;

            var mount = player.mount.Active ? player.mount.Type : MountID.None;
            var ignorePlatforms = player.gravDir != 1f || Array.IndexOf(IgnorePlatforms, mount) >= 0;
            var fallThrough = player.controlDown || ignorePlatforms;

            var rising = velocity.Y * player.gravDir < 0 && player.carpetFrame < 0;
            var canStep = step.X != 0 && !rising && Array.IndexOf(StepNowhere, mount) < 0;
            var canStepUp = canStep && !(player.gravDir == 1f ? player.controlDown : player.controlUp);
            var standing = canStep && velocity.Y == 0f;

            for (var i = 0; i < steps; i++)
            {
                var before = player.position;
                if (!IsLoaded(player, before + step)) break;

                player.velocity = step;
                if (step.X != 0) player.doorHelper.Update(player); // Opens doors in time, for players who have that on.

                if (standing)
                {
                    player.velocity.Y = player.gravity * player.gravDir;
                    player.SlopeDownMovement();

                    if (player.velocity.Y == player.gravity && mount != MountID.DarkMageBook)
                    {
                        Collision.StepDown(ref player.position, ref player.velocity, player.width, player.height,
                            ref player.stepSpeed, ref player.gfxOffY, 1, player.waterWalk || player.waterWalk2);
                    }
                }

                if (canStepUp) StepUp(player, standing);

                player.DryCollision(fallThrough, ignorePlatforms);
                player.SlopingCollision(fallThrough, ignorePlatforms);

                standing = standing && player.velocity.Y * player.gravDir <= 0;

                if ((player.position - before).Length() < step.Length() / 2) break;
            }

            player.velocity = velocity;

            // For the step the game is about to take itself.
            if (canStepUp && !standing) StepUp(player, false);

            return player.position - from;
        }

        /// <summary>
        /// Goes up a single block. The game leaves out those less than a pixel above the feet, and someone this fast
        /// falls about that much while crossing a small hole, so in the air this asks from a pixel further down.
        /// </summary>
        private static void StepUp(Player player, bool standing)
        {
            var before = player.position.Y;
            if (!standing) player.position.Y += player.gravDir;

            var asked = player.position.Y;

            Collision.StepUp(ref player.position, ref player.velocity, player.width, player.height,
                ref player.stepSpeed, ref player.gfxOffY, (int) player.gravDir, player.controlUp);

            if (player.position.Y == asked) player.position.Y = before;
        }

        /// <summary>
        /// Whether the server has already sent the world around a place. Until it does, nothing there is solid.
        /// </summary>
        private static bool IsLoaded(Player player, Vector2 position)
        {
            if (Main.netMode != 1 || Main.sectionManager == null) return true;

            const int margin = 48;
            var left = (int) (position.X - margin) / 16;
            var top = (int) (position.Y - margin) / 16;
            var right = (int) (position.X + player.width + margin) / 16;
            var bottom = (int) (position.Y + player.height + margin) / 16;

            return Main.sectionManager.TileLoaded(left, top) && Main.sectionManager.TileLoaded(right, top) &&
                   Main.sectionManager.TileLoaded(left, bottom) && Main.sectionManager.TileLoaded(right, bottom);
        }

        #endregion

        #region Jumping and falling

        /// <summary>
        /// Whether the jump key was just pressed in the air and nothing else is going to answer it.
        /// </summary>
        private static bool CanJumpInAir(Player player)
        {
            if (!player.controlJump || !player.releaseJump) return false;
            if (player.jump > 0 || player.velocity.Y == 0f || player.sliding) return false;
            if (player.merman || player.wet && player.accFlipper) return false;
            if (player.isPerformingJump_DownDash || player.hasDeadCellsDownDash && player.controlDown) return false;

            var mount = player.mount;

            if (mount.Active)
            {
                if (mount.BlockExtraJumps || mount.CanHover() || mount.Type == MountID.PogoStick) return false;
            }
            else if (player.rocketBoots != 0 && player.rocketTime > 0)
            {
                return false;
            }

            return !HasFlightLeft(player) && !HasExtraJump(player);
        }

        private static bool HasExtraJump(Player player)
        {
            return player.hasJumpOption_Cloud && player.canJumpAgain_Cloud ||
                   player.hasJumpOption_Sandstorm && player.canJumpAgain_Sandstorm ||
                   player.hasJumpOption_Blizzard && player.canJumpAgain_Blizzard ||
                   player.hasJumpOption_Fart && player.canJumpAgain_Fart ||
                   player.hasJumpOption_Sail && player.canJumpAgain_Sail ||
                   player.hasJumpOption_Unicorn && player.canJumpAgain_Unicorn ||
                   player.hasJumpOption_Santank && player.canJumpAgain_Santank ||
                   player.hasJumpOption_WallOfFleshGoat && player.canJumpAgain_WallOfFleshGoat ||
                   player.hasJumpOption_Basilisk && player.canJumpAgain_Basilisk;
        }

        /// <summary>
        /// Gives the game a jump to go on with, long enough for this update. Its full length is only known once the
        /// game has added up everything the player has on, so <see cref="FollowJump"/> sets that.
        /// </summary>
        private void JumpInAir(Player player)
        {
            player.jump = 2;
            jumpedInAir = true;

            SyncSoon();
        }

        /// <summary>
        /// Notices every kind of jump as it begins, by how it changes the updates left in one.
        /// </summary>
        private void FollowJump(Player player)
        {
            if (jumpedInAir && player.jump > 0) player.jump = Player.jumpHeight;

            var began = jumpedInAir || player.jump != jumpBefore && player.jump != jumpBefore - 1;

            if (player.jump <= 0 || began) jumpPace = 1;
            if (player.jump > 0 && began && HigherJumps) Lengthen(player);
        }

        /// <summary>
        /// Makes the jump that just began last as long as it has to for the height in the settings.
        /// </summary>
        private void Lengthen(Player player)
        {
            if (player.merman || player.mount.CanHover() || player.mount.CanFly(player)) return;

            var times = Times(true, JumpHeight, MostTimes);
            var speed = Math.Abs(player.velocity.Y);
            var gravity = Math.Max(Math.Abs(player.gravity), 0.05f);
            if (times <= 1 || speed <= gravity) return;

            // The speed is the same for as long as the jump lasts, this update included. After that gravity takes its
            // share of it every update, until none is left.
            var updates = (int) (speed / gravity);
            var drift = updates * speed - gravity * updates * (updates + 1) / 2;
            var height = (player.jump + 1) * speed + drift;

            jumpPace = Math.Min((float) Math.Sqrt(times), Math.Max(FastestJump / speed, 1));
            player.jump = (int) Math.Round(((times * height - drift) / speed - 1) / jumpPace);
        }

        private void EndLongJump(Player player)
        {
            if (jumpPace > 1) player.jump = Math.Min(player.jump, Player.jumpHeight);
            jumpPace = 1;
        }

        /// <summary>
        /// Raised before and after the world is updated, even while the plugin is off. Found by name because the
        /// patcher also makes the field behind it public, and the compiler cannot tell one from the other.
        /// </summary>
        private static readonly System.Reflection.EventInfo Tick =
            typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");

        private static readonly Action KeepSafe = KeepFallSafe;

        /// <summary>
        /// Lets whatever fall is under way end without damage, even once the plugin is off. It has to be measured from
        /// where the player is until it is over, because the game starts measuring it again by itself high up in the
        /// sky and after a hit. Without the event, having it measured from under the ground is the best there is.
        /// </summary>
        private static void EndFallSafely(Player player)
        {
            if (Tick == null)
            {
                player.fallStart = player.gravDir == 1f ? Main.maxTilesY : 0;
                return;
            }

            player.fallStart = (int) (player.position.Y / 16f);

            Tick.RemoveEventHandler(null, KeepSafe);
            Tick.AddEventHandler(null, KeepSafe);
        }

        /// <summary>
        /// The game only looks at how long a fall was in the update after the landing, so this still counts then.
        /// </summary>
        private static void KeepFallSafe()
        {
            var player = Main.LocalPlayer;

            if (!Main.gameMenu) player.fallStart = (int) (player.position.Y / 16f);

            if (Main.gameMenu || player.dead || player.velocity.Y == 0f) Tick.RemoveEventHandler(null, KeepSafe);
        }

        #endregion

        #region Passing through blocks

        /// <summary>
        /// Moves the player where the keys say and has the game leave them there for this update. The game already
        /// lets players through blocks while the Shimmer has them, and keeps lava, spikes, traps, webs and drowning
        /// away from them, so until the update is over it is told that this is the same. How that looks is only
        /// worked out afterwards.
        /// </summary>
        private void Pass(Player player)
        {
            if (!passing || IsOpen(player, player.position)) opening = player.position;
            passing = holding = true;

            player.StopVanityActions();
            player.mount.Dismount(player);
            if (player.grappling[0] >= 0) player.RemoveAllGrapplingHooks();

            // Reversed gravity also turns the screen over.
            heading = new Vector2(Direction(player.controlLeft, player.controlRight),
                Direction(player.controlUp || player.controlJump, player.controlDown) * player.gravDir);

            if (heading != Vector2.Zero)
            {
                heading.Normalize();
                heading *= Math.Min(Math.Max(PassingSpeed.Value, LeastPassingSpeed), MostPassingSpeed) * 16 / 60f;
            }

            place = InsideWorld(player, player.position + heading);
            if (!IsLoaded(player, place)) place = player.position;

            heading = place - player.position;
            player.position = place;

            player.shimmering = true;
            player.timeShimmering = 0; // The game takes players out of blocks once this gets long.
            player.shimmerImmune = true;
            player.buffImmune[BuffID.Shimmer] = true;

            // Most enemies cannot hurt the player like this, so there is no pause between hits, and these would
            // hurt the enemies 60 times a second.
            player.thorns = 0;
            player.turtleThorns = false;
            player.cactusThorns = false;

            player.velocity = new Vector2(0, Adrift);
            player.gravity = 0;
            player.gravControl = false;
            player.gravControl2 = false;
            player.dashType = 0;
            player.pulley = false;
            player.ropeCount = 2; // Keeps the player from grabbing ropes.
            player.RefreshMovementAbilities();

            jumpKey = player.controlJump;
            player.controlJump = false;
            player.controlHook = false;

            SyncSoon();
        }

        private void Hold(Player player)
        {
            player.shimmering = false;

            player.controlJump = jumpKey;
            player.releaseJump = !jumpKey;

            // Any further and the player has been teleported.
            if (Vector2.Distance(player.position, place) < LongestMove) player.position = place;

            player.velocity = heading;

            // Until the next message everyone else goes on moving their copy of the player by this. Where leaving by
            // the top kills, it must take that copy at least a second to get there.
            if (Main.remixWorld || player.forcedGravity > 0)
            {
                player.velocity.Y = Math.Max(player.velocity.Y,
                    (Main.topWorld + WorldEdge - player.position.Y) / 60f);
            }

            if (player.velocity.Y == 0f) player.velocity.Y = Adrift;
        }

        private void StopPassing(Player player)
        {
            passing = false;

            if (!IsOpen(player, player.position)) player.position = FindOpening(player);
            player.velocity = new Vector2(0, Adrift);
            player.TouchedTiles.Clear(); // Otherwise spikes touched at the old place hurt once more.

            NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, player.whoAmI);
        }

        private static Vector2 InsideWorld(Player player, Vector2 position)
        {
            return new Vector2(
                MathHelper.Clamp(position.X, Main.leftWorld + WorldEdge, Main.rightWorld - WorldEdge - player.width),
                MathHelper.Clamp(position.Y, Main.topWorld + WorldEdge,
                    Main.bottomWorld - WorldEdge - WorldBottom - player.height));
        }

        /// <summary>
        /// Whether the player fits in a place, with no lava or Shimmer in it.
        /// </summary>
        private static bool IsOpen(Player player, Vector2 position)
        {
            return InsideWorld(player, position) == position && IsLoaded(player, position) &&
                   !Collision.SolidCollision(position, player.width, player.height) &&
                   !Collision.LavaCollision(position, player.width, player.height) &&
                   !(Collision.WetCollision(position, player.width, player.height) && Collision.shimmer);
        }

        /// <summary>
        /// Looks in bigger and bigger squares around the player for a place they fit in. If there is none, the last
        /// one they were in will do.
        /// </summary>
        private Vector2 FindOpening(Player player)
        {
            var left = (int) (player.position.X / 16f);
            var top = (int) (player.position.Y / 16f);

            for (var reach = 0; reach <= SearchReach; reach++)
            {
                for (var x = -reach; x <= reach; x++)
                {
                    // Only the outline of each square is new.
                    var step = Math.Abs(x) == reach ? 1 : reach * 2;

                    for (var y = -reach; y <= reach; y += step)
                    {
                        // In the middle of two blocks, with the feet at the bottom of three.
                        var spot = new Vector2((left + x + 1) * 16 - player.width / 2,
                            (top + y + 3) * 16 - player.height);

                        if (IsOpen(player, spot)) return spot;
                    }
                }
            }

            return opening;
        }

        #endregion

        #region Multiplayer

        private void SyncSoon()
        {
            updatesToSync = UpdatesPerSync * 3;
        }

        /// <summary>
        /// Tells the server where the player is. The game only does that when a key is pressed or let go, or every
        /// seven seconds. In between, everyone else works it out for themselves without knowing about any of this.
        /// </summary>
        private void Sync(Player player)
        {
            if (Main.netMode != 1 || updatesToSync <= 0) return;

            updatesToSync--;
            if (Main.GameUpdateCount % UpdatesPerSync != 0) return;

            // Everyone else moves the player by the velocity alone.
            var velocity = player.velocity;
            player.velocity += carried;

            NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, player.whoAmI);

            player.velocity = velocity;
        }

        #endregion
    }
}
