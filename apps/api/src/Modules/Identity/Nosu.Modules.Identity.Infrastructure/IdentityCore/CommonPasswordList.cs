using System.Collections.Frozen;
using System.Reflection;
using Nosu.Modules.Identity.Application.Abstractions;

namespace Nosu.Modules.Identity.Infrastructure.IdentityCore;

internal sealed class CommonPasswordList : ICommonPasswordList
{
    private const string _resourceName =
        "Nosu.Modules.Identity.Infrastructure.IdentityCore.common-passwords.txt";

    private readonly FrozenSet<string> _passwords;

    public CommonPasswordList()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(_resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{_resourceName}' was not found.");
        using var reader = new StreamReader(stream);

        var entries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var entry = line.Trim();
            if (entry.Length > 0 && !entry.StartsWith('#'))
            {
                entries.Add(entry);
            }
        }

        _passwords = entries.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool IsCommon(string password) =>
        !string.IsNullOrEmpty(password) && _passwords.Contains(password);
}
