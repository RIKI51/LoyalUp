namespace LoyalUp
{
    public partial class LoyaltyDBEntities
    {
        private static LoyaltyDBEntities _context;

        public static LoyaltyDBEntities GetContext()
        {
            if (_context == null)
                _context = new LoyaltyDBEntities();
            return _context;
        }
    }

    // Дополнительные свойства для карточки компании
    public partial class Companies
    {
        public string RatingText => overall_rating.HasValue ? overall_rating.Value.ToString("0.0") : "—";
        public string Initial => string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpper();
    }
}