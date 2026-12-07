using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LoyalUp
{
    public partial class ListCompPage : Page
    {
        private bool _isOpen = false;
        private const double PanelWidth = 250;

        public ListCompPage()
        {
            InitializeComponent();
            UpdateCompanies();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateCompanies();
        }

        private void UpdateCompanies()
        {
            var list = LoyaltyDBEntities.GetContext().Companies.ToList();

            list = list.Where(p => p.name.ToLower().Contains(SearchBox.Text.ToLower()))
                       .OrderByDescending(p => p.overall_rating)
                       .ToList();

            CompListView.ItemsSource = list;
        }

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

        private void CompListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}