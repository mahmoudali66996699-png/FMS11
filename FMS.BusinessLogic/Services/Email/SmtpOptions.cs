using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.Services.Email;

public class SmtpOptions
{
    [Required(ErrorMessage = "Smtp:Host is required")]
    public string Host { get; set; } = null!;

    [Range(1, 65535, ErrorMessage = "Smtp:Port must be a valid port number")]
    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string? Username { get; set; }

    public string? Password { get; set; }

    [Required(ErrorMessage = "Smtp:FromAddress is required")]
    [EmailAddress(ErrorMessage = "Smtp:FromAddress must be a valid email address")]
    public string FromAddress { get; set; } = null!;

    public string FromName { get; set; } = "FMS";
}
