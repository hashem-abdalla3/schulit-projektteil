using System.Security.Claims;
using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SchulIT.Mvp.Data;
using SchulIT.Mvp.Models;

namespace SchulIT.Mvp.Controllers;

[Authorize]
[Route("admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminController(
    AppDbContext db,
    IPasswordHasher<AdminUser> hasher,
    IConfiguration configuration,
    ILogger<AdminController> logger) : Controller
{
    // Gleichzeitige Klicks werden nacheinander verarbeitet, damit keine doppelten Mails entstehen.
    private static readonly SemaphoreSlim StatusLock = new(1, 1);

    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login() => View(new LoginInput());

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);

        var normalized = input.UserName.Trim().ToUpperInvariant();
        var user = await db.AdminUsers.SingleOrDefaultAsync(x => x.NormalizedUserName == normalized);
        var valid = user is not null && hasher.VerifyHashedPassword(
            user, user.PasswordHash, input.Password) != PasswordVerificationResult.Failed;

        if (!valid)
        {
            ModelState.AddModelError("", "Anmeldung nicht möglich.");
            input.Password = "";
            return View(input);
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, user!.UserName)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, IncidentStatus? status)
    {
        var search = (q ?? "").Trim();
        if (search.Length > 100) search = search[..100];

        var query = db.Incidents.AsNoTracking();
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);
        if (search.Length > 0)
            query = query.Where(x => x.Room.Contains(search) ||
                x.ReporterName.Contains(search) ||
                x.ReporterEmail.Contains(search) ||
                x.Description.Contains(search));

        var model = new DashboardViewModel
        {
            Incidents = await query.OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync(),
            Search = search,
            Status = status,
            TotalCount = await db.Incidents.CountAsync(),
            OpenCount = await db.Incidents.CountAsync(x => x.Status == IncidentStatus.Open),
            InProgressCount = await db.Incidents.CountAsync(x => x.Status == IncidentStatus.InProgress),
            DoneCount = await db.Incidents.CountAsync(x => x.Status == IncidentStatus.Done)
        };
        return View(model);
    }

    [HttpPost("status")]
    public async Task<IActionResult> Status(StatusInput input)
    {
        if (!ModelState.IsValid) return BadRequest();
        await StatusLock.WaitAsync(HttpContext.RequestAborted);
        try
        {
            var incident = await db.Incidents.FindAsync(input.Id);
            if (incident is null) return NotFound();

            incident.Status = input.Status!.Value;
            await db.SaveChangesAsync();
            TempData["Success"] = "Status gespeichert.";

            if (incident.Status == IncidentStatus.Done)
            {
                TempData.Remove("Success");
                if (string.IsNullOrWhiteSpace(incident.ReporterEmail))
                    TempData["Warning"] = "Status gespeichert. Diese Meldung hat keine E-Mail-Adresse.";
                else if (incident.NotificationSentAtUtc.HasValue)
                    TempData["Success"] = "Status gespeichert. Die E-Mail wurde bereits an den Mailserver übergeben.";
                else
                {
                    // Auch bei bereits erledigten Meldungen wird ein fehlgeschlagener Versand erneut versucht.
                    var error = await SendCompletionEmailAsync(incident);
                    if (error is null)
                    {
                        incident.NotificationSentAtUtc = DateTime.UtcNow;
                        await db.SaveChangesAsync();
                        TempData["Success"] = "Status gespeichert. E-Mail an den Mailserver übergeben.";
                    }
                    else
                        TempData["Warning"] = $"Status gespeichert. {error} Zum Wiederholen Erledigt lassen und erneut Speichern drücken.";
                }
            }
            return RedirectToAction(nameof(Index));
        }
        finally { StatusLock.Release(); }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private async Task<string?> SendCompletionEmailAsync(Incident incident)
    {
        var section = configuration.GetSection("Email");
        var host = section["Host"];
        var userName = section["UserName"];
        var password = section["Password"];
        if (!section.GetValue("Enabled", false) ||
            string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(userName) ||
            string.IsNullOrWhiteSpace(password))
            return "E-Mail ist noch nicht vollständig eingerichtet.";

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            var name = WebUtility.HtmlEncode(incident.ReporterName);
            var room = WebUtility.HtmlEncode(incident.Room);
            var description = WebUtility.HtmlEncode(incident.Description);
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("SchulIT", userName));
            message.To.Add(MailboxAddress.Parse(incident.ReporterEmail));
            message.Subject = $"✅ IT-Störung erledigt – Raum {incident.Room}";
            message.Body = new BodyBuilder
            {
                HtmlBody = $$"""
                    <div style="font-family:Arial,sans-serif;background:#f3f6fa;padding:28px;color:#182230">
                      <div style="max-width:600px;margin:auto;background:white;border-radius:14px;overflow:hidden;border:1px solid #d9e2ec">
                        <div style="background:#175cd3;color:white;padding:22px 28px"><b style="font-size:22px">SchulIT</b></div>
                        <div style="padding:28px">
                          <div style="font-size:42px">✅</div>
                          <h1 style="font-size:24px;margin:10px 0">Die Störung wurde erledigt</h1>
                          <p>Hallo {{name}},</p>
                          <p>deine IT-Meldung wurde erfolgreich abgeschlossen.</p>
                          <div style="background:#f5f8fc;border-radius:10px;padding:16px;margin:22px 0">
                            <b>Raum:</b> {{room}}<br><br>
                            <b>Kategorie:</b> {{incident.Category.Label()}}<br><br>
                            <b>Problem:</b><br>{{description}}
                          </div>
                          <p style="color:#617185">Viele Grüße<br><b>SchulIT-Team</b></p>
                        </div>
                      </div>
                    </div>
                    """
            }.ToMessageBody();

            var port = section.GetValue("Port", 465);
            var security = !section.GetValue("UseSsl", true)
                ? SecureSocketOptions.None
                : port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            using var client = new SmtpClient { Timeout = 10000 };
            await client.ConnectAsync(host, port, security, timeout.Token);
            await client.AuthenticateAsync(userName, password, timeout.Token);
            await client.SendAsync(message, timeout.Token);
            await client.DisconnectAsync(true, timeout.Token);
            return null;
        }
        catch (Exception) when (timeout.IsCancellationRequested)
        {
            logger.LogWarning("Zeitüberschreitung beim E-Mail-Versand für Meldung {IncidentId}.", incident.Id);
            return "Keine rechtzeitige Antwort vom Mailserver. Die Netzwerkverbindung prüfen.";
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "E-Mail für Meldung {IncidentId} konnte nicht gesendet werden.", incident.Id);
            return "E-Mail konnte nicht gesendet werden. Gmail-Zugang und Netzwerk prüfen.";
        }
    }
}
