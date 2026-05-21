using System.Text.Json;
using System.Text.RegularExpressions;
using AtithiSuite.Application.DTOs.ThemeMaster;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IThemeMasterService
{
    Task<ThemeLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<ThemePagedResult<ThemeListItemDto>> GetThemesAsync(ThemeListQuery query, CancellationToken cancellationToken = default);
    Task<ThemeDetailDto?> GetThemeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ThemeDetailDto> CreateThemeAsync(UpsertThemeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateThemeAsync(Guid id, UpsertThemeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteThemeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ChangeThemeStatusAsync(Guid id, ThemeStatusRequest request, CancellationToken cancellationToken = default);
    Task<bool> SelectCurrentThemeAsync(Guid id, Guid? selectedBy = null, CancellationToken cancellationToken = default);
    Task<CurrentThemeDto> GetCurrentThemeAsync(CancellationToken cancellationToken = default);
    Task<CurrentThemeDto?> GetThemePreviewAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ThemeAssetUploadResultDto> UploadAssetAsync(Guid id, string assetKey, Stream stream, string fileName, string contentType, long sizeBytes, CancellationToken cancellationToken = default);
}

public sealed partial class ThemeMasterService : IThemeMasterService
{
    private const int CurrentThemeSelectionId = 1;
    private const long MaxAssetBytes = 2 * 1024 * 1024;
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] FontFamilies = ["Raleway", "Arial", "Verdana", "Tahoma", "Trebuchet MS", "Georgia"];
    private static readonly string[] FontWeights = ["300", "400", "500", "600", "700", "800"];
    private static readonly string[] FontSizes = ["10", "11", "12", "13", "14", "15", "16", "18", "20", "24", "30"];
    private static readonly string[] SupportedContentTypes = ["image/png", "image/jpeg", "image/jpg", "image/gif", "image/webp", "image/x-icon", "image/vnd.microsoft.icon"];
    private static readonly HashSet<string> AssetKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "site.background.image",
        "site.logo",
        "branding.favicon",
        "tile.clients.background",
        "tile.accounts.background",
        "tile.privileges.background",
        "tile.devices.background",
        "tile.reports.background",
        "tile.roles.background",
        "tile.administration.background",
        "tile.appearance.background",
        "tile.tools.background",
        "tile.payroll.background",
        "tile.auditLog.background",
        "tile.help.background"
    };

    private static readonly ThemeSettingDefinition[] SettingDefinitions =
    [
        new(1, "site.background.color", "Color", "Site background color", "Header", "#E0E0E0"),
        new(2, "site.background.image", "Asset", "Site background image", "Header", null),
        new(3, "site.logo", "Asset", "Site logo", "Header", "/assets/brand/atithi-logo-hz.png"),
        new(4, "header.background.color", "Color", "Header background color", "Header", "#062c55"),
        new(5, "header.font", "FontGroup", "Header font style", "Header", FontGroup("Raleway", "18", "400", "#ffffff")),
        new(6, "menu.background.color", "Color", "Menu background color", "Navigation", "#E0E0E0"),
        new(7, "menu.font", "FontGroup", "Menu font style", "Navigation", FontGroup("Raleway", "14", "400", "#606060")),
        new(8, "submenu.background.color", "Color", "Submenu background color", "Navigation", "#F3F3F3"),
        new(9, "submenu.font", "FontGroup", "Submenu font style", "Navigation", FontGroup("Raleway", "13", "400", "#606060")),
        new(10, "tile.clients.background", "TileBackground", "Clients tile background", "Dashboard Tiles", "#88C69C"),
        new(11, "tile.accounts.background", "TileBackground", "Accounts tile background", "Dashboard Tiles", "#008EC4"),
        new(12, "tile.privileges.background", "TileBackground", "Privileges tile background", "Dashboard Tiles", "#8FA9C8"),
        new(13, "tile.devices.background", "TileBackground", "Devices tile background", "Dashboard Tiles", "#0069B4"),
        new(14, "tile.reports.background", "TileBackground", "Reports tile background", "Dashboard Tiles", "#7E91AA"),
        new(15, "tile.roles.background", "TileBackground", "Roles tile background", "Dashboard Tiles", "#89C69C"),
        new(16, "tile.administration.background", "TileBackground", "Administration tile background", "Dashboard Tiles", "#374A59"),
        new(17, "tile.appearance.background", "TileBackground", "Appearance tile background", "Dashboard Tiles", "#5B91A5"),
        new(18, "tile.tools.background", "TileBackground", "Tools tile background", "Dashboard Tiles", "#F44336"),
        new(19, "tile.payroll.background", "TileBackground", "Payroll tile background", "Dashboard Tiles", "#F27C22"),
        new(20, "tile.auditLog.background", "TileBackground", "Audit Log tile background", "Dashboard Tiles", "#E73EA7"),
        new(21, "tile.help.background", "TileBackground", "Help tile background", "Dashboard Tiles", "#F05A28"),
        new(22, "form.header.font", "FontGroup", "Form header font style", "Forms", FontGroup("Raleway", "18", "600", "#ffffff")),
        new(23, "form.label.font", "FontGroup", "Form label font style", "Forms", FontGroup("Raleway", "14", "400", "#000000")),
        new(24, "form.control.font", "FontGroup", "Form control font style", "Forms", FontGroup("Raleway", "13", "400", "#282422")),
        new(25, "form.control.background.color", "Color", "Form control background color", "Forms", "#ffffff"),
        new(26, "form.control.border.color", "Color", "Form control border color", "Forms", "#A9A9A9"),
        new(27, "grid.header.background.color", "Color", "Grid header background color", "Grid", "#062c55"),
        new(28, "grid.footer.background.color", "Color", "Grid footer background color", "Grid", "#062c55"),
        new(29, "grid.row.background.color", "Color", "Grid row background color", "Grid", "#EEEEEE"),
        new(30, "grid.rowAlternate.background.color", "Color", "Grid alternate row background color", "Grid", "#E0E0E0"),
        new(31, "branding.favicon", "Asset", "Title image or favicon", "Branding", "/favicon.ico"),
        new(32, "branding.titleText", "Text", "Browser or application title text", "Branding", "Atithi Suite"),
        new(33, "accent.primary.color", "Color", "Primary accent color", "Application Frame", "#0b5e92"),
        new(34, "accent.secondary.color", "Color", "Secondary accent color", "Application Frame", "#d9a441"),
        new(35, "accent.border.color", "Color", "Accent border color", "Application Frame", "#b98422"),
        new(36, "app.screen.background.color", "Color", "Screen background color", "Application Frame", "#eef2f6"),
        new(37, "app.panel.background.color", "Color", "Panel background color", "Application Frame", "#ffffff"),
        new(38, "app.panel.border.color", "Color", "Panel border color", "Application Frame", "#c8d6e3"),
        new(39, "app.panel.shadow.color", "Color", "Panel shadow color", "Application Frame", "#000000"),
        new(40, "app.text.color", "Color", "Application text color", "Application Frame", "#0b2038"),
        new(41, "app.mutedText.color", "Color", "Muted text color", "Application Frame", "#606060"),
        new(42, "app.link.color", "Color", "Link text color", "Application Frame", "#0069a8"),
        new(43, "app.focusRing.color", "Color", "Focus ring color", "Application Frame", "#00bbcb"),
        new(44, "app.divider.color", "Color", "Divider color", "Application Frame", "#dbe5ee"),
        new(45, "header.background.start.color", "Color", "Header gradient start color", "Header", "#062c55"),
        new(46, "header.background.end.color", "Color", "Header gradient end color", "Header", "#062c55"),
        new(47, "header.border.color", "Color", "Header bottom accent color", "Header", "#b98422"),
        new(48, "header.action.hover.background.color", "Color", "Header action hover background color", "Header", "#0b3c70"),
        new(49, "header.action.text.color", "Color", "Header action text color", "Header", "#ffffff"),
        new(50, "sidebar.background.color", "Color", "Sidebar background color", "Navigation", "#E0E0E0"),
        new(51, "sidebar.rail.background.color", "Color", "Sidebar rail background color", "Navigation", "#d4d9df"),
        new(52, "sidebar.nested.background.color", "Color", "Sidebar nested background color", "Navigation", "#F3F3F3"),
        new(53, "sidebar.text.color", "Color", "Sidebar text color", "Navigation", "#606060"),
        new(54, "sidebar.hover.background.color", "Color", "Sidebar hover background color", "Navigation", "#edf3f8"),
        new(55, "sidebar.hover.text.color", "Color", "Sidebar hover text color", "Navigation", "#005f8f"),
        new(56, "sidebar.active.background.color", "Color", "Sidebar active background color", "Navigation", "#f8fbfd"),
        new(57, "sidebar.active.text.color", "Color", "Sidebar active text color", "Navigation", "#005f8f"),
        new(58, "sidebar.accent.color", "Color", "Sidebar accent color", "Navigation", "#60bfbf"),
        new(59, "sidebar.border.color", "Color", "Sidebar border color", "Navigation", "#d1d1d1"),
        new(60, "sidebar.badge.background.color", "Color", "Sidebar badge background color", "Navigation", "#0b5e92"),
        new(61, "sidebar.badge.text.color", "Color", "Sidebar badge text color", "Navigation", "#ffffff"),
        new(62, "tab.background.color", "Color", "Tab background color", "Tabs", "#eef4f8"),
        new(63, "tab.active.background.color", "Color", "Active tab background color", "Tabs", "#ffffff"),
        new(64, "tab.text.color", "Color", "Tab text color", "Tabs", "#4f6176"),
        new(65, "tab.active.text.color", "Color", "Active tab text color", "Tabs", "#005f8f"),
        new(66, "tab.border.color", "Color", "Tab border color", "Tabs", "#d1dce7"),
        new(67, "tab.accent.color", "Color", "Tab accent color", "Tabs", "#b98422"),
        new(68, "page.title.font", "FontGroup", "Page title font style", "Typography", FontGroup("Raleway", "20", "600", "#0b2038")),
        new(69, "section.title.font", "FontGroup", "Section title font style", "Typography", FontGroup("Raleway", "16", "600", "#0b2038")),
        new(70, "body.font", "FontGroup", "Body font style", "Typography", FontGroup("Raleway", "14", "400", "#0b2038")),
        new(71, "toolbar.label.font", "FontGroup", "Toolbar label font style", "Typography", FontGroup("Raleway", "12", "400", "#606060")),
        new(72, "grid.cell.font", "FontGroup", "Grid cell font style", "Typography", FontGroup("Raleway", "13", "400", "#18324f")),
        new(73, "button.font", "FontGroup", "Button font style", "Typography", FontGroup("Raleway", "13", "700", "#ffffff")),
        new(74, "badge.font", "FontGroup", "Badge and chip font style", "Typography", FontGroup("Raleway", "12", "600", "#0b2038")),
        new(75, "form.control.text.color", "Color", "Form control text color", "Forms", "#111827"),
        new(76, "form.control.placeholder.color", "Color", "Form control placeholder color", "Forms", "#333333"),
        new(77, "form.control.focus.border.color", "Color", "Form control focus border color", "Forms", "#00bbcb"),
        new(78, "form.control.focus.ring.color", "Color", "Form control focus ring color", "Forms", "#b3eef3"),
        new(79, "form.control.disabled.background.color", "Color", "Disabled control background color", "Forms", "#f1f5f9"),
        new(80, "form.control.disabled.text.color", "Color", "Disabled control text color", "Forms", "#8794a3"),
        new(81, "form.control.invalid.border.color", "Color", "Invalid control border color", "Forms", "#b00020"),
        new(82, "form.control.invalid.background.color", "Color", "Invalid control background color", "Forms", "#fff2f4"),
        new(83, "form.control.invalid.text.color", "Color", "Invalid control text color", "Forms", "#7f0017"),
        new(84, "form.required.color", "Color", "Required field indicator color", "Forms", "#b00020"),
        new(85, "checkbox.accent.color", "Color", "Checkbox and radio accent color", "Forms", "#062c55"),
        new(86, "button.primary.background.color", "Color", "Primary button background color", "Buttons", "#0b5e92"),
        new(87, "button.primary.text.color", "Color", "Primary button text color", "Buttons", "#ffffff"),
        new(88, "button.primary.border.color", "Color", "Primary button border color", "Buttons", "#0b5e92"),
        new(89, "button.primary.hover.background.color", "Color", "Primary button hover background color", "Buttons", "#074a76"),
        new(90, "button.secondary.background.color", "Color", "Secondary button background color", "Buttons", "#0b5e92"),
        new(91, "button.secondary.text.color", "Color", "Secondary button text color", "Buttons", "#ffffff"),
        new(92, "button.secondary.border.color", "Color", "Secondary button border color", "Buttons", "#b98422"),
        new(93, "button.ghost.background.color", "Color", "Ghost button background color", "Buttons", "#ffffff"),
        new(94, "button.ghost.text.color", "Color", "Ghost button text color", "Buttons", "#062c55"),
        new(95, "button.danger.background.color", "Color", "Danger button background color", "Buttons", "#b00020"),
        new(96, "button.danger.text.color", "Color", "Danger button text color", "Buttons", "#ffffff"),
        new(97, "button.link.text.color", "Color", "Link action text color", "Buttons", "#0069a8"),
        new(98, "button.disabled.background.color", "Color", "Disabled button background color", "Buttons", "#cbd5e1"),
        new(99, "button.disabled.text.color", "Color", "Disabled button text color", "Buttons", "#64748b"),
        new(100, "button.bottomAccent.color", "Color", "Button bottom accent color", "Buttons", "#b98422"),
        new(101, "grid.headerAlternate.background.color", "Color", "Grid alternate header background color", "Grid", "#dfeaf3"),
        new(102, "grid.header.text.color", "Color", "Grid header text color", "Grid", "#062c55"),
        new(103, "grid.footer.text.color", "Color", "Grid footer text color", "Grid", "#062c55"),
        new(104, "grid.rowHover.background.color", "Color", "Grid row hover background color", "Grid", "#edf6fb"),
        new(105, "grid.rowSelected.background.color", "Color", "Grid selected row background color", "Grid", "#f1f7ff"),
        new(106, "grid.cell.text.color", "Color", "Grid cell text color", "Grid", "#18324f"),
        new(107, "grid.border.color", "Color", "Grid border color", "Grid", "#c8d6e3"),
        new(108, "grid.sortIcon.color", "Color", "Grid sort icon color", "Grid", "#062c55"),
        new(109, "grid.action.text.color", "Color", "Grid action text color", "Grid", "#0069a8"),
        new(110, "grid.action.danger.text.color", "Color", "Grid danger action text color", "Grid", "#b00020"),
        new(111, "card.background.color", "Color", "Card background color", "Cards and Modals", "#ffffff"),
        new(112, "card.border.color", "Color", "Card border color", "Cards and Modals", "#d2dee9"),
        new(113, "card.text.color", "Color", "Card text color", "Cards and Modals", "#0b2038"),
        new(114, "card.mutedText.color", "Color", "Card muted text color", "Cards and Modals", "#606060"),
        new(115, "card.header.background.color", "Color", "Card header background color", "Cards and Modals", "#f8fafc"),
        new(116, "card.header.text.color", "Color", "Card header text color", "Cards and Modals", "#0b2038"),
        new(117, "modal.backdrop.color", "Color", "Modal backdrop color", "Cards and Modals", "#000000"),
        new(118, "modal.background.color", "Color", "Modal background color", "Cards and Modals", "#eef2f6"),
        new(119, "modal.border.color", "Color", "Modal border color", "Cards and Modals", "#062c55"),
        new(120, "modal.header.background.color", "Color", "Modal header background color", "Cards and Modals", "#062c55"),
        new(121, "modal.header.text.color", "Color", "Modal header text color", "Cards and Modals", "#ffffff"),
        new(122, "modal.footer.background.color", "Color", "Modal footer background color", "Cards and Modals", "#eef2f6"),
        new(123, "drawer.background.color", "Color", "Drawer background color", "Cards and Modals", "#ffffff"),
        new(124, "drawer.header.background.color", "Color", "Drawer header background color", "Cards and Modals", "#062c55"),
        new(125, "drawer.header.text.color", "Color", "Drawer header text color", "Cards and Modals", "#ffffff"),
        new(126, "actionBar.background.color", "Color", "Action bar background color", "Cards and Modals", "#f8fafc"),
        new(127, "actionBar.border.color", "Color", "Action bar border color", "Cards and Modals", "#dbe5ee"),
        new(128, "alert.info.background.color", "Color", "Info alert background color", "Alerts and Status", "#e8f4ff"),
        new(129, "alert.info.text.color", "Color", "Info alert text color", "Alerts and Status", "#0f3d5f"),
        new(130, "alert.info.border.color", "Color", "Info alert border color", "Alerts and Status", "#9dccf0"),
        new(131, "alert.success.background.color", "Color", "Success alert background color", "Alerts and Status", "#e8f7ee"),
        new(132, "alert.success.text.color", "Color", "Success alert text color", "Alerts and Status", "#17633a"),
        new(133, "alert.success.border.color", "Color", "Success alert border color", "Alerts and Status", "#9fd8b6"),
        new(134, "alert.warning.background.color", "Color", "Warning alert background color", "Alerts and Status", "#fff6db"),
        new(135, "alert.warning.text.color", "Color", "Warning alert text color", "Alerts and Status", "#7a4d00"),
        new(136, "alert.warning.border.color", "Color", "Warning alert border color", "Alerts and Status", "#e8c46c"),
        new(137, "alert.error.background.color", "Color", "Error alert background color", "Alerts and Status", "#fff2f4"),
        new(138, "alert.error.text.color", "Color", "Error alert text color", "Alerts and Status", "#7f0017"),
        new(139, "alert.error.border.color", "Color", "Error alert border color", "Alerts and Status", "#f0bbc5"),
        new(140, "toast.background.color", "Color", "Toast background color", "Alerts and Status", "#ffffff"),
        new(141, "toast.text.color", "Color", "Toast text color", "Alerts and Status", "#111827"),
        new(142, "toast.border.color", "Color", "Toast border color", "Alerts and Status", "#8794a3"),
        new(143, "emptyState.background.color", "Color", "Empty state background color", "Alerts and Status", "#ffffff"),
        new(144, "emptyState.text.color", "Color", "Empty state text color", "Alerts and Status", "#606060"),
        new(145, "loading.spinner.color", "Color", "Loading spinner color", "Alerts and Status", "#0b5e92"),
        new(146, "skeleton.background.color", "Color", "Skeleton loading background color", "Alerts and Status", "#e2e8f0"),
        new(147, "status.active.background.color", "Color", "Active status background color", "Status Badges", "#e8f7ee"),
        new(148, "status.active.text.color", "Color", "Active status text color", "Status Badges", "#17633a"),
        new(149, "status.active.border.color", "Color", "Active status border color", "Status Badges", "#9fd8b6"),
        new(150, "status.inactive.background.color", "Color", "Inactive status background color", "Status Badges", "#f1f5f9"),
        new(151, "status.inactive.text.color", "Color", "Inactive status text color", "Status Badges", "#475569"),
        new(152, "status.inactive.border.color", "Color", "Inactive status border color", "Status Badges", "#cbd5e1"),
        new(153, "status.success.background.color", "Color", "Success status background color", "Status Badges", "#e8f7ee"),
        new(154, "status.success.text.color", "Color", "Success status text color", "Status Badges", "#17633a"),
        new(155, "status.success.border.color", "Color", "Success status border color", "Status Badges", "#9fd8b6"),
        new(156, "status.warning.background.color", "Color", "Warning status background color", "Status Badges", "#fff6db"),
        new(157, "status.warning.text.color", "Color", "Warning status text color", "Status Badges", "#7a4d00"),
        new(158, "status.warning.border.color", "Color", "Warning status border color", "Status Badges", "#e8c46c"),
        new(159, "status.danger.background.color", "Color", "Danger status background color", "Status Badges", "#fff2f4"),
        new(160, "status.danger.text.color", "Color", "Danger status text color", "Status Badges", "#7f0017"),
        new(161, "status.danger.border.color", "Color", "Danger status border color", "Status Badges", "#f0bbc5"),
        new(162, "status.info.background.color", "Color", "Info status background color", "Status Badges", "#e8f4ff"),
        new(163, "status.info.text.color", "Color", "Info status text color", "Status Badges", "#0f3d5f"),
        new(164, "status.info.border.color", "Color", "Info status border color", "Status Badges", "#9dccf0"),
        new(165, "status.neutral.background.color", "Color", "Neutral status background color", "Status Badges", "#f8fafc"),
        new(166, "status.neutral.text.color", "Color", "Neutral status text color", "Status Badges", "#334155"),
        new(167, "status.neutral.border.color", "Color", "Neutral status border color", "Status Badges", "#d2dee9"),
        new(168, "dashboard.kpi.background.color", "Color", "Dashboard KPI background color", "Dashboards and Reports", "#ffffff"),
        new(169, "dashboard.kpi.border.color", "Color", "Dashboard KPI border color", "Dashboards and Reports", "#d2dee9"),
        new(170, "dashboard.kpi.text.color", "Color", "Dashboard KPI text color", "Dashboards and Reports", "#0b2038"),
        new(171, "dashboard.kpi.mutedText.color", "Color", "Dashboard KPI muted text color", "Dashboards and Reports", "#606060"),
        new(172, "dashboard.kpi.accent.color", "Color", "Dashboard KPI accent color", "Dashboards and Reports", "#0b5e92"),
        new(173, "dashboard.chart.primary.color", "Color", "Dashboard chart primary color", "Dashboards and Reports", "#0b5e92"),
        new(174, "dashboard.chart.secondary.color", "Color", "Dashboard chart secondary color", "Dashboards and Reports", "#d9a441"),
        new(175, "dashboard.chart.success.color", "Color", "Dashboard chart success color", "Dashboards and Reports", "#17633a"),
        new(176, "dashboard.chart.warning.color", "Color", "Dashboard chart warning color", "Dashboards and Reports", "#b98422"),
        new(177, "dashboard.chart.danger.color", "Color", "Dashboard chart danger color", "Dashboards and Reports", "#b00020"),
        new(178, "dashboard.chart.track.color", "Color", "Dashboard chart track color", "Dashboards and Reports", "#e2e8f0"),
        new(179, "report.toolbar.background.color", "Color", "Report toolbar background color", "Dashboards and Reports", "#f8fafc"),
        new(180, "report.table.header.background.color", "Color", "Report table header background color", "Dashboards and Reports", "#eaf2f8"),
        new(181, "planner.toolbar.background.color", "Color", "Planner toolbar background color", "Booking Planner", "#f8fafc"),
        new(182, "planner.calendar.header.background.color", "Color", "Planner calendar header background color", "Booking Planner", "#eaf2f8"),
        new(183, "planner.calendar.cell.background.color", "Color", "Planner calendar cell background color", "Booking Planner", "#ffffff"),
        new(184, "planner.calendar.cellMuted.background.color", "Color", "Planner muted calendar cell background color", "Booking Planner", "#f1f5f9"),
        new(185, "planner.calendar.cellToday.border.color", "Color", "Planner today cell border color", "Booking Planner", "#0b5e92"),
        new(186, "planner.booking.confirmed.color", "Color", "Confirmed booking color", "Booking Planner", "#17633a"),
        new(187, "planner.booking.tentative.color", "Color", "Tentative booking color", "Booking Planner", "#b98422"),
        new(188, "planner.booking.checkedIn.color", "Color", "Checked-in booking color", "Booking Planner", "#0b5e92"),
        new(189, "planner.booking.cancelled.color", "Color", "Cancelled booking color", "Booking Planner", "#b00020"),
        new(190, "planner.block.maintenance.color", "Color", "Planner maintenance block color", "Booking Planner", "#7a4d00"),
        new(191, "planner.block.outOfService.color", "Color", "Planner out-of-service block color", "Booking Planner", "#64748b"),
        new(192, "planner.room.available.color", "Color", "Available room color", "Booking Planner", "#e8f7ee"),
        new(193, "planner.room.occupied.color", "Color", "Occupied room color", "Booking Planner", "#e8f4ff"),
        new(194, "planner.room.dirty.color", "Color", "Dirty room color", "Booking Planner", "#fff6db"),
        new(195, "planner.room.clean.color", "Color", "Clean room color", "Booking Planner", "#e8f7ee")
    ];

    private static readonly Dictionary<string, ThemeSettingDefinition> DefinitionsByKey =
        SettingDefinitions.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);

    private readonly IThemeMasterRepository _repo;
    private readonly IConfiguration _config;
    private readonly ILogger<ThemeMasterService> _logger;

    public ThemeMasterService(IThemeMasterRepository repo, IConfiguration config, ILogger<ThemeMasterService> logger)
    {
        _repo = repo;
        _config = config;
        _logger = logger;
    }

    public Task<ThemeLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new ThemeLookupsDto
        {
            Statuses = Statuses,
            FontFamilies = FontFamilies,
            FontWeights = FontWeights,
            FontSizes = FontSizes,
            SettingGuidance = SettingDefinitions.Select(x => new ThemeSettingGuidanceDto
            {
                Number = x.Number,
                Key = x.Key,
                Label = x.Label,
                Group = x.Group,
                Type = x.Type,
                DefaultValue = x.DefaultValue
            }).ToList()
        });

    public async Task<ThemePagedResult<ThemeListItemDto>> GetThemesAsync(ThemeListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _repo.Themes.Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            rows = rows.Where(x => x.ThemeName.ToLower().Contains(search) || x.Id.ToString().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            rows = rows.Where(x => x.Status == status);
        }

        rows = ApplySort(rows, query.Sort);
        var currentThemeId = await GetCurrentThemeIdAsync(cancellationToken);
        var page = Math.Max(1, query.Page);
        var requestedSize = query.PageSize ?? query.Size;
        var size = Math.Clamp(requestedSize <= 0 ? 20 : requestedSize, 1, 100);
        var total = await rows.CountAsync(cancellationToken);
        var items = await rows
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ThemeListItemDto
            {
                Id = x.Id,
                ThemeName = x.ThemeName,
                Status = x.Status,
                IsCurrent = currentThemeId.HasValue && x.Id == currentThemeId.Value,
                ModifiedOnUtc = x.ModifiedOnUtc
            })
            .ToListAsync(cancellationToken);

        return new ThemePagedResult<ThemeListItemDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<ThemeDetailDto?> GetThemeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes
            .Include(x => x.Settings)
            .Include(x => x.Assets)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return null;
        return await ToDetailDtoAsync(theme, cancellationToken);
    }

    public async Task<ThemeDetailDto> CreateThemeAsync(UpsertThemeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateThemeRequest(request);
        var name = request.ThemeName!.Trim();
        var normalizedName = NormalizeThemeName(name);
        if (await DuplicateThemeNameExistsAsync(null, normalizedName, cancellationToken))
        {
            throw ThemeMasterConflictException.For("themeName", $"Theme name '{name}' already exists.");
        }

        var theme = new Theme
        {
            Id = Guid.NewGuid(),
            ThemeName = name,
            NormalizedThemeName = normalizedName,
            Status = NormalizeChoice(request.Status, Statuses, "status"),
            CreatedOnUtc = DateTime.UtcNow
        };
        foreach (var setting in BuildSettings(theme.Id, request.Settings))
        {
            theme.Settings.Add(setting);
        }

        _repo.AddTheme(theme);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} created", theme.ThemeName);
        return await ToDetailDtoAsync(theme, cancellationToken);
    }

    public async Task<bool> UpdateThemeAsync(Guid id, UpsertThemeRequest request, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes
            .Include(x => x.Settings)
            .Include(x => x.Assets)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;

        ValidateThemeRequest(request);
        var name = request.ThemeName!.Trim();
        var normalizedName = NormalizeThemeName(name);
        if (await DuplicateThemeNameExistsAsync(id, normalizedName, cancellationToken))
        {
            throw ThemeMasterConflictException.For("themeName", $"Theme name '{name}' already exists.");
        }

        var status = NormalizeChoice(request.Status, Statuses, "status");
        if (status == "Inactive" && await IsCurrentThemeAsync(id, cancellationToken))
        {
            throw ThemeMasterConflictException.For("status", "Current theme cannot be deactivated. Select another active theme first.");
        }

        theme.ThemeName = name;
        theme.NormalizedThemeName = normalizedName;
        theme.Status = status;
        theme.ModifiedOnUtc = DateTime.UtcNow;

        ApplySettings(theme, request.Settings);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} updated", theme.ThemeName);
        return true;
    }

    public async Task<bool> DeleteThemeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;
        if (await IsCurrentThemeAsync(id, cancellationToken))
        {
            throw ThemeMasterConflictException.For("theme", "Current theme cannot be deleted. Select another active theme first.");
        }

        theme.IsDeleted = true;
        theme.Status = "Inactive";
        theme.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} soft deleted", theme.ThemeName);
        return true;
    }

    public async Task<bool> ChangeThemeStatusAsync(Guid id, ThemeStatusRequest request, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;
        var status = NormalizeChoice(request.Status, Statuses, "status");
        if (status == "Inactive" && await IsCurrentThemeAsync(id, cancellationToken))
        {
            throw ThemeMasterConflictException.For("status", "Current theme cannot be deactivated. Select another active theme first.");
        }

        theme.Status = status;
        theme.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} status changed to {Status}", theme.ThemeName, status);
        return true;
    }

    public async Task<bool> SelectCurrentThemeAsync(Guid id, Guid? selectedBy = null, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;
        if (theme.Status != "Active")
        {
            throw ThemeMasterConflictException.For("theme", "Inactive themes cannot be selected as current.");
        }

        var selection = await _repo.CurrentThemeSelections.FirstOrDefaultAsync(x => x.Id == CurrentThemeSelectionId, cancellationToken);
        if (selection is null)
        {
            _repo.AddCurrentThemeSelection(new CurrentThemeSelection
            {
                Id = CurrentThemeSelectionId,
                ThemeId = id,
                SelectedBy = selectedBy,
                SelectedOnUtc = DateTime.UtcNow
            });
        }
        else
        {
            selection.ThemeId = id;
            selection.SelectedBy = selectedBy;
            selection.SelectedOnUtc = DateTime.UtcNow;
        }

        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} selected as current", theme.ThemeName);
        return true;
    }

    public async Task<CurrentThemeDto> GetCurrentThemeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var currentThemeId = await GetCurrentThemeIdAsync(cancellationToken);
            if (!currentThemeId.HasValue) return BuildDefaultCurrentTheme();

            var theme = await _repo.Themes
                .Include(x => x.Settings)
                .Include(x => x.Assets)
                .FirstOrDefaultAsync(x => x.Id == currentThemeId.Value && !x.IsDeleted && x.Status == "Active", cancellationToken);
            return theme is null ? BuildDefaultCurrentTheme() : BuildCurrentTheme(theme);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogWarning(ex, "Current theme lookup was cancelled. Returning the default theme.");
            return BuildDefaultCurrentTheme();
        }
    }

    public async Task<CurrentThemeDto?> GetThemePreviewAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes
            .Include(x => x.Settings)
            .Include(x => x.Assets)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        return theme is null ? null : BuildCurrentTheme(theme);
    }

    public async Task<ThemeAssetUploadResultDto> UploadAssetAsync(Guid id, string assetKey, Stream stream, string fileName, string contentType, long sizeBytes, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null)
        {
            throw ThemeMasterValidationException.For("theme", "Theme is required.");
        }

        ValidateAsset(assetKey, fileName, contentType, sizeBytes);
        var extension = NormalizeExtension(Path.GetExtension(fileName), contentType);
        var safeKey = InvalidFileNameCharsRegex().Replace(assetKey, "-");
        var storedFileName = $"{id:N}-{safeKey}-{Guid.NewGuid():N}{extension}";
        var root = GetAssetRootPath();
        Directory.CreateDirectory(root);
        var fullPath = Path.Combine(root, storedFileName);

        await using (var fileStream = File.Create(fullPath))
        {
            await stream.CopyToAsync(fileStream, cancellationToken);
        }

        var publicPath = GetAssetPublicPath();
        var asset = new ThemeVisualAsset
        {
            Id = Guid.NewGuid(),
            ThemeId = id,
            AssetKey = assetKey,
            FileName = storedFileName,
            OriginalFileName = Path.GetFileName(fileName),
            ContentType = contentType,
            PublicUrl = $"{publicPath.TrimEnd('/')}/{storedFileName}",
            SizeBytes = sizeBytes,
            CreatedOnUtc = DateTime.UtcNow
        };
        _repo.AddThemeVisualAsset(asset);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme asset {AssetKey} uploaded for theme {ThemeId}", assetKey, id);

        return new ThemeAssetUploadResultDto
        {
            Key = asset.AssetKey,
            FileName = asset.FileName,
            OriginalFileName = asset.OriginalFileName,
            PublicUrl = asset.PublicUrl,
            ContentType = asset.ContentType,
            SizeBytes = asset.SizeBytes
        };
    }

    private async Task<ThemeDetailDto> ToDetailDtoAsync(Theme theme, CancellationToken cancellationToken)
    {
        var currentThemeId = await GetCurrentThemeIdAsync(cancellationToken);
        var settings = BuildSettingDtos(theme.Settings);
        return new ThemeDetailDto
        {
            Id = theme.Id,
            ThemeName = theme.ThemeName,
            Status = theme.Status,
            IsCurrent = currentThemeId.HasValue && theme.Id == currentThemeId.Value,
            ModifiedOnUtc = theme.ModifiedOnUtc,
            Settings = settings,
            Assets = theme.Assets
                .OrderBy(x => x.AssetKey)
                .ThenByDescending(x => x.CreatedOnUtc)
                .Select(ToAssetDto)
                .ToList()
        };
    }

    private static List<ThemeSettingDto> BuildSettingDtos(IEnumerable<ThemeSetting> settings)
    {
        var values = settings
            .GroupBy(x => x.SettingKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(s => s.Id).First().SettingValue, StringComparer.OrdinalIgnoreCase);

        return SettingDefinitions.Select(def => new ThemeSettingDto
        {
            Key = def.Key,
            Type = def.Type,
            Label = def.Label,
            Group = def.Group,
            DisplayOrder = def.Number,
            Value = values.TryGetValue(def.Key, out var value) ? value : def.DefaultValue
        }).ToList();
    }

    private static ThemeAssetDto ToAssetDto(ThemeVisualAsset asset) => new()
    {
        Key = asset.AssetKey,
        FileName = asset.FileName,
        OriginalFileName = asset.OriginalFileName,
        PublicUrl = asset.PublicUrl,
        ContentType = asset.ContentType,
        SizeBytes = asset.SizeBytes
    };

    private static IEnumerable<ThemeSetting> BuildSettings(Guid themeId, IReadOnlyList<ThemeSettingValueDto>? requestedSettings)
    {
        var requested = requestedSettings?
            .GroupBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.Last().Value, StringComparer.OrdinalIgnoreCase)
            ?? [];

        foreach (var incomingKey in requested.Keys)
        {
            if (!DefinitionsByKey.ContainsKey(incomingKey))
            {
                throw ThemeMasterValidationException.For("settings", $"Unsupported theme setting '{incomingKey}'.");
            }
        }

        foreach (var definition in SettingDefinitions)
        {
            var value = requested.TryGetValue(definition.Key, out var requestedValue)
                ? requestedValue
                : definition.DefaultValue;
            value = ValidateSettingValue(definition, value);
            yield return new ThemeSetting
            {
                Id = Guid.NewGuid(),
                ThemeId = themeId,
                SettingKey = definition.Key,
                SettingType = definition.Type,
                SettingValue = value,
                DisplayOrder = definition.Number,
                GroupName = definition.Group
            };
        }
    }

    private static void ApplySettings(Theme theme, IReadOnlyList<ThemeSettingValueDto>? requestedSettings)
    {
        var existing = theme.Settings
            .GroupBy(x => x.SettingKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(setting => setting.Id).First(), StringComparer.OrdinalIgnoreCase);

        foreach (var next in BuildSettings(theme.Id, requestedSettings))
        {
            if (existing.TryGetValue(next.SettingKey, out var current))
            {
                current.SettingType = next.SettingType;
                current.SettingValue = next.SettingValue;
                current.DisplayOrder = next.DisplayOrder;
                current.GroupName = next.GroupName;
            }
            else
            {
                theme.Settings.Add(next);
            }
        }
    }

    private static string? ValidateSettingValue(ThemeSettingDefinition definition, string? value)
    {
        value = TrimToNull(value) ?? definition.DefaultValue;
        if (value is null) return null;

        return definition.Type switch
        {
            "Color" => ValidateColor(definition.Key, value),
            "TileBackground" => ValidateTileBackground(definition.Key, value),
            "FontGroup" => ValidateFontGroup(definition.Key, value),
            "Text" => ValidateTitleText(value),
            "Asset" => value,
            _ => value
        };
    }

    private static string ValidateColor(string key, string value)
    {
        value = value.Trim();
        if (!HexColorRegex().IsMatch(value))
        {
            throw ThemeMasterValidationException.For(key, $"{key} must be a valid hex color.");
        }
        return value;
    }

    private static string ValidateTileBackground(string key, string value)
    {
        value = value.Trim();
        if (value.StartsWith('#')) return ValidateColor(key, value);
        if (Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out _)) return value;
        throw ThemeMasterValidationException.For(key, $"{key} must be a valid hex color or asset URL.");
    }

    private static string ValidateFontGroup(string key, string value)
    {
        try
        {
            var font = JsonSerializer.Deserialize<ThemeFontSetting>(value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ThemeFontSetting();
            var family = NormalizeChoice(font.Family, FontFamilies, key);
            var size = NormalizeChoice(font.Size, FontSizes, key);
            var weight = NormalizeChoice(font.Weight, FontWeights, key);
            var color = ValidateColor(key, font.Color ?? "#000000");
            return JsonSerializer.Serialize(new ThemeFontSetting(family, size, weight, color));
        }
        catch (JsonException)
        {
            throw ThemeMasterValidationException.For(key, $"{key} must be a valid font setting.");
        }
    }

    private static string ValidateTitleText(string value)
    {
        value = value.Trim();
        if (value.Length > 120)
        {
            throw ThemeMasterValidationException.For("branding.titleText", "Title text must be 120 characters or fewer.");
        }
        return value.Length == 0 ? "Atithi Suite" : value;
    }

    private static void ValidateThemeRequest(UpsertThemeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ThemeName))
        {
            throw ThemeMasterValidationException.For("themeName", "Theme name is required.");
        }
        if (request.ThemeName.Trim().Length > 80)
        {
            throw ThemeMasterValidationException.For("themeName", "Theme name must be 80 characters or fewer.");
        }
        NormalizeChoice(request.Status, Statuses, "status");
    }

    private static void ValidateAsset(string assetKey, string fileName, string contentType, long sizeBytes)
    {
        if (!AssetKeys.Contains(assetKey))
        {
            throw ThemeMasterValidationException.For("assetKey", $"Unsupported theme asset '{assetKey}'.");
        }
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw ThemeMasterValidationException.For("file", "File is required.");
        }
        if (sizeBytes <= 0)
        {
            throw ThemeMasterValidationException.For("file", "File is required.");
        }
        if (sizeBytes > MaxAssetBytes)
        {
            throw ThemeMasterValidationException.For("file", "Theme asset must be 2 MB or smaller.");
        }
        if (!SupportedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            throw ThemeMasterValidationException.For("file", "Only image files are allowed.");
        }
    }

    private async Task<bool> DuplicateThemeNameExistsAsync(Guid? currentId, string normalizedName, CancellationToken cancellationToken) =>
        await _repo.Themes.AnyAsync(x =>
            !x.IsDeleted &&
            x.NormalizedThemeName == normalizedName &&
            (!currentId.HasValue || x.Id != currentId.Value),
            cancellationToken);

    private async Task<Guid?> GetCurrentThemeIdAsync(CancellationToken cancellationToken) =>
        await _repo.CurrentThemeSelections
            .Where(x => x.Id == CurrentThemeSelectionId)
            .Select(x => (Guid?)x.ThemeId)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<bool> IsCurrentThemeAsync(Guid id, CancellationToken cancellationToken) =>
        await _repo.CurrentThemeSelections.AnyAsync(x => x.Id == CurrentThemeSelectionId && x.ThemeId == id, cancellationToken);

    private CurrentThemeDto BuildCurrentTheme(Theme theme)
    {
        var settings = BuildSettingDtos(theme.Settings).ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
        var latestAssets = theme.Assets
            .GroupBy(x => x.AssetKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(asset => asset.CreatedOnUtc).First().PublicUrl, StringComparer.OrdinalIgnoreCase);

        string? value(string key) => settings.TryGetValue(key, out var setting) ? setting : DefinitionsByKey[key].DefaultValue;
        string? asset(string key)
        {
            if (latestAssets.TryGetValue(key, out var url)) return url;
            var setting = value(key);
            return string.IsNullOrWhiteSpace(setting) ? null : setting;
        }

        var cssVariables = BuildCssVariables(settings);
        var tileBackgrounds = BuildTileBackgrounds(settings, latestAssets);
        return new CurrentThemeDto
        {
            Id = theme.Id,
            ThemeName = theme.ThemeName,
            TitleText = value("branding.titleText") ?? "Atithi Suite",
            CssVariables = cssVariables,
            Assets = new ThemeCurrentAssetsDto
            {
                SiteLogoUrl = asset("site.logo"),
                SiteBackgroundImageUrl = asset("site.background.image"),
                FaviconUrl = asset("branding.favicon")
            },
            TileBackgrounds = tileBackgrounds
        };
    }

    private static CurrentThemeDto BuildDefaultCurrentTheme()
    {
        var settings = SettingDefinitions.ToDictionary(x => x.Key, x => x.DefaultValue, StringComparer.OrdinalIgnoreCase);
        return new CurrentThemeDto
        {
            ThemeName = "Default",
            TitleText = settings["branding.titleText"] ?? "Atithi Suite",
            CssVariables = BuildCssVariables(settings),
            Assets = new ThemeCurrentAssetsDto
            {
                SiteLogoUrl = settings["site.logo"],
                SiteBackgroundImageUrl = settings["site.background.image"],
                FaviconUrl = settings["branding.favicon"]
            },
            TileBackgrounds = BuildTileBackgrounds(settings, new Dictionary<string, string>())
        };
    }

    private static Dictionary<string, string> BuildCssVariables(IReadOnlyDictionary<string, string?> settings)
    {
        string get(string key) => settings.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value!
            : DefinitionsByKey[key].DefaultValue ?? string.Empty;
        var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void add(string variableName, string settingKey) => variables[variableName] = get(settingKey);

        foreach (var definition in SettingDefinitions.Where(x => x.Type is "Color" or "TileBackground"))
        {
            var value = get(definition.Key);
            if (!string.IsNullOrWhiteSpace(value) && value.StartsWith('#'))
            {
                variables[$"--atithi-setting-{ToCssVariableSuffix(definition.Key)}"] = value;
            }
        }

        add("--atithi-site-background-color", "site.background.color");
        add("--atithi-screen-background-color", "app.screen.background.color");
        add("--atithi-panel-background-color", "app.panel.background.color");
        add("--atithi-panel-border-color", "app.panel.border.color");
        add("--atithi-panel-shadow-color", "app.panel.shadow.color");
        add("--atithi-text-color", "app.text.color");
        add("--atithi-muted-text-color", "app.mutedText.color");
        add("--atithi-link-color", "app.link.color");
        add("--atithi-focus-ring-color", "app.focusRing.color");
        add("--atithi-divider-color", "app.divider.color");
        add("--atithi-navy", "header.background.color");
        add("--atithi-navy-light", "header.background.start.color");
        add("--atithi-blue", "accent.primary.color");
        add("--atithi-gold", "accent.secondary.color");
        add("--atithi-gold-dark", "accent.border.color");

        add("--atithi-header-background-color", "header.background.color");
        add("--atithi-header-background-start-color", "header.background.start.color");
        add("--atithi-header-background-end-color", "header.background.end.color");
        add("--atithi-header-border-color", "header.border.color");
        add("--atithi-header-action-hover-background-color", "header.action.hover.background.color");
        add("--atithi-header-action-text-color", "header.action.text.color");

        add("--atithi-menu-background-color", "menu.background.color");
        add("--atithi-submenu-background-color", "submenu.background.color");
        add("--atithi-sidebar-background-color", "sidebar.background.color");
        add("--atithi-sidebar-rail-background-color", "sidebar.rail.background.color");
        add("--atithi-sidebar-nested-background-color", "sidebar.nested.background.color");
        add("--atithi-sidebar-text-color", "sidebar.text.color");
        add("--atithi-sidebar-hover-background-color", "sidebar.hover.background.color");
        add("--atithi-sidebar-hover-text-color", "sidebar.hover.text.color");
        add("--atithi-sidebar-active-background-color", "sidebar.active.background.color");
        add("--atithi-sidebar-active-text-color", "sidebar.active.text.color");
        add("--atithi-sidebar-accent-color", "sidebar.accent.color");
        add("--atithi-sidebar-border-color", "sidebar.border.color");
        add("--atithi-sidebar-badge-background-color", "sidebar.badge.background.color");
        add("--atithi-sidebar-badge-text-color", "sidebar.badge.text.color");

        add("--atithi-tab-background-color", "tab.background.color");
        add("--atithi-tab-active-background-color", "tab.active.background.color");
        add("--atithi-tab-text-color", "tab.text.color");
        add("--atithi-tab-active-text-color", "tab.active.text.color");
        add("--atithi-tab-border-color", "tab.border.color");
        add("--atithi-tab-accent-color", "tab.accent.color");

        add("--atithi-form-control-background-color", "form.control.background.color");
        add("--atithi-form-control-border-color", "form.control.border.color");
        add("--atithi-form-control-text-color", "form.control.text.color");
        add("--atithi-form-control-placeholder-color", "form.control.placeholder.color");
        add("--atithi-form-control-focus-border-color", "form.control.focus.border.color");
        add("--atithi-form-control-focus-ring-color", "form.control.focus.ring.color");
        add("--atithi-form-control-disabled-background-color", "form.control.disabled.background.color");
        add("--atithi-form-control-disabled-text-color", "form.control.disabled.text.color");
        add("--atithi-form-control-invalid-border-color", "form.control.invalid.border.color");
        add("--atithi-form-control-invalid-background-color", "form.control.invalid.background.color");
        add("--atithi-form-control-invalid-text-color", "form.control.invalid.text.color");
        add("--atithi-form-required-color", "form.required.color");
        add("--atithi-checkbox-accent-color", "checkbox.accent.color");

        add("--atithi-button-primary-background-color", "button.primary.background.color");
        add("--atithi-button-primary-text-color", "button.primary.text.color");
        add("--atithi-button-primary-border-color", "button.primary.border.color");
        add("--atithi-button-primary-hover-background-color", "button.primary.hover.background.color");
        add("--atithi-button-secondary-background-color", "button.secondary.background.color");
        add("--atithi-button-secondary-text-color", "button.secondary.text.color");
        add("--atithi-button-secondary-border-color", "button.secondary.border.color");
        add("--atithi-button-ghost-background-color", "button.ghost.background.color");
        add("--atithi-button-ghost-text-color", "button.ghost.text.color");
        add("--atithi-button-danger-background-color", "button.danger.background.color");
        add("--atithi-button-danger-text-color", "button.danger.text.color");
        add("--atithi-button-link-text-color", "button.link.text.color");
        add("--atithi-button-disabled-background-color", "button.disabled.background.color");
        add("--atithi-button-disabled-text-color", "button.disabled.text.color");
        add("--atithi-button-bottom-accent-color", "button.bottomAccent.color");
        add("--atithi-primary-action-color", "button.primary.background.color");
        add("--atithi-primary-action-dark-color", "button.primary.hover.background.color");

        add("--atithi-grid-header-background-color", "grid.header.background.color");
        add("--atithi-grid-header-alt-background-color", "grid.headerAlternate.background.color");
        add("--atithi-grid-header-font-color", "grid.header.text.color");
        add("--atithi-grid-footer-background-color", "grid.footer.background.color");
        add("--atithi-grid-footer-text-color", "grid.footer.text.color");
        add("--atithi-grid-row-background-color", "grid.row.background.color");
        add("--atithi-grid-row-alt-background-color", "grid.rowAlternate.background.color");
        add("--atithi-grid-row-hover-background-color", "grid.rowHover.background.color");
        add("--atithi-grid-row-selected-background-color", "grid.rowSelected.background.color");
        add("--atithi-grid-cell-text-color", "grid.cell.text.color");
        add("--atithi-grid-border-color", "grid.border.color");
        add("--atithi-grid-sort-icon-color", "grid.sortIcon.color");
        add("--atithi-grid-action-text-color", "grid.action.text.color");
        add("--atithi-grid-action-danger-text-color", "grid.action.danger.text.color");

        add("--atithi-card-background-color", "card.background.color");
        add("--atithi-card-border-color", "card.border.color");
        add("--atithi-card-text-color", "card.text.color");
        add("--atithi-card-muted-text-color", "card.mutedText.color");
        add("--atithi-card-header-background-color", "card.header.background.color");
        add("--atithi-card-header-text-color", "card.header.text.color");
        add("--atithi-modal-backdrop-color", "modal.backdrop.color");
        add("--atithi-modal-background-color", "modal.background.color");
        add("--atithi-modal-border-color", "modal.border.color");
        add("--atithi-modal-header-background-color", "modal.header.background.color");
        add("--atithi-modal-header-text-color", "modal.header.text.color");
        add("--atithi-modal-footer-background-color", "modal.footer.background.color");
        add("--atithi-drawer-background-color", "drawer.background.color");
        add("--atithi-drawer-header-background-color", "drawer.header.background.color");
        add("--atithi-drawer-header-text-color", "drawer.header.text.color");
        add("--atithi-action-bar-background-color", "actionBar.background.color");
        add("--atithi-action-bar-border-color", "actionBar.border.color");

        add("--atithi-toast-background-color", "toast.background.color");
        add("--atithi-toast-text-color", "toast.text.color");
        add("--atithi-toast-border-color", "toast.border.color");
        add("--atithi-empty-state-background-color", "emptyState.background.color");
        add("--atithi-empty-state-text-color", "emptyState.text.color");
        add("--atithi-loading-spinner-color", "loading.spinner.color");
        add("--atithi-skeleton-background-color", "skeleton.background.color");
        foreach (var tone in new[] { "info", "success", "warning", "error" })
        {
            add($"--atithi-alert-{tone}-background-color", $"alert.{tone}.background.color");
            add($"--atithi-alert-{tone}-text-color", $"alert.{tone}.text.color");
            add($"--atithi-alert-{tone}-border-color", $"alert.{tone}.border.color");
        }
        foreach (var tone in new[] { "active", "inactive", "success", "warning", "danger", "info", "neutral" })
        {
            add($"--atithi-status-{tone}-background-color", $"status.{tone}.background.color");
            add($"--atithi-status-{tone}-text-color", $"status.{tone}.text.color");
            add($"--atithi-status-{tone}-border-color", $"status.{tone}.border.color");
        }

        add("--atithi-dashboard-kpi-background-color", "dashboard.kpi.background.color");
        add("--atithi-dashboard-kpi-border-color", "dashboard.kpi.border.color");
        add("--atithi-dashboard-kpi-text-color", "dashboard.kpi.text.color");
        add("--atithi-dashboard-kpi-muted-text-color", "dashboard.kpi.mutedText.color");
        add("--atithi-dashboard-kpi-accent-color", "dashboard.kpi.accent.color");
        add("--atithi-dashboard-chart-primary-color", "dashboard.chart.primary.color");
        add("--atithi-dashboard-chart-secondary-color", "dashboard.chart.secondary.color");
        add("--atithi-dashboard-chart-success-color", "dashboard.chart.success.color");
        add("--atithi-dashboard-chart-warning-color", "dashboard.chart.warning.color");
        add("--atithi-dashboard-chart-danger-color", "dashboard.chart.danger.color");
        add("--atithi-dashboard-chart-track-color", "dashboard.chart.track.color");
        add("--atithi-report-toolbar-background-color", "report.toolbar.background.color");
        add("--atithi-report-table-header-background-color", "report.table.header.background.color");

        add("--atithi-planner-toolbar-background-color", "planner.toolbar.background.color");
        add("--atithi-planner-calendar-header-background-color", "planner.calendar.header.background.color");
        add("--atithi-planner-calendar-cell-background-color", "planner.calendar.cell.background.color");
        add("--atithi-planner-calendar-cell-muted-background-color", "planner.calendar.cellMuted.background.color");
        add("--atithi-planner-calendar-cell-today-border-color", "planner.calendar.cellToday.border.color");
        add("--atithi-planner-booking-confirmed-color", "planner.booking.confirmed.color");
        add("--atithi-planner-booking-tentative-color", "planner.booking.tentative.color");
        add("--atithi-planner-booking-checked-in-color", "planner.booking.checkedIn.color");
        add("--atithi-planner-booking-cancelled-color", "planner.booking.cancelled.color");
        add("--atithi-planner-block-maintenance-color", "planner.block.maintenance.color");
        add("--atithi-planner-block-out-of-service-color", "planner.block.outOfService.color");
        add("--atithi-planner-room-available-color", "planner.room.available.color");
        add("--atithi-planner-room-occupied-color", "planner.room.occupied.color");
        add("--atithi-planner-room-dirty-color", "planner.room.dirty.color");
        add("--atithi-planner-room-clean-color", "planner.room.clean.color");

        variables["--amenity-navy"] = variables["--atithi-grid-header-background-color"];
        variables["--amenity-navy-light"] = variables["--atithi-header-background-start-color"];
        variables["--amenity-gold"] = variables["--atithi-gold"];
        variables["--amenity-gold-dark"] = variables["--atithi-button-bottom-accent-color"];
        variables["--amenity-table-green"] = variables["--atithi-button-primary-background-color"];
        variables["--amenity-table-green-dark"] = variables["--atithi-button-primary-hover-background-color"];
        variables["--amenity-row-gray"] = variables["--atithi-grid-row-background-color"];
        variables["--amenity-row-gray-alt"] = variables["--atithi-grid-row-alt-background-color"];
        variables["--amenity-line"] = variables["--atithi-grid-border-color"];
        variables["--amenity-soft-line"] = variables["--atithi-divider-color"];

        variables["--app-primary-color"] = variables["--atithi-button-primary-background-color"];
        variables["--app-secondary-color"] = variables["--atithi-gold"];
        variables["--app-header-bg"] = variables["--atithi-header-background-color"];
        variables["--app-sidebar-bg"] = variables["--atithi-sidebar-background-color"];
        variables["--app-sidebar-text"] = variables["--atithi-sidebar-text-color"];
        variables["--app-border-color"] = variables["--atithi-divider-color"];
        variables["--app-surface-color"] = variables["--atithi-panel-background-color"];

        AddFontVariables(variables, "header", get("header.font"));
        AddFontVariables(variables, "menu", get("menu.font"));
        AddFontVariables(variables, "submenu", get("submenu.font"));
        AddFontVariables(variables, "form-header", get("form.header.font"));
        AddFontVariables(variables, "form-label", get("form.label.font"));
        AddFontVariables(variables, "form-control", get("form.control.font"));
        AddFontVariables(variables, "page-title", get("page.title.font"));
        AddFontVariables(variables, "section-title", get("section.title.font"));
        AddFontVariables(variables, "body", get("body.font"));
        AddFontVariables(variables, "toolbar-label", get("toolbar.label.font"));
        AddFontVariables(variables, "grid-cell", get("grid.cell.font"));
        AddFontVariables(variables, "button", get("button.font"));
        AddFontVariables(variables, "badge", get("badge.font"));
        variables["--app-header-text"] = variables["--atithi-header-font-color"];
        return variables;
    }

    private static string ToCssVariableSuffix(string key) =>
        Regex.Replace(key.Replace(".", "-"), "([a-z0-9])([A-Z])", "$1-$2").ToLowerInvariant();

    private static void AddFontVariables(IDictionary<string, string> variables, string prefix, string value)
    {
        try
        {
            var font = JsonSerializer.Deserialize<ThemeFontSetting>(value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ThemeFontSetting();
            variables[$"--atithi-{prefix}-font-family"] = font.Family ?? "Raleway";
            variables[$"--atithi-{prefix}-font-size"] = $"{font.Size ?? "14"}px";
            variables[$"--atithi-{prefix}-font-weight"] = font.Weight ?? "400";
            variables[$"--atithi-{prefix}-font-color"] = font.Color ?? "#000000";
        }
        catch (JsonException)
        {
            variables[$"--atithi-{prefix}-font-family"] = "Raleway";
            variables[$"--atithi-{prefix}-font-size"] = "14px";
            variables[$"--atithi-{prefix}-font-weight"] = "400";
            variables[$"--atithi-{prefix}-font-color"] = "#000000";
        }
    }

    private static Dictionary<string, TileBackgroundDto> BuildTileBackgrounds(IReadOnlyDictionary<string, string?> settings, IReadOnlyDictionary<string, string> assets)
    {
        var result = new Dictionary<string, TileBackgroundDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in SettingDefinitions.Where(x => x.Type == "TileBackground"))
        {
            var name = definition.Key.Replace("tile.", string.Empty).Replace(".background", string.Empty);
            assets.TryGetValue(definition.Key, out var imageUrl);
            settings.TryGetValue(definition.Key, out var raw);
            result[name] = new TileBackgroundDto
            {
                Color = raw?.StartsWith('#') == true ? raw : definition.DefaultValue,
                ImageUrl = imageUrl ?? (raw?.StartsWith('#') == false ? raw : null)
            };
        }
        return result;
    }

    private static IQueryable<Theme> ApplySort(IQueryable<Theme> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "id" => rows.OrderBy(x => x.Id),
            "name" or "themename" => rows.OrderBy(x => x.ThemeName),
            "status" => rows.OrderBy(x => x.Status).ThenBy(x => x.ThemeName),
            "modified" or "modifiedonutc" => rows.OrderByDescending(x => x.ModifiedOnUtc ?? x.CreatedOnUtc),
            _ => rows.OrderBy(x => x.ThemeName)
        };

    private string GetAssetRootPath()
    {
        var configured = _config["ThemeAssets:RootPath"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.IsPathRooted(configured) ? configured : Path.GetFullPath(configured);
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "theme-assets");
    }

    private string GetAssetPublicPath() => string.IsNullOrWhiteSpace(_config["ThemeAssets:RequestPath"])
        ? "/theme-assets"
        : _config["ThemeAssets:RequestPath"]!;

    private static string NormalizeThemeName(string value) => value.Trim().ToUpperInvariant();
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeExtension(string extension, string contentType)
    {
        extension = extension.ToLowerInvariant();
        if (extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".ico") return extension;
        return contentType.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => ".ico"
        };
    }

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw ThemeMasterValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }
        return normalized;
    }

    private static string FontGroup(string family, string size, string weight, string color) =>
        JsonSerializer.Serialize(new ThemeFontSetting(family, size, weight, color));

    [GeneratedRegex("^#(?:[0-9a-fA-F]{3}){1,2}$")]
    private static partial Regex HexColorRegex();

    [GeneratedRegex("[^a-zA-Z0-9_.-]")]
    private static partial Regex InvalidFileNameCharsRegex();

    private sealed record ThemeSettingDefinition(int Number, string Key, string Type, string Label, string Group, string? DefaultValue);

    private sealed record ThemeFontSetting(string? Family = "Raleway", string? Size = "14", string? Weight = "400", string? Color = "#000000");
}

public class ThemeMasterValidationException : Exception
{
    public ThemeMasterValidationException(Dictionary<string, string[]> errors, string message) : base(message) => Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static ThemeMasterValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class ThemeMasterConflictException : ThemeMasterValidationException
{
    private ThemeMasterConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new ThemeMasterConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
