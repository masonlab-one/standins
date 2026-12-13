using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MasonLab.StandIns;

// Reads the StandIns section by hand, so the package stays trim- and AOT-safe and works where no IConfiguration is registered.
internal sealed class StandInOptionsSetup(IServiceProvider services) : IConfigureOptions<StandInOptions>
{
    public void Configure(StandInOptions options)
    {
        var section = services.GetService<IConfiguration>()?.GetSection(StandInOptions.SectionName);
        if (section is null)
        {
            return;
        }

        if (bool.TryParse(section[nameof(StandInOptions.Required)], out var required))
        {
            options.Required = required;
        }

        var environments = section.GetSection(nameof(StandInOptions.PermissiveEnvironments)).GetChildren()
            .Select(child => child.Value)
            .OfType<string>()
            .Where(value => value.Length > 0)
            .ToList();
        if (environments.Count > 0)
        {
            options.PermissiveEnvironments = environments;
        }
    }
}
