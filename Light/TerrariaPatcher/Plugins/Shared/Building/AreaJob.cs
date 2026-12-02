using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// What all the work on areas shares, for as long as the game is open.
    /// </summary>
    public sealed class AreaKit
    {
        public readonly ServerLimit Limit = new ServerLimit();
        public readonly DropCollector Drops = new DropCollector();

        /// <summary>
        /// How many sounds are let through in one update. Every block and every item has one, and making each of them
        /// is slow.
        /// </summary>
        private const int MostSounds = 2;

        private bool quiet;
        private int sounds;

        /// <summary>
        /// Does something that could make a lot of noise.
        /// </summary>
        public void Quietly(Action action)
        {
            quiet = true;
            sounds = 0;

            try
            {
                action();
            }
            finally
            {
                quiet = false;
            }
        }

        /// <summary>
        /// Whether a sound that is about to play should not.
        /// </summary>
        public bool StopsSound()
        {
            return quiet && ++sounds > MostSounds;
        }
    }

    /// <summary>
    /// Work on an area, done a little in every update.
    /// </summary>
    public abstract class AreaJob
    {
        /// <summary>
        /// How long to work for in one update, in milliseconds. An update has 16.
        /// </summary>
        protected const double MostMilliseconds = 3;

        protected const string NoRoom = "Parei: deixe mais espaço livre no inventário.";

        protected readonly AreaKit Kit;

        /// <summary>
        /// The world this is for. The game makes a new one of these every time a world is entered, and no plugin is
        /// called in between, so this is the only way to know that it is another world.
        /// </summary>
        private readonly WorldSections world = Main.sectionManager;

        protected AreaJob(Area area, AreaKit kit, int total)
        {
            Area = area;
            Bounds = area.Bounds();
            Total = total;

            Kit = kit;
            Kit.Drops.LeftBehind = false;
        }

        public Area Area { get; private set; }

        /// <summary>
        /// The box around everything in the area.
        /// </summary>
        protected Rectangle Bounds { get; private set; }

        /// <summary>
        /// About how much there is to do, or 0 when that is not known, and how much of it has been done.
        /// </summary>
        public int Total { get; private set; }
        public int Done { get; private set; }

        protected void CountOne()
        {
            Done++;

            // The world can change along the way.
            if (Total > 0 && Total < Done) Total = Done;
        }

        /// <summary>
        /// How far along it is.
        /// </summary>
        public string Progress
        {
            get { return Done + (Total > 0 ? " de " + Total : ""); }
        }

        public bool IsOver { get; private set; }

        /// <summary>
        /// Whether it was ended before it was done, by the player or because they died.
        /// </summary>
        public bool WasStopped { get; private set; }

        /// <summary>
        /// How it ended, to tell the player, and whether that was not how they wanted it to.
        /// </summary>
        public string Ending { get; private set; }
        public bool HadTrouble { get; private set; }

        /// <summary>
        /// What is being done, for the progress to come after.
        /// </summary>
        public abstract string Doing { get; }

        /// <summary>
        /// Whether it takes blocks away, faster than anyone falls, so that the player can be left with nothing under
        /// them.
        /// </summary>
        public virtual bool RemovesBlocks
        {
            get { return false; }
        }

        protected abstract void Work(Player player);

        /// <summary>
        /// Goes on with it. Called in every update, after the player's.
        /// </summary>
        public void Step(Player player)
        {
            if (IsOver) return;

            // There is nobody to tell, since what they would be told about is in another world.
            if (!ReferenceEquals(world, Main.sectionManager))
            {
                End(null, false);
                return;
            }

            if (!player.active || player.dead || player.ghost)
            {
                Stop();
                return;
            }

            // Hardmode and some bosses change the world on another thread.
            if (WorldGen.TransformingWorld) return;

            Kit.Limit.Ping();
            Kit.Quietly(() => Work(player));
        }

        /// <summary>
        /// Ends it before it is done.
        /// </summary>
        public void Stop()
        {
            if (IsOver) return;

            WasStopped = true;
            End("Parado em " + Progress + ".", false);
        }

        protected virtual void End(string ending, bool hadTrouble)
        {
            IsOver = true;
            Ending = ending;
            HadTrouble = hadTrouble;
        }
    }
}
