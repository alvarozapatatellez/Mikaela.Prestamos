using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using MudBlazor;

namespace Mikaela.Prestamos.UI.Shared.Layout
{
    public static class NavMenuIconMapper
    {
        private static readonly ConcurrentDictionary<string, string> _cache = new();

        public static string Map(string? icon)
        {
            if (string.IsNullOrEmpty(icon))
                return Icons.Material.Filled.Circle;

            if (_cache.TryGetValue(icon, out var cached))
                return cached;

            var resolved = Resolve(icon) ?? Icons.Material.Filled.Circle;
            _cache[icon] = resolved;
            return resolved;
        }

        // Preserve MudBlazor icon constants so they survive Blazor WASM trimming.
        // Without this, reflection returns null in Release builds and icons disappear.
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicFields, typeof(Icons.Material.Filled))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicFields, typeof(Icons.Material.Outlined))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicFields, typeof(Icons.Material.Rounded))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicFields, typeof(Icons.Material.Sharp))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicFields, typeof(Icons.Material.TwoTone))]
        private static string? Resolve(string key)
        {
            var parts = key.Split('.');
            if (parts.Length < 3)
                return null;

            // Accept both "Icons.Material.Filled.Home" and "Material.Filled.Home".
            var startIndex = parts[0].Equals("Icons", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            if (parts.Length - startIndex < 3)
                return null;

            var iconName = parts[^1];
            Type? current = typeof(Icons);
            for (var i = startIndex; i < parts.Length - 1; i++)
            {
                current = current.GetNestedType(parts[i], BindingFlags.Public);
                if (current is null)
                    return null;
            }

            var field = current.GetField(iconName, BindingFlags.Public | BindingFlags.Static);
            return field?.GetValue(null) as string;
        }

        public static Color MapColor(string? iconColor)
        {
            if (string.IsNullOrEmpty(iconColor) || iconColor.StartsWith("#"))
                return Color.Default;

            return iconColor.ToLowerInvariant() switch
            {
                "primary" => Color.Primary,
                "secondary" => Color.Secondary,
                "warning" => Color.Warning,
                "error" => Color.Error,
                "success" => Color.Success,
                "tertiary" => Color.Tertiary,
                "info" => Color.Info,
                "default" => Color.Default,
                "inherit" => Color.Inherit,
                _ => Color.Primary
            };
        }
    }
}
