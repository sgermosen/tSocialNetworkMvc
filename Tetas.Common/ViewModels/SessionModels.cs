namespace Tetas.Common.ViewModels
{
    using System.ComponentModel.DataAnnotations;

    public class SessionModel
    {
        public string AccessToken { get; set; }

        public int ExpiresIn { get; set; }

        public string RefreshToken { get; set; }

        public AccountPage Account { get; set; }

        public JoinAnswer Joined { get; set; }
    }

    public class JoinAnswer
    {
        public JoinStatus Status { get; set; }

        public long GroupId { get; set; }

        public string GroupName { get; set; }

        public string Message { get; set; }
    }

    public class RefreshForm
    {
        [Required(ErrorMessage = "Tu sesión terminó. Entra otra vez.")]
        public string RefreshToken { get; set; }
    }

    public class ZonedHoursForm : OfficeHoursForm
    {
        [StringLength(64)]
        public string TimeZoneId { get; set; }
    }

    public class SiteModel
    {
        public string Name { get; set; }

        public string Url { get; set; }

        public string ContactEmail { get; set; }

        public bool CanSendMail { get; set; }

        public bool Community { get; set; }

        public bool PhoneNotices { get; set; }
    }

    public class TicketModel
    {
        public string Url { get; set; }
    }
}
