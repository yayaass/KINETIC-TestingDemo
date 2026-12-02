namespace AccessoriesStore.Models
{
    // Filled from appsettings.json (section "EmailSettings") and from User Secrets.
    public class EmailSettings
    {
        // false = no emails are sent at all (handy while testing)
        public bool Enabled { get; set; }

        public string Host { get; set; }
        public int Port { get; set; }

        // the Gmail address that sends the emails, and its 16-character App Password
        public string UserName { get; set; }
        public string Password { get; set; }

        // the name the customer sees as the sender, for example "Kinetic"
        public string FromName { get; set; }
    }
}
