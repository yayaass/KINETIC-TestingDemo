namespace AccessoriesStore.Models
{
    public static class Brand
    {
        // Change these to your brand's real details whenever you like
        public static string Name { get; set; } = "KINETIC";
        public static string Tagline { get; set; } = "Everyday signature accessories crafted in small runs.";
        public static string Announcement { get; set; } = "Cash on delivery available across all Egypt governorates";
        public static string Email { get; set; } = "support@kineticaccessories.com";
        public static string WhatsApp { get; set; } = "201000000000"; // Digits only, no plus sign
        public static string InstagramUrl { get; set; } = "https://instagram.com";
        public static string TiktokUrl { get; set; } = "https://tiktok.com";
        public static string FacebookUrl { get; set; } = "https://facebook.com";
        // TEST MODE: the card tab at checkout is a fake payment. Set this to false before the real launch.
        
        public static bool CardPaymentEnabled { get; set; } = false;

        // false = the header shows the brand name as plain text (KINETIC)
        // true  = the header shows the logo image again
        public static bool UseLogoImage { get; set; } = false;
    }
}