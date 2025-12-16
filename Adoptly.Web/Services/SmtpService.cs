using Adoptly.Web.Models;
using Microsoft.Extensions.Options;

namespace Adoptly.Web.Services;

public class SmtpService
{
    private readonly SmtpConfig _smtpConfig;

    public SmtpService(IOptions<SmtpConfig> smtpConfig)
    {
        _smtpConfig = smtpConfig.Value;
    }

    public async Task SendEmailAsync(string to, string subject, string html)
    {
        // 🔕 SMTP deshabilitado en entorno de desarrollo
        // Esto evita bloqueos al hacer login o register

        await Task.CompletedTask;
    }
}
