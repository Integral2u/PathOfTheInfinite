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

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Interaction logic for SingleDieRoller.xaml
    /// </summary>
    public partial class SingleDieRoller : UserControl
    {
        public Action<int> OnResult { get; set; }
        public Action? OnRoll { get; set; }

        public SingleDieRoller()
        {
            InitializeComponent();
            OnResult = (p)=>{ };
        }

        public void EnableRolls(bool enable) { RollButton.IsEnabled = enable; }
        private void RollButton_OnClick(object sender, EventArgs e)
        {
            OnRoll?.Invoke();
            Roller.Roll(OnResult);
            RollButton.IsEnabled = false;
        }
    }
}
