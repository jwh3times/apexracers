using System.Reflection;
using ApexRacers.Api.Controllers;
using ApexRacers.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;

namespace ApexRacers.Tests.References;

/// <summary>
/// Issue #590: no response reachable under Real or Unknown provenance carries another Driver's
/// Customer ID, and no action accepts one except the named Demo-only exceptions. The controllers
/// are discovered exactly as MVC discovers them, so a new controller or action is covered without
/// editing this file.
/// </summary>
public sealed class RealProvenanceContractTests
{
    // Actions that may still bind a Customer ID. Each is either Demo-only (its controller is outside
    // the Real-allowed set, so Real and Unknown provenance cannot reach it), the caller's own
    // Claimed Identity, which the session token echoes back to the same caller, or an AdminOnly
    // action on a Driver's own request.
    private static readonly HashSet<string> CustomerIdInputExceptions = new(StringComparer.Ordinal)
    {
        "Compare.GetAsync",      // Demo-only: a Rival is by definition another Driver.
        "Rivals.AddAsync",       // Demo-only: synthetic Rivals; Real uses scoped Follow references.
        "Rivals.RemoveAsync",    // Demo-only, as above.
        "Auth.UpdateProfileAsync", // The caller's own Claimed Identity, never another Driver's.
        // AdminOnly (#636): the Customer ID a Driver sent with their Field Exclusion request.
        "Admin.ApplyFieldExclusionAsync",
    };

    // Real-allowed actions whose response may carry a Customer ID. Each is AdminOnly and returns
    // only Customer IDs that their Drivers sent to the maintainer themselves.
    private static readonly HashSet<string> CustomerIdResponseExceptions = new(StringComparer.Ordinal)
    {
        // #636: each Field Exclusion's Customer ID, so the maintainer can answer questions about one.
        "Admin.GetFieldExclusionsAsync",
    };

    // Exceptions that Real provenance can reach, so they must stay behind AdminOnly.
    private static IEnumerable<string> AdminExceptions =>
        CustomerIdInputExceptions.Concat(CustomerIdResponseExceptions).Where(e => e.StartsWith("Admin.", StringComparison.Ordinal));

    [Fact]
    public void No_action_binds_a_Customer_ID_except_the_named_exceptions()
    {
        var binding = Actions()
            .Where(a => a.Method.GetParameters().Any(p => IsCustomerIdName(p.Name!) || CarriesCustomerId(p.ParameterType)))
            .Select(a => a.Key)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(CustomerIdInputExceptions.Order(), binding.Order());
        // The Demo-only exceptions must stay unreachable under Real and Unknown provenance.
        foreach (var demoOnly in CustomerIdInputExceptions.Where(e => !e.StartsWith("Auth.", StringComparison.Ordinal)
                     && !e.StartsWith("Admin.", StringComparison.Ordinal)))
            Assert.DoesNotContain(demoOnly.Split('.')[0], LegacyDriverAccessGuard.RealAllowedControllers);
    }

    [Fact]
    public void Every_Admin_exception_requires_the_AdminOnly_policy()
    {
        var actions = Actions().ToDictionary(a => a.Key, StringComparer.Ordinal);
        Assert.NotEmpty(AdminExceptions);
        foreach (var key in AdminExceptions)
        {
            var action = actions[key];
            var policies = action.Method.GetCustomAttributes<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>(true)
                .Concat(action.Method.DeclaringType!.GetCustomAttributes<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>(true))
                .Select(a => a.Policy);
            Assert.Contains("AdminOnly", policies);
            Assert.Empty(action.Method.GetCustomAttributes<Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute>(true));
        }
    }

    [Fact]
    public void The_Real_allowed_set_is_only_the_catalog_and_account_surface()
    {
        // A known-good literal, not read back from the guard: opening a controller to Real
        // provenance is a deliberate change to this list as well as to the guard.
        string[] expected =
        [
            "Admin", "Auth", "Cars", "DriverPrivacy", "FeatureFlags", "Schedule", "ScopedDrivers", "Series", "Tracks",
        ];
        Assert.Equal(expected, LegacyDriverAccessGuard.RealAllowedControllers.Order(StringComparer.Ordinal));
        var controllers = Actions().Select(a => a.Controller).ToHashSet(StringComparer.Ordinal);
        Assert.All(expected, name => Assert.Contains(name, controllers));
    }

    [Fact]
    public void Real_allowed_actions_declare_response_types_that_cannot_carry_a_Customer_ID()
    {
        // Limit: this walks each action's declared [ProducesResponseType] types. Most allowed
        // actions return IActionResult (ScopedDrivers and DriverPrivacy a service-owned one), so
        // the compiler cannot tie a declaration to the payload; a new response type must be
        // declared here or this check cannot see it.
        // Excluded by name: AuthResultDto.Token is the caller's own session token. Its `iracing_id`
        // claim is the caller's own Claimed Identity, never another Driver's, and a string's
        // contents are not part of the type graph walked here.
        var allowed = Actions().Where(a => LegacyDriverAccessGuard.RealAllowedControllers.Contains(a.Controller)).ToList();
        Assert.NotEmpty(allowed);
        var undeclared = allowed.Where(a => !SuccessResponses(a.Method).Any()).Select(a => a.Key).ToList();
        Assert.Empty(undeclared);
        var carrying = allowed
            .SelectMany(a => SuccessResponses(a.Method).Where(t => t is not null)
                .SelectMany(t => CustomerIdPaths(t!)).Select(path => (a.Key, Path: a.Key + " → " + path)))
            .ToList();
        Assert.Empty(carrying.Where(c => !CustomerIdResponseExceptions.Contains(c.Key)).Select(c => c.Path));
        // Each named exception still exists and still carries one, so the list can't go stale.
        Assert.Equal(CustomerIdResponseExceptions.Order(), carrying.Select(c => c.Key).Distinct().Order());
    }

    /// <summary>The 2xx responses an action declares; a null type is a declared empty body.</summary>
    private static IEnumerable<Type?> SuccessResponses(MethodInfo method) =>
        method.GetCustomAttributes<ProducesResponseTypeAttribute>()
            .Where(a => a.StatusCode is >= 200 and < 300)
            .Select(a => a.Type == typeof(void) ? null : a.Type);

    internal sealed record ControllerAction(string Controller, MethodInfo Method)
    {
        public string Key => Controller + "." + Method.Name;
    }

    internal static IReadOnlyList<ControllerAction> Actions()
    {
        var manager = new ApplicationPartManager();
        manager.ApplicationParts.Add(new AssemblyPart(typeof(ScopedDriversController).Assembly));
        manager.FeatureProviders.Add(new ControllerFeatureProvider());
        var feature = new ControllerFeature();
        manager.PopulateFeature(feature);
        Assert.NotEmpty(feature.Controllers);
        return feature.Controllers
            .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes().OfType<IActionHttpMethodProvider>().Any())
                .Select(m => new ControllerAction(c.Name[..^"Controller".Length], m)))
            .ToList();
    }

    /// <summary>`customerId`, `custId`, `rivalCustId`, `IRacingCustomerId`, `cust_id`, `iracing_id`…</summary>
    internal static bool IsCustomerIdName(string name)
    {
        var n = name.Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();
        return n.EndsWith("custid", StringComparison.Ordinal) || n.EndsWith("customerid", StringComparison.Ordinal) || n == "iracingid";
    }

    /// <summary>True when the type graph holds a property shaped like a Customer ID.</summary>
    internal static bool CarriesCustomerId(Type type) => CustomerIdPaths(type).Any();

    internal static IEnumerable<string> CustomerIdPaths(Type root)
    {
        var seen = new HashSet<Type>();
        var pending = new Stack<(Type Type, string Path)>();
        pending.Push((root, root.Name));
        while (pending.Count > 0)
        {
            var (type, path) = pending.Pop();
            if (!seen.Add(type) || Leaf(type)) continue;
            if (type.IsArray) { pending.Push((type.GetElementType()!, path + "[]")); continue; }
            if (type.IsGenericType)
            {
                foreach (var argument in type.GetGenericArguments()) pending.Push((argument, path + "<" + argument.Name + ">"));
                if (type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true) continue;
            }
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var names = new[] { property.Name }
                    .Concat(property.GetCustomAttributes<System.Text.Json.Serialization.JsonPropertyNameAttribute>().Select(a => a.Name));
                if (names.Any(IsCustomerIdName)) yield return path + "." + property.Name;
                pending.Push((property.PropertyType, path + "." + property.Name));
            }
        }
    }

    private static bool Leaf(Type type) =>
        type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(Guid)
        || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeSpan)
        || type == typeof(CancellationToken) || type == typeof(object)
        || (type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true && !type.IsGenericType && !type.IsArray);
}
