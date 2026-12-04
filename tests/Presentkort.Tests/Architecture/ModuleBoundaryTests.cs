using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Mono.Cecil;
using Presentkort.Shared.Persistence;

namespace Presentkort.Tests.Architecture;

/// <summary>
/// ADR-001: modules reach each other only through each other's public functions, no module maps another
/// module's tables, and the shared project references no module. ADR-010: the payment provider's anti-corruption
/// layer depends on Accounts (and later Deals), never the other way round, and a simulator, like the external service
/// it stands in for, knows no module of the platform.
/// </summary>
public sealed class ModuleBoundaryTests
{
    private sealed record Module(Assembly Assembly, string TablePrefix)
    {
        public string Name => Assembly.GetName().Name!;
    }

    private static readonly Module[] Modules =
    [
        new(typeof(Presentkort.Listings.ListingsModule).Assembly, Presentkort.Listings.ListingsModule.TablePrefix),
        new(typeof(Presentkort.Deals.DealsModule).Assembly, Presentkort.Deals.DealsModule.TablePrefix),
        new(typeof(Presentkort.Accounts.AccountsModule).Assembly, Presentkort.Accounts.AccountsModule.TablePrefix),
        new(typeof(Presentkort.Notifications.NotificationsModule).Assembly, Presentkort.Notifications.NotificationsModule.TablePrefix),
        new(typeof(Presentkort.Simulators.BankId.BankIdSimulatorModule).Assembly, Presentkort.Simulators.BankId.BankIdSimulatorModule.TablePrefix),
        new(typeof(Presentkort.Simulators.PaymentProvider.PaymentProviderSimulatorModule).Assembly, Presentkort.Simulators.PaymentProvider.PaymentProviderSimulatorModule.TablePrefix),
        new(typeof(Presentkort.Simulators.Email.EmailSimulatorModule).Assembly, Presentkort.Simulators.Email.EmailSimulatorModule.TablePrefix),
        new(typeof(Presentkort.PaymentProvider.PaymentProviderModule).Assembly, Presentkort.PaymentProvider.PaymentProviderModule.TablePrefix),
    ];

    private const string PaymentProvider = "Presentkort.PaymentProvider";

    /// <summary>Module references that are forbidden even to public functions: (from, to), where to ending in * matches a namespace of modules.</summary>
    private static readonly (string From, string To)[] ForbiddenDependencies =
    [
        ("Presentkort.Accounts", PaymentProvider),
        ("Presentkort.Accounts", "Presentkort.Simulators.PaymentProvider"),
        ("Presentkort.Deals", PaymentProvider),
        ("Presentkort.Listings", PaymentProvider),
        ("Presentkort.Notifications", PaymentProvider),
        ("Presentkort.Simulators.*", "Presentkort.Accounts"),
        ("Presentkort.Simulators.*", "Presentkort.Listings"),
        ("Presentkort.Simulators.*", "Presentkort.Deals"),
        ("Presentkort.Simulators.*", "Presentkort.Notifications"),
        ("Presentkort.Simulators.*", PaymentProvider),
    ];

    private static readonly Assembly Shared = typeof(UnitOfWork).Assembly;

    private static readonly string[] TestAssemblies = ["Presentkort.Tests", "Presentkort.E2E"];

    [Fact]
    public void ModulesDependOnlyOnEachOthersPublicFunctions()
    {
        var violations = new List<string>();
        var moduleNames = Modules.Select(m => m.Name).ToHashSet();

        foreach (var module in Modules)
        {
            violations.AddRange(InternalsVisibleToOtherAssemblies(module));
            violations.AddRange(DependenciesOnOtherModulesInternals(module, moduleNames.Where(n => n != module.Name).ToHashSet()));
            violations.AddRange(TablesOutsidePrefix(module));
            violations.AddRange(ForbiddenReferences(module));
        }

        violations.AddRange(Shared.GetReferencedAssemblies()
            .Where(a => moduleNames.Contains(a.Name!))
            .Select(a => $"{Shared.GetName().Name} references the module {a.Name}; the shared project must not depend on any module."));

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<string> ForbiddenReferences(Module module) =>
        from reference in module.Assembly.GetReferencedAssemblies()
        from rule in ForbiddenDependencies
        where Matches(rule.From, module.Name) && Matches(rule.To, reference.Name!)
        select $"{module.Name} references {reference.Name}, which it must not depend on.";

    private static bool Matches(string pattern, string name) =>
        pattern.EndsWith('*') ? name.StartsWith(pattern[..^1], StringComparison.Ordinal) : name == pattern;

    private static IEnumerable<string> InternalsVisibleToOtherAssemblies(Module module) =>
        module.Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(a => a.AssemblyName.Split(',')[0].Trim())
            .Where(friend => !TestAssemblies.Contains(friend))
            .Select(friend => $"{module.Name} exposes its internal types to {friend}; only the test projects may see them.");

    /// <summary>Every type and member reference from the module into another module must be public.</summary>
    private static IEnumerable<string> DependenciesOnOtherModulesInternals(Module module, HashSet<string> otherModules)
    {
        using var definition = ModuleDefinition.ReadModule(module.Assembly.Location, new ReaderParameters
        {
            AssemblyResolver = Resolver(module.Assembly),
        });

        foreach (var type in definition.GetTypeReferences().Where(t => otherModules.Contains(Owner(t))))
        {
            if (type.Resolve() is { } resolved && !IsPublic(resolved))
            {
                yield return $"{module.Name} uses {resolved.FullName}, which is not public in {Owner(type)}.";
            }
        }

        foreach (var member in definition.GetMemberReferences().Where(m => otherModules.Contains(Owner(m.DeclaringType))))
        {
            var isPublic = member.Resolve() switch
            {
                MethodDefinition method => method.IsPublic && IsPublic(method.DeclaringType),
                FieldDefinition field => field.IsPublic && IsPublic(field.DeclaringType),
                _ => true,
            };
            if (!isPublic)
            {
                yield return $"{module.Name} uses {member.FullName}, which is not public in {Owner(member.DeclaringType)}.";
            }
        }
    }

    private static IEnumerable<string> TablesOutsidePrefix(Module module)
    {
        var factories = module.Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && t.GetInterfaces().Any(i =>
                i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDesignTimeDbContextFactory<>)))
            .ToList();
        var contexts = module.Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(DbContext).IsAssignableFrom(t)).ToList();

        foreach (var context in contexts.Where(c => !typeof(ModuleDbContext).IsAssignableFrom(c)))
        {
            yield return $"{module.Name}: {context.Name} does not inherit ModuleDbContext and so does not share the unit of work.";
        }

        foreach (var context in contexts.Where(c => !factories.Any(f => Creates(f, c))))
        {
            yield return $"{module.Name}: {context.Name} has no design-time factory, so its tables cannot be checked.";
        }

        foreach (var factory in factories)
        {
            var create = factory.GetMethod(nameof(IDesignTimeDbContextFactory<DbContext>.CreateDbContext))!;
            using var context = (DbContext)create.Invoke(Activator.CreateInstance(factory, nonPublic: true), [Array.Empty<string>()])!;
            foreach (var entity in context.Model.GetEntityTypes())
            {
                var table = entity.GetTableName() ?? entity.GetViewName();
                if (table is not null && !table.StartsWith(module.TablePrefix, StringComparison.Ordinal))
                {
                    yield return $"{module.Name}: {entity.ClrType.Name} maps to {table}, outside the module's prefix {module.TablePrefix}.";
                }

                // payment_provider_ is the start of payment_provider_simulator_: a longer prefix belongs to its own module.
                if (table is not null && Modules.FirstOrDefault(other => other.TablePrefix.Length > module.TablePrefix.Length
                        && table.StartsWith(other.TablePrefix, StringComparison.Ordinal)) is { } owner)
                {
                    yield return $"{module.Name}: {entity.ClrType.Name} maps to {table}, a table of {owner.Name}.";
                }
            }
        }
    }

    private static bool Creates(Type factory, Type context) =>
        factory.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericArguments()[0] == context);

    private static bool IsPublic(TypeDefinition type) =>
        type.IsNested ? type.IsNestedPublic && IsPublic(type.DeclaringType) : type.IsPublic;

    private static string Owner(TypeReference type) => type.Scope switch
    {
        AssemblyNameReference assembly => assembly.Name,
        ModuleDefinition module => module.Assembly.Name.Name,
        _ => type.Scope.Name,
    };

    private static DefaultAssemblyResolver Resolver(Assembly assembly)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(assembly.Location)!);
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location)!);
        return resolver;
    }
}
