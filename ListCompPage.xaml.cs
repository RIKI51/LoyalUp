using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace LoyalUp
{
    public partial class ListCompPage : Page
    {
        private bool _isOpen = true;
        private const double PanelWidth = 300;
        private int? _selectedCategoryId = null;

        // Фильтр по оценке: от (включительно) и до (не включая)
        private double? _minRating = null;
        private double? _maxRating = null;

        public ListCompPage()
        {
            InitializeComponent();

            LoadCategories();

            // Вызовет ComboType_SelectionChanged -> UpdateCompanies()
            ComboType.SelectedIndex = 0;
        }


        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateCompanies();
        }

        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            switch (ComboType.SelectedIndex)
            {
                case 1: _minRating = 0; _maxRating = 7; break; // до 7
                case 2: _minRating = 7; _maxRating = 8; break; // от 7 до 8
                case 3: _minRating = 8; _maxRating = null; break; // от 8 и выше
                default: _minRating = null; _maxRating = null; break; // "Все"
            }

            UpdateCompanies();
        }

        private readonly List<CompanyCategory> _categories = new List<CompanyCategory>();

        private void LoadCategories()
        {
            _categories.Clear();

            try
            {
                using (var connection = Database.GetConnection())
                {
                    connection.Open();

                    string sql = @"
                SELECT category_id, name
                FROM Categories
                ORDER BY name;
            ";

                    using (var command = new SqliteCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _categories.Add(new CompanyCategory
                            {
                                CategoryId = Convert.ToInt32(reader["category_id"]),
                                Name = reader["name"].ToString()
                            });
                        }
                    }
                }

                BuildCategoryButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки категорий:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
        private void BuildCategoryButtons()
        {
            CategoryButtonsPanel.Children.Clear();

            AddCategoryButton("Все компании", null);

            foreach (var category in _categories)
            {
                AddCategoryButton(category.Name, category.CategoryId);
            }
        }

        private void AddCategoryButton(string name, int? categoryId)
        {
            Button button = new Button
            {
                Content = name,
                Tag = categoryId,
                Style = (Style)Drawer.Resources["DrawerButtonStyle"],
                HorizontalContentAlignment = HorizontalAlignment.Left,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 0, 0, 7),
                Padding = new Thickness(12, 10, 12, 10),
                Background = _selectedCategoryId == categoryId
                    ? new SolidColorBrush(Color.FromRgb(189, 239, 233))
                    : Brushes.White
            };

            button.Click += CategoryButton_Click;

            CategoryButtonsPanel.Children.Add(button);
        }

        private void CategoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                _selectedCategoryId = button.Tag == null
                    ? (int?)null
                    : Convert.ToInt32(button.Tag);

                BuildCategoryButtons();
                UpdateCompanies();
            }
        }
        private void UpdateCompanies()
        {
            // Защита: событие может сработать до создания элементов
            if (CompListView == null || SearchBox == null)
                return;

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
                            AND (@categoryId IS NULL OR c.category_id = @categoryId)
                            AND (@minRating IS NULL OR c.overall_rating >= @minRating)
                            AND (@maxRating IS NULL OR c.overall_rating <  @maxRating)
                        ORDER BY c.overall_rating DESC;
                    ";

                    using (var command =
                        new SqliteCommand(sql, connection))
                    {
                        string searchText = SearchBox.Text ?? "";

                        command.Parameters.AddWithValue("@search", "%" + searchText + "%");
                        command.Parameters.AddWithValue("@categoryId", (object)_selectedCategoryId ?? DBNull.Value);
                        command.Parameters.AddWithValue("@minRating", (object)_minRating ?? DBNull.Value);
                        command.Parameters.AddWithValue("@maxRating", (object)_maxRating ?? DBNull.Value);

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

                                    LogoImage = LoadFittedLogo(Convert.ToInt32(reader["company_id"]))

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

        private void CompListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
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

        private ImageSource LoadFittedLogo(int companyId)
        {
            string[] extensions = { "png", "jpg", "jpeg" };

            foreach (string extension in extensions)
            {
                try
                {
                    string path = $"/Res/Логотипы/{companyId}.{extension}";
                    Uri uri = new Uri(path, UriKind.Relative);

                    var resource = Application.GetResourceStream(uri);

                    if (resource == null)
                        continue;

                    using (resource.Stream)
                    {
                        BitmapFrame frame = BitmapFrame.Create(
                            resource.Stream,
                            BitmapCreateOptions.PreservePixelFormat,
                            BitmapCacheOption.OnLoad);

                        FormatConvertedBitmap bitmap = new FormatConvertedBitmap(
                            frame,
                            PixelFormats.Bgra32,
                            null,
                            0);

                        int width = bitmap.PixelWidth;
                        int height = bitmap.PixelHeight;
                        int stride = width * 4;

                        byte[] pixels = new byte[height * stride];
                        bitmap.CopyPixels(pixels, stride, 0);

                        int minX = width;
                        int minY = height;
                        int maxX = -1;
                        int maxY = -1;

                        for (int y = 0; y < height; y++)
                        {
                            for (int x = 0; x < width; x++)
                            {
                                byte alpha = pixels[y * stride + x * 4 + 3];

                                if (alpha > 10)
                                {
                                    minX = Math.Min(minX, x);
                                    minY = Math.Min(minY, y);
                                    maxX = Math.Max(maxX, x);
                                    maxY = Math.Max(maxY, y);
                                }
                            }
                        }

                        if (maxX < minX || maxY < minY)
                            return bitmap;

                        int cropWidth = maxX - minX + 1;
                        int cropHeight = maxY - minY + 1;

                        CroppedBitmap cropped = new CroppedBitmap(
                            bitmap,
                            new Int32Rect(minX, minY, cropWidth, cropHeight));

                        cropped.Freeze();
                        return cropped;
                    }
                }
                catch
                {
                    
                }
            }

            return null;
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
        public ImageSource LogoImage { get; set; }

    }
    public class CompanyCategory
    {
        public int CategoryId { get; set; }
        public string Name { get; set; }
    }
}
