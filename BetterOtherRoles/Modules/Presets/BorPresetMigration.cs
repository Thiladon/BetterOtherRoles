using BetterOtherRoles.Options.Maps;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;

namespace BetterOtherRoles.Modules.Presets;

/// <summary>
///     Preset codes exported before MiraAPI 0.6.1, when the lists of BetterOtherRoles were saved as numbers:
///     - an enum option (ModdedEnumOption&lt;T&gt; now) is saved by its name ("Red" instead of "0");
///     - a spawn room (ModdedStringOption now) is saved by its key: the number would be lost (first room).
///     The numbers are written again as the new values before the code is applied. The preset files need nothing:
///     MiraAPI reads them before the mod is loaded, takes the enum numbers and saves them again as names.
/// </summary>
public static class BorPresetMigration
{
    /// <summary>
    ///     Converts the values of an imported code (text of a preset file).
    /// </summary>
    public static string MigrateText(MiraPluginInfo plugin, string text)
    {
        var lines = text.Split('\n');
        var count = Migrate(lines, GetConverters(plugin));
        if (count == 0) return text;

        Info($"[PresetMigration] Imported code: {count} values written again");
        return string.Join('\n', lines);
    }

    // Changes the lines in place, returns how many were changed.
    private static int Migrate(string[] lines, Dictionary<(string Section, string Key), Func<int, string?>> converters)
    {
        var count = 0;
        var section = string.Empty;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1];
                continue;
            }

            var equal = line.IndexOf('=');
            if (line.StartsWith('#') || equal <= 0) continue;

            var key = line[..equal].Trim();
            if (!int.TryParse(line[(equal + 1)..].Trim(), out var number)) continue;
            if (!converters.TryGetValue((section, key), out var convert) || convert(number) is not { } value) continue;

            lines[i] = $"{key} = {value}";
            count++;
        }

        return count;
    }

    // Options saved as numbers before, by place in the file: number -> new value (null: left as it is).
    private static Dictionary<(string Section, string Key), Func<int, string?>> GetConverters(MiraPluginInfo plugin)
    {
        var converters = new Dictionary<(string Section, string Key), Func<int, string?>>();
        foreach (var option in plugin.Options)
        {
            if (option.ConfigDefinition is not { } definition || GetEnumType(option.GetType()) is not { } enumType) continue;

            converters[(definition.Section, definition.Key)] = number =>
            {
                var value = Enum.ToObject(enumType, number);
                return Enum.IsDefined(enumType, value) ? value.ToString() : null;
            };
        }

        foreach (var (_, room) in OptionGroupSingleton<SpawnChoiceOptions>.Instance.Rooms)
        {
            if (room.ConfigDefinition is not { } definition) continue;

            converters[(definition.Section, definition.Key)] = number =>
                number >= 0 && number < room.UnderlyingValues.Length ? room.UnderlyingValues[number] : null;
        }

        return converters;
    }

    private static Type? GetEnumType(Type? type)
    {
        for (; type != null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ModdedEnumOption<>))
                return type.GetGenericArguments()[0];
        }

        return null;
    }
}
