using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore.States;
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

namespace PathOfTheInfinite.States
{
    /// <summary>
    /// Interaction logic for NewGameView.xaml
    /// </summary>
    public partial class NewGameView : UserControl, INewGame
    {
        private SingleDieRoller? Roller { get; set; }
        private CharacterBuilder? Builder { get; set; }
        public Action? OnCancel { get; set; }
        public Action<CharacterSheet> OnStart { get; set; }
        public NewGameView()
        {
            InitializeComponent();
            InitializeStageOne(null);
        }

        private void InitializeStageOne(CharacterSheet? sheet)
        {
            Builder = sheet == null ? new CharacterBuilder() : new CharacterBuilder(sheet, true);

            LeftPage.Content = Builder;
            Roller = new SingleDieRoller
            {
                OnResult = new Action<int>((p) => { Builder.AddPoints(p); })
            };
            RightPage.Content = Roller;
            Roller.OnRoll = Builder.OnRoll;
            Builder.ResetRoller = new Action(() => { Roller.EnableRolls(true); });
            Builder.OnCancel = () => OnCancel?.Invoke();
            Builder.OnContinue = InitializeStageTwo;
            if(sheet!=null) Roller.EnableRolls(false);
        }

        private void InitializeStageTwo(CharacterSheet sheet)
        {
            sheet.EditMode = false;
            sheet.CommitBaseStats();
            var detail = new CharacterDetailBuilder(sheet);
            detail.OnCancel = () => InitializeStageOne(sheet);
            detail.OnStart = (v) => OnStart?.Invoke(v); 
            var slides = new SlideShow();
            slides.Opacity = 0.8;
            var images = CharacterImageSetHelpers.GetImageSet(sheet).Values;   
            var variants = CharacterImageSetHelpers.GetVariantCount(sheet);
            slides.Images.AddRange(images);
            RightPage.Content = slides;
            detail.OnNextImageVariant = () =>
            {
                sheet.ImageSetVariant++;
                if (sheet.ImageSetVariant > variants) sheet.ImageSetVariant = 1;
                slides.Images.Clear();
                slides.Images.AddRange(CharacterImageSetHelpers.GetImageSet(sheet).Values);
                slides.Reset();
            };
            detail.OnPreviousImageVariant = () =>
            {
                sheet.ImageSetVariant--;
                if (sheet.ImageSetVariant < 1) sheet.ImageSetVariant = variants;
                slides.Images.Clear();
                slides.Images.AddRange(CharacterImageSetHelpers.GetImageSet(sheet).Values);
                slides.Reset();
            };
            LeftPage.Content = detail;
        }
    }
}
