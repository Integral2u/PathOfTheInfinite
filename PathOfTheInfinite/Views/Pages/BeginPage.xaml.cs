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
    /// Interaction logic for BeginPage.xaml
    /// </summary>
    public partial class BeginPage : UserControl
    {
        public Action? OnClick { get; set; }
        public BeginPage()
        {
            InitializeComponent();
        }

        private void QuestButton_Click(object sender, EventArgs e) => OnClick?.Invoke();
    }
}
