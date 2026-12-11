
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LoyalUp
{
    /// <summary>
    /// Страница репутации компании.
    /// </summary>
    public partial class DataCompPage : Page
    {
        private readonly int _companyId;

        public DataCompPage() : this(1) { }

        public DataCompPage(int companyId)
        {
            InitializeComponent();
            _companyId = companyId;
            Loaded += (s, e) => LoadAll();
        }

        private void LoadAll()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    LoadCompany(conn);
                    LoadPrograms(conn);
                    LoadReviews(conn);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные компании:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Компания
        private void LoadCompany(SqliteConnection conn)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT c.name, c.legal_name, c.size_class, c.description,
                           c.pros, c.cons, c.overall_rating, cat.name
                    FROM Companies c
                    JOIN Categories cat ON cat.category_id = c.category_id
                    WHERE c.company_id = $id";
                cmd.Parameters.AddWithValue("$id", _companyId);

                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                    {
                        MessageBox.Show("Компания не найдена.");
                        return;
                    }

                    string name = Str(r, 0);
                    string legal = Str(r, 1);
                    CompanyLogoImage.Source = LoadFittedLogo(_companyId);

                    FullNameText.Text = string.IsNullOrWhiteSpace(legal) ? name : legal;
                    SizeText.Text = string.IsNullOrEmpty(Str(r, 2)) ? "" : "Компания: " + Str(r, 2).ToLower();
                    DescriptionText.Text = Str(r, 3);
                    ProsText.Text = Str(r, 4);
                    ConsText.Text = Str(r, 5);
                    CategoryText.Text = Str(r, 7);

                    if (r.IsDBNull(6))
                    {
                        RatingText.Text = "—/10";
                        RatingBadge.Background = RatingBrushFor(null);
                    }
                    else
                    {
                        double rating = Convert.ToDouble(r.GetValue(6));
                        RatingText.Text = rating.ToString("0.0") + "/10";
                        RatingBadge.Background = RatingBrushFor(rating);
                    }
                }
            }
        }

        // Программы лояльности
        private void LoadPrograms(SqliteConnection conn)
        {
            var list = new List<ProgramItem>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT program_name, conditions, benefit, source_checked
                    FROM LoyaltyPrograms
                    WHERE company_id = $id
                    ORDER BY program_id";
                cmd.Parameters.AddWithValue("$id", _companyId);

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new ProgramItem
                        {
                            ProgramName = Str(r, 0),
                            Conditions = Str(r, 1),
                            Benefit = Str(r, 2),
                            SourceChecked = Str(r, 3)
                        });
                    }
                }
            }

            ProgramsList.ItemsSource = list;
            NoProgramsText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // Комментарии
        private void LoadReviews(SqliteConnection conn)
        {
            var list = new List<ReviewItem>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT author, rating, review_text
                    FROM Reviews
                    WHERE company_id = $id
                    ORDER BY review_id DESC";
                cmd.Parameters.AddWithValue("$id", _companyId);

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int rating = r.GetInt32(1);

                        list.Add(new ReviewItem
                        {
                            Author = Str(r, 0),
                            RatingText = rating + "/10",
                            RatingBrush = RatingBrushFor(rating),
                            ReviewText = Str(r, 2)
                        });
                    }
                }
            }

            ReviewsList.ItemsSource = list;
            ReviewsTitle.Text = "Комментарии (" + list.Count + ")";
            NoReviewsText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // Вспомогательные методы
        private static string Str(SqliteDataReader r, int i)
        {
            return r.IsDBNull(i) ? "" : r.GetString(i);
        }

        private static Brush RatingBrushFor(double? rating)
        {
            if (rating == null) return new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF));
            if (rating >= 7.5) return new SolidColorBrush(Color.FromRgb(0x05, 0x96, 0x69));
            if (rating >= 5) return new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06));
            return new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));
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

        // Модели
        private class ProgramItem
        {
            public string ProgramName { get; set; }
            public string Conditions { get; set; }
            public string Benefit { get; set; }
            public string SourceChecked { get; set; }
        }

        private class ReviewItem
        {
            public string Author { get; set; }
            public string RatingText { get; set; }
            public Brush RatingBrush { get; set; }
            public string ReviewText { get; set; }
        }

        private void Btn_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new ListCompPage());
        }
    }
}
