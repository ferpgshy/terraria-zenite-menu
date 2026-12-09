using System;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The guide: the recipe book and the other books, one at a time, picked along the top.
    /// </summary>
    public sealed class GuideView : ITabBody
    {
        public static readonly GuideView Instance = new GuideView();

        private static readonly string[] Names =
        {
            "Receitas", "Bestiário", "Progressão", "Minérios", "Poções", "Pesca", "Moradores", "Equipamentos", "Zênite"
        };

        private readonly ITabBody[] books =
        {
            RecipeView.Instance, new BestiaryBook(), new ProgressBook(), new OreBook(), new PotionBook(), new FishingBook(),
            new ResidentBook(), new EquipmentBook(), new ZeniteBook()
        };

        private int book;

        private GuideView()
        {
        }

        public void Draw(Rectangle area, int wheelNotches)
        {
            int height;
            var picked = Gui.Chips(new Rectangle(area.X, area.Y, area.Width, Gui.ChipHeight), Names, book, out height);
            if (picked >= 0) book = picked;

            var top = area.Y + height + 12;
            books[book].Draw(new Rectangle(area.X, top, area.Width, area.Bottom - top), wheelNotches);
        }

        public bool Back()
        {
            return books[book].Back();
        }

        /// <summary>
        /// Opens an item in the recipe book, which also says where else it comes from.
        /// </summary>
        public void OpenRecipe(int item)
        {
            book = 0;
            RecipeView.Instance.Show(item);
        }

        public void FindRecipe(string text)
        {
            book = 0;
            RecipeView.Instance.Find(text);
        }
    }
}
