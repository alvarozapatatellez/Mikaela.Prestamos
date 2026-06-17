namespace Mikaela.Prestamos.UI.Shared.Layout
{
    public static class NavMenuIconMapper
    {
        public static string Map(string? icon)
        {
            if (string.IsNullOrEmpty(icon))
                return MudBlazor.Icons.Material.Filled.Circle;

            return AvailableIcons.TryGetValue(icon, out var path) ? path : icon;
        }

        public static MudBlazor.Color MapColor(string? iconColor) => iconColor?.ToLowerInvariant() switch
        {
            "primary" => MudBlazor.Color.Primary,
            "secondary" => MudBlazor.Color.Secondary,
            "warning" => MudBlazor.Color.Warning,
            "error" => MudBlazor.Color.Error,
            "success" => MudBlazor.Color.Success,
            _ => MudBlazor.Color.Primary
        };

        private static readonly Dictionary<string, string> AvailableIcons = new()
        {
            ["Icons.Material.Filled.Home"] = MudBlazor.Icons.Material.Filled.Home,
            ["Icons.Material.Filled.Dashboard"] = MudBlazor.Icons.Material.Filled.Dashboard,
            ["Icons.Material.Filled.Settings"] = MudBlazor.Icons.Material.Filled.Settings,
            ["Icons.Material.Filled.Menu"] = MudBlazor.Icons.Material.Filled.Menu,
            ["Icons.Material.Filled.List"] = MudBlazor.Icons.Material.Filled.List,
            ["Icons.Material.Filled.Add"] = MudBlazor.Icons.Material.Filled.Add,
            ["Icons.Material.Filled.Edit"] = MudBlazor.Icons.Material.Filled.Edit,
            ["Icons.Material.Filled.Delete"] = MudBlazor.Icons.Material.Filled.Delete,
            ["Icons.Material.Filled.Search"] = MudBlazor.Icons.Material.Filled.Search,
            ["Icons.Material.Filled.Refresh"] = MudBlazor.Icons.Material.Filled.Refresh,
            ["Icons.Material.Filled.Person"] = MudBlazor.Icons.Material.Filled.Person,
            ["Icons.Material.Filled.People"] = MudBlazor.Icons.Material.Filled.People,
            ["Icons.Material.Filled.Lock"] = MudBlazor.Icons.Material.Filled.Lock,
            ["Icons.Material.Filled.Security"] = MudBlazor.Icons.Material.Filled.Security,
            ["Icons.Material.Filled.AdminPanelSettings"] = MudBlazor.Icons.Material.Filled.AdminPanelSettings,
            ["Icons.Material.Filled.Badge"] = MudBlazor.Icons.Material.Filled.Badge,
            ["Icons.Material.Filled.ShoppingCart"] = MudBlazor.Icons.Material.Filled.ShoppingCart,
            ["Icons.Material.Filled.Inventory2"] = MudBlazor.Icons.Material.Filled.Inventory2,
            ["Icons.Material.Filled.Inventory"] = MudBlazor.Icons.Material.Filled.Inventory,
            ["Icons.Material.Filled.Category"] = MudBlazor.Icons.Material.Filled.Category,
            ["Icons.Material.Filled.Folder"] = MudBlazor.Icons.Material.Filled.Folder,
            ["Icons.Material.Filled.Description"] = MudBlazor.Icons.Material.Filled.Description,
            ["Icons.Material.Filled.Article"] = MudBlazor.Icons.Material.Filled.Article,
            ["Icons.Material.Filled.InsertDriveFile"] = MudBlazor.Icons.Material.Filled.InsertDriveFile,
            ["Icons.Material.Filled.Assessment"] = MudBlazor.Icons.Material.Filled.Assessment,
            ["Icons.Material.Filled.Analytics"] = MudBlazor.Icons.Material.Filled.Analytics,
            ["Icons.Material.Filled.BarChart"] = MudBlazor.Icons.Material.Filled.BarChart,
            ["Icons.Material.Filled.PieChart"] = MudBlazor.Icons.Material.Filled.PieChart,
            ["Icons.Material.Filled.ShowChart"] = MudBlazor.Icons.Material.Filled.ShowChart,
            ["Icons.Material.Filled.TableChart"] = MudBlazor.Icons.Material.Filled.TableChart,
            ["Icons.Material.Filled.GridView"] = MudBlazor.Icons.Material.Filled.GridView,
            ["Icons.Material.Filled.ViewModule"] = MudBlazor.Icons.Material.Filled.ViewModule,
            ["Icons.Material.Filled.ViewList"] = MudBlazor.Icons.Material.Filled.ViewList,
            ["Icons.Material.Filled.ViewCarousel"] = MudBlazor.Icons.Material.Filled.ViewCarousel,
            ["Icons.Material.Filled.CalendarToday"] = MudBlazor.Icons.Material.Filled.CalendarToday,
            ["Icons.Material.Filled.DateRange"] = MudBlazor.Icons.Material.Filled.DateRange,
            ["Icons.Material.Filled.Schedule"] = MudBlazor.Icons.Material.Filled.Schedule,
            ["Icons.Material.Filled.AccessTime"] = MudBlazor.Icons.Material.Filled.AccessTime,
            ["Icons.Material.Filled.Notifications"] = MudBlazor.Icons.Material.Filled.Notifications,
            ["Icons.Material.Filled.NotificationsActive"] = MudBlazor.Icons.Material.Filled.NotificationsActive,
            ["Icons.Material.Filled.Email"] = MudBlazor.Icons.Material.Filled.Email,
            ["Icons.Material.Filled.Send"] = MudBlazor.Icons.Material.Filled.Send,
            ["Icons.Material.Filled.Inbox"] = MudBlazor.Icons.Material.Filled.Inbox,
            ["Icons.Material.Filled.Business"] = MudBlazor.Icons.Material.Filled.Business,
            ["Icons.Material.Filled.Store"] = MudBlazor.Icons.Material.Filled.Store,
            ["Icons.Material.Filled.Storefront"] = MudBlazor.Icons.Material.Filled.Storefront,
            ["Icons.Material.Filled.LocalMall"] = MudBlazor.Icons.Material.Filled.LocalMall,
            ["Icons.Material.Filled.Payment"] = MudBlazor.Icons.Material.Filled.Payment,
            ["Icons.Material.Filled.Payments"] = MudBlazor.Icons.Material.Filled.Payments,
            ["Icons.Material.Filled.AccountBalance"] = MudBlazor.Icons.Material.Filled.AccountBalance,
            ["Icons.Material.Filled.AccountBalanceWallet"] = MudBlazor.Icons.Material.Filled.AccountBalanceWallet,
            ["Icons.Material.Filled.Receipt"] = MudBlazor.Icons.Material.Filled.Receipt,
            ["Icons.Material.Filled.RequestQuote"] = MudBlazor.Icons.Material.Filled.RequestQuote,
            ["Icons.Material.Filled.CurrencyExchange"] = MudBlazor.Icons.Material.Filled.CurrencyExchange,
            ["Icons.Material.Filled.AttachMoney"] = MudBlazor.Icons.Material.Filled.AttachMoney,
            ["Icons.Material.Filled.MonetizationOn"] = MudBlazor.Icons.Material.Filled.MonetizationOn,
            ["Icons.Material.Filled.Tune"] = MudBlazor.Icons.Material.Filled.Tune,
            ["Icons.Material.Filled.Gavel"] = MudBlazor.Icons.Material.Filled.Gavel,
            ["Icons.Material.Filled.Route"] = MudBlazor.Icons.Material.Filled.Route,
            ["Icons.Material.Filled.Map"] = MudBlazor.Icons.Material.Filled.Map,
            ["Icons.Material.Filled.SwapHoriz"] = MudBlazor.Icons.Material.Filled.SwapHoriz,
            ["Icons.Material.Filled.CompareArrows"] = MudBlazor.Icons.Material.Filled.CompareArrows,
        };
    }
}