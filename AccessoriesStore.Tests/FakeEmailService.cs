using AccessoriesStore.Data.Services.Interfaces;

namespace AccessoriesStore.Tests
{
    // Takes the place of the real email service, so no email ever leaves the test.
    public class FakeEmailService : IEmailService
    {
        public List<string> Subjects { get; } = new List<string>();

        public Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            Subjects.Add(subject);
            return Task.CompletedTask;
        }
    }
}