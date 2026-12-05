using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Media.Animation;


namespace LoyalUp
{
    public partial class ListCompPage : Page
    {
        public ListCompPage()
        {
            InitializeComponent();
            CompListView.ItemsSource = new List<string> { "1", "2", "3", "4", "5" };
        }
        private bool _isOpen = false;
        private const double PanelWidth = 250;

        private void HandleButton_Click(object sender, RoutedEventArgs e)
        {
            _isOpen = !_isOpen;

            var animation = new DoubleAnimation
            {
                To = _isOpen ? 0 : PanelWidth,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            DrawerTransform.BeginAnimation(TranslateTransform.XProperty, animation);
            HandleButton.Content = _isOpen ? ">" : "<";
        }
    }
}
