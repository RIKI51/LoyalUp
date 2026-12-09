
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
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

        private void SearchBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            UpdateCompanies();
        }

        private void UpdateCompanies()
        {
            var list = new List<Company>();

            try
            {
                using (var connection = Database.GetConnection())
                {
                    connection.Open();

                    string sql = @"
                        SELECT
                            c.company_id,
                            c.name,
                            c.overall_rating,
                            c.size_class,
                            cat.name AS Category
                        FROM Companies c
                        LEFT JOIN Categories cat
                            ON c.category_id = cat.category_id
                        WHERE LOWER(c.name) LIKE LOWER(@search)
                        ORDER BY c.overall_rating DESC;
                    ";

                    using (var command =
                        new SqliteCommand(sql, connection))
                    {
                        string searchText = SearchBox.Text ?? "";

                        command.Parameters.AddWithValue(
                            "@search",
                            "%" + searchText + "%"
                        );

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string name =
                                    reader["name"]?.ToString() ?? "";

                                double rating =
                                    reader["overall_rating"] == DBNull.Value
                                    ? 0
                                    : Convert.ToDouble(
                                        reader["overall_rating"]
                                    );

                                list.Add(new Company
                                {
                                    company_id = Convert.ToInt32(
                                        reader["company_id"]
                                    ),

                                    name = name,

                                    overall_rating = rating,

                                    Initial = string.IsNullOrEmpty(name)
                                        ? ""
                                        : name.Substring(0, 1).ToUpper(),

                                    RatingText = rating.ToString("0.0"),

                                    Category = reader["Category"] == DBNull.Value
                                        ? ""
                                        : reader["Category"].ToString(),

                                    SizeText = reader["size_class"] == DBNull.Value
                                        ? ""
                                        : reader["size_class"].ToString(),

                                    LogoPath = $"/Res/Логотипы/{Convert.ToInt32(reader["company_id"])}.png"

                                });
                            }
                        }
                    }
                }

                CompListView.ItemsSource = list;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки компаний:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void HandleButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _isOpen = !_isOpen;

            var animation = new DoubleAnimation
            {
                To = _isOpen ? 0 : PanelWidth,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            DrawerTransform.BeginAnimation(
                TranslateTransform.XProperty,
                animation
            );

            HandleButton.Content = _isOpen ? ">" : "<";
        }

        private void CompListView_SelectionChanged(object sender,SelectionChangedEventArgs e)
        {
            if (CompListView.SelectedItem is Company selectedCompany)
            {
                Manager.MainFrame.Navigate(new DataCompPage(selectedCompany.company_id));
            }
        }
        private void TX_Button_Click(object sender, RoutedEventArgs e)
        {
            TX_Window window = new TX_Window();
            window.Show();
        }
    }

    public class Company
    {
        public int company_id { get; set; }

        public string name { get; set; }

        public double overall_rating { get; set; }

        public string Initial { get; set; }

        public string RatingText { get; set; }

        public string Category { get; set; }

        public string SizeText { get; set; }
        public string LogoPath { get; set; }
    }
}
