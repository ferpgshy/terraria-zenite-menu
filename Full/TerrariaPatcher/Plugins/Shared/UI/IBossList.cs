using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// A boss, as the menu shows it.
    /// </summary>
    public sealed class BossCard
    {
        /// <summary>
        /// What its favourite is saved under.
        /// </summary>
        public string Id;

        public string Name;

        /// <summary>
        /// Where and when it is fought.
        /// </summary>
        public string About;

        /// <summary>
        /// The heading it is listed under.
        /// </summary>
        public string Group;

        public Action<Rectangle> Picture;
        public Func<bool> IsBeaten;

        /// <summary>
        /// Takes the player where it is fought, with the hour already right.
        /// </summary>
        public Action Go;
        public Func<string> CannotGo;

        /// <summary>
        /// Does all of that, if it has not been done yet, and summons it.
        /// </summary>
        public Action Summon;
        public Func<string> CannotSummon;
    }

    /// <summary>
    /// A plugin with bosses to summon.
    /// </summary>
    /// <remarks>
    /// The menu only ever reaches a plugin through the loader, so this is how it asks for them.
    /// </remarks>
    public interface IBossList
    {
        IList<BossCard> Cards { get; }

        /// <summary>
        /// Whether it is still looking for a place or waiting for something, which can be called off.
        /// </summary>
        bool IsBusy { get; }

        void Cancel();
    }
}
