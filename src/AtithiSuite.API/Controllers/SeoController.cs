using System.Globalization;
using System.Xml.Linq;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class SeoController : ControllerBase
{
    private const int DefaultPageSize = 100;
    private const int DefaultMaxHotels = 5000;
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private readonly ICustomerBookingService _customerBookingService;
    private readonly IConfiguration _configuration;

    public SeoController(ICustomerBookingService customerBookingService, IConfiguration configuration)
    {
        _customerBookingService = customerBookingService;
        _configuration = configuration;
    }

    [HttpGet("/robots.txt")]
    [Produces("text/plain")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public IActionResult Robots()
    {
        var siteUrl = SiteUrl();
        var disallowAll = _configuration.GetValue<bool>("Seo:DisallowAll");
        var lines = new List<string> { "User-agent: *" };

        if (disallowAll)
        {
            lines.Add("Disallow: /");
        }
        else
        {
            lines.AddRange([
                "Allow: /",
                "Disallow: /admin/",
                "Disallow: /owner/",
                "Disallow: /auth/",
                "Disallow: /account/",
                "Disallow: /bookings/",
                "Disallow: /booking-search"
            ]);
        }

        lines.Add(string.Empty);
        lines.Add($"Sitemap: {siteUrl}/sitemap.xml");
        return Content(string.Join('\n', lines), "text/plain; charset=utf-8");
    }

    [HttpGet("/sitemap.xml")]
    [Produces("application/xml")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken)
    {
        var siteUrl = SiteUrl();
        var generatedOn = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var urls = new List<SitemapUrl>
        {
            new("/", generatedOn, "daily", "1.0"),
            new("/accommodation", generatedOn, "daily", "0.9"),
            new("/gallery", generatedOn, "weekly", "0.7"),
            new("/contact", generatedOn, "monthly", "0.6")
        };

        await AddPublicHotelUrlsAsync(urls, generatedOn, cancellationToken);

        var uniqueUrls = urls
            .GroupBy(url => url.Path, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        var document = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(SitemapNamespace + "urlset",
                uniqueUrls.Select(url => new XElement(SitemapNamespace + "url",
                    new XElement(SitemapNamespace + "loc", AbsoluteUrl(siteUrl, url.Path)),
                    new XElement(SitemapNamespace + "lastmod", url.LastModified),
                    new XElement(SitemapNamespace + "changefreq", url.ChangeFrequency),
                    new XElement(SitemapNamespace + "priority", url.Priority)))));

        return Content(document.ToString(SaveOptions.DisableFormatting), "application/xml; charset=utf-8");
    }

    private async Task AddPublicHotelUrlsAsync(List<SitemapUrl> urls, string generatedOn, CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(_configuration.GetValue<int?>("Seo:SitemapPageSize") ?? DefaultPageSize, 1, 200);
        var maxHotels = Math.Max(1, _configuration.GetValue<int?>("Seo:SitemapMaxHotels") ?? DefaultMaxHotels);
        var page = 1;
        var loaded = 0;

        while (loaded < maxHotels)
        {
            var result = await _customerBookingService.SearchPublicHotelsAsync(new PublicHotelSearchQuery
            {
                Page = page,
                PageSize = pageSize
            }, cancellationToken);

            if (result.Items.Count == 0)
            {
                return;
            }

            foreach (var hotel in result.Items)
            {
                if (loaded >= maxHotels)
                {
                    return;
                }

                loaded++;
                var hotelPath = HotelPath(hotel);
                urls.Add(new SitemapUrl(hotelPath, generatedOn, "daily", "0.8"));

                var detail = await _customerBookingService.GetPublicHotelAsync(hotel.HotelId, cancellationToken);
                foreach (var room in detail.RoomTypes)
                {
                    urls.Add(new SitemapUrl(RoomPath(room), generatedOn, "daily", "0.7"));
                }
            }

            if (page * pageSize >= result.TotalCount)
            {
                return;
            }

            page++;
        }
    }

    private string SiteUrl()
    {
        var configured = _configuration["Seo:SiteUrl"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim().TrimEnd('/');
        }

        var request = HttpContext.Request;
        return $"{request.Scheme}://{request.Host}{request.PathBase}".TrimEnd('/');
    }

    private static string HotelPath(PublicHotelSummaryDto hotel)
    {
        var slug = SlugOrFallback(hotel.Slug, hotel.HotelName, "hotel");
        return $"/hotels/{slug}--{hotel.HotelId:D}";
    }

    private static string RoomPath(PublicRoomTypeDto room)
    {
        var slug = SlugOrFallback(room.Slug, room.RoomTypeName, room.RoomTypeId.ToString("D"));
        return $"/accommodation/{slug}";
    }

    private static string SlugOrFallback(string? slug, string? name, string fallback)
    {
        var value = !string.IsNullOrWhiteSpace(slug) ? slug : StableSlug(name);
        value = string.IsNullOrWhiteSpace(value) ? fallback : value;
        return Uri.EscapeDataString(value.Trim().ToLowerInvariant());
    }

    private static string StableSlug(string? value)
    {
        var normalized = new string((value ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : '-')
            .ToArray());

        while (normalized.Contains("--", StringComparison.Ordinal))
        {
            normalized = normalized.Replace("--", "-", StringComparison.Ordinal);
        }

        return normalized.Trim('-');
    }

    private static string AbsoluteUrl(string siteUrl, string path)
    {
        var normalizedPath = path.StartsWith('/') ? path : $"/{path}";
        return $"{siteUrl}{normalizedPath}";
    }

    private sealed record SitemapUrl(string Path, string LastModified, string ChangeFrequency, string Priority);
}
