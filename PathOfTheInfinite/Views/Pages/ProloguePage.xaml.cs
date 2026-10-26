using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for ProloguePage.xaml
    /// </summary>
    public partial class ProloguePage : UserControl
    {
        public ProloguePage()
        {
            InitializeComponent();
        }
        public ProloguePage(SaveGame currentGame)
        {
            InitializeComponent();
            CharacterLevel.Text = $"Book {StoryHelpers.IntToRoman(currentGame.CharacterSheet.Level+1)} Prologue";
            Loaded += async (_, _) => await StreamStoryPageAsync(currentGame.Prologue);
        }

        public ProloguePage(string title, string text)
        {
            InitializeComponent();
            CharacterLevel.Text = title;
            Loaded += async (_, _) => await StreamStoryPageAsync(text);
        }
        private async Task StreamStoryPageAsync(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var word in text.Split(' '))
            {
                Story.AppendToken(word + " ");
                await Task.Delay(120);
            }
        }
    }
}
