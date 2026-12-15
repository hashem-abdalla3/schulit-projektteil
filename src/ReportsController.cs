using System.Text.RegularExpressions;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QRCoder;
using SchulIT.Mvp.Data;
using SchulIT.Mvp.Models;

namespace SchulIT.Mvp.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(AppDbContext db) : Controller
{
    [HttpGet("/")]
    public IActionResult Home() => RedirectToAction(nameof(Create));

    [HttpGet("/melden")]
    public IActionResult Create([FromQuery(Name = "raum")] string? room)
    {
        var value = IsRoomValid(room) ? room!.Trim().ToUpperInvariant() : "";
        return View(new ReportInput { Room = value });
    }

    [HttpPost("/melden")]
    [EnableRateLimiting("reports")]
    public async Task<IActionResult> Create(ReportInput input)
    {
        if (!ModelState.IsValid) return View(input);

        db.Incidents.Add(new Incident
        {
            Room = input.Room.Trim().ToUpperInvariant(),
            ReporterName = input.ReporterName.Trim(),
            ReporterEmail = input.ReporterEmail.Trim().ToLowerInvariant(),
            Category = input.Category!.Value,
            Description = input.Description.Trim()
        });
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Success));
    }

    [HttpGet("/erfolg")]
    public IActionResult Success() => View();

    [HttpGet("/qr")]
    public IActionResult Qr([FromQuery(Name = "raum")] string? room)
    {
        if (!IsRoomValid(room)) return BadRequest();

        // localhost zeigt auf dem Handy auf das Handy selbst. Deshalb die aktuelle
        // WLAN-Adresse verwenden; sie wird bei jedem QR-Aufruf neu ermittelt.
        var address = HttpContext.Connection.LocalIpAddress;
        if (address?.IsIPv4MappedToIPv6 == true) address = address.MapToIPv4();
        if (address is null || IPAddress.IsLoopback(address)) address = FindLanAddress();
        if (address is null)
            return BadRequest("Keine eindeutige WLAN-Adresse gefunden. Diese Seite über die WLAN-Adresse des Laptops öffnen.");

        var url = new UriBuilder(Request.Scheme, address.ToString(), HttpContext.Connection.LocalPort)
        {
            Path = Request.PathBase + "/melden",
            Query = "raum=" + Uri.EscapeDataString(room!.Trim().ToUpperInvariant())
        }.Uri.AbsoluteUri;
        using var data = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(8);
        return File(png, "image/png");
    }

    private static IPAddress? FindLanAddress()
    {
        var adapters = NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
                adapter.GetIPProperties().GatewayAddresses.Any(gateway =>
                    gateway.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !gateway.Address.Equals(IPAddress.Any))).ToArray();
        var wifi = adapters.Where(adapter => adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211).ToArray();
        var addresses = (wifi.Length > 0 ? wifi : adapters)
            .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
            .Select(entry => entry.Address)
            .Where(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
            .Distinct().ToArray();
        // Bei mehreren Netzen keinen möglicherweise falschen Link erzeugen.
        return addresses.Length == 1 ? addresses[0] : null;
    }

    private static bool IsRoomValid(string? room) =>
        !string.IsNullOrWhiteSpace(room) &&
        Regex.IsMatch(room.Trim(), @"\A[A-Za-z0-9ÄÖÜäöüß][A-Za-z0-9ÄÖÜäöüß. /_-]{0,19}\z");
}
