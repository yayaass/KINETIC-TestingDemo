namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IEmailService
    {
        // sends one HTML email. It never throws: if sending fails, the problem is only written to the log,
        // so a broken email setting can never break an order.
        Task SendAsync(string toEmail, string toName, string subject, string htmlBody);
    }
}
