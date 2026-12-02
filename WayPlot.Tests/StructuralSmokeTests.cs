using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Admin;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Services.Intelligence;
using WayPlot.domain.Services.MainTransaction;
using WayPlot.UI;
using WayPlot.Views;
using Xunit;

namespace WayPlot.Tests;

/// <summary>
/// S17: cheap structural smoke tests for every registered screen and every concrete dialog. No
/// rendering, no DPI simulation and no PNGs (S16). These replace the one-off DesignerScaleTests.
/// </summary>
public sealed class StructuralSmokeTests
{
    private static readonly Lazy<IReadOnlyList<(string Key, Func<Control> Factory)>> Screens =
        new(BuildScreens);

    private static readonly Lazy<IReadOnlyList<Type>> Dialogs = new(BuildDialogs);

    public static IEnumerable<object[]> ScreenCases() =>
        Screens.Value.Select(item => new object[] { item.Key, item.Factory });

    public static IEnumerable<object[]> DialogCases() =>
        Dialogs.Value.Select(type => new object[] { type.FullName ?? type.Name, type });

    [Theory]
    [MemberData(nameof(ScreenCases))]
    public void Registered_screen_passes_structural_smoke_checks(string key, Func<Control> factory)
    {
        AssertSmoke($"screen:{key}", factory);
    }

    [Theory]
    [MemberData(nameof(DialogCases))]
    public void Dialog_passes_structural_smoke_checks(string name, Type type)
    {
        AssertSmoke($"dialog:{name}", () => (Control)Construct(type));
    }

    [Fact]
    public void Smoke_coverage_includes_every_registered_module_and_expected_dialogs()
    {
        var keys = Screens.Value.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var expected in new[] { "parcel-map", "contacts", "pipeline-summary", "deals",
                     "commissions", "intelligence", "team", "review" })
            Assert.Contains(expected, keys);

        var names = Dialogs.Value.Select(type => type.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var expected in new[] { "LoginForm", "AddLeadDialog", "ContactDialog", "ContactImportDialog",
                     "DocumentsDialog", "PipelineStagesDialog", "CommissionRulesDialog", "CompanyProfileDialog",
                     "TerminateDealDialog", "ChangePriceDialog", "ConfirmClosedDialog", "AttachLeadDialog",
                     "CreateDealDialog", "LandownerPayoutsDialog", "LeadFileDialog", "LogInteractionDialog",
                     "OwnerDialog", "ParcelDialog", "MoveStageDialog", "PhotoViewerDialog",
                     "RecordLandownerPayoutDialog", "ReassignDialog", "RecordPaymentDialog",
                     "ReturnPaymentDialog", "SwitchLotDialog", "ServiceCaseDialog",
                     "ConfirmationDialog", "ReasonDialog" })
            Assert.Contains(expected, names);
    }

    private static void AssertSmoke(string name, Func<Control> factory)
    {
        Control control;
        try
        {
            control = factory();
        }
        catch (Exception ex)
        {
            throw new Xunit.Sdk.XunitException($"{name}: construction threw {ex.GetType().Name}: {ex.Message}");
        }
        using (control)
        {
            Assert.True(control.Controls.Count > 0, $"{name}: no child control - root layout may never be attached");
            if (control is ContainerControl container && container.AutoScaleMode == AutoScaleMode.Dpi)
                Assert.Equal(new SizeF(96F, 96F), container.AutoScaleDimensions);

            foreach (var leaf in Descendants(control))
            {
                var collapsed = leaf.Size == new Size(150, 150)
                    && leaf.Dock == DockStyle.None
                    && leaf.Anchor == (AnchorStyles.Top | AnchorStyles.Left);
                Assert.False(collapsed,
                    $"{name}: {leaf.GetType().Name} '{leaf.Name}' is left at 150x150 with default Dock/Anchor");
            }

            control.Size = new Size(1100, 700);
            control.PerformLayout();
            foreach (Control child in control.Controls)
            {
                Assert.InRange(child.Left, -1, control.ClientSize.Width + 1);
                Assert.InRange(child.Right, -1, control.ClientSize.Width + 1);
            }
        }
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child))
                yield return nested;
        }
    }

    private static IReadOnlyList<(string Key, Func<Control> Factory)> BuildScreens()
    {
        var services = BuildServices();
        return AppModules.Build(services, MapTileOptions.Default)
            .Select(module => (module.Key, (Func<Control>)module.Factory))
            .ToList();
    }

    private static IReadOnlyList<Type> BuildDialogs() =>
        typeof(AppModules).Assembly.GetTypes()
            .Where(type => typeof(Form).IsAssignableFrom(type)
                && type.IsPublic
                && !type.IsAbstract
                && !type.ContainsGenericParameters
                && type != typeof(MainShell))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();

    private static object Construct(Type type)
    {
        var constructor = type.GetConstructors()
            .OrderBy(info => info.GetParameters().Length)
            .First();
        var arguments = constructor.GetParameters().Select(DefaultArgument).ToArray();
        try
        {
            return constructor.Invoke(arguments);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    private static object? DefaultArgument(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue) return parameter.DefaultValue;
        var type = parameter.ParameterType;
        if (type == typeof(string)) return string.Empty;
        if (type.IsValueType) return Activator.CreateInstance(type);
        if (TryCreateEmptyCollection(type, out var empty)) return empty;
        if (type.IsInterface || type.IsAbstract || typeof(Delegate).IsAssignableFrom(type)) return null;
        var instance = RuntimeHelpers.GetUninitializedObject(type);
        FillCollections(instance);
        return instance;
    }

    /// <summary>
    /// Fake DTOs/records created without running their constructor still need non-null collection
    /// properties; dialog constructors enumerate them while building their rows.
    /// </summary>
    private static void FillCollections(object instance)
    {
        foreach (var property in instance.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanWrite || property.GetIndexParameters().Length != 0) continue;
            if (!TryCreateEmptyCollection(property.PropertyType, out var empty)) continue;
            try { property.SetValue(instance, empty); }
            catch (ArgumentException) { /* incompatible collection shape; leave the default */ }
        }
    }

    private static bool TryCreateEmptyCollection(Type type, out object? empty)
    {
        if (type == typeof(string))
        {
            empty = null;
            return false;
        }
        if (type.IsArray)
        {
            empty = Array.CreateInstance(type.GetElementType()!, 0);
            return true;
        }
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            var arguments = type.GetGenericArguments();
            if ((definition == typeof(IReadOnlyList<>) || definition == typeof(IReadOnlyCollection<>)
                 || definition == typeof(IEnumerable<>) || definition == typeof(IList<>)
                 || definition == typeof(List<>) || definition == typeof(ICollection<>))
                && arguments.Length == 1)
            {
                empty = Array.CreateInstance(arguments[0], 0);
                return true;
            }
            if ((definition == typeof(IReadOnlyDictionary<,>) || definition == typeof(IDictionary<,>)
                 || definition == typeof(Dictionary<,>)) && arguments.Length == 2)
            {
                empty = Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(arguments));
                return true;
            }
        }
        empty = null;
        return false;
    }

    private static IServiceProvider BuildServices()
    {
        var user = new FakeCurrentUser(Roles.TenantAdmin, Tier.A);
        var features = new FakeTenantFeatures();
        var access = new TenantAccessPolicy(user);
        var services = new Dictionary<Type, object>
        {
            [typeof(ICurrentUser)] = user,
            [typeof(ITenantFeatures)] = features,
            [typeof(TenantAccessPolicy)] = access,
            [typeof(IPipelineStageProvider)] = new DefaultPipelineStageProvider(),
            // These two answer CanEdit straight into a screen's toolbar while the screen is constructed,
            // so they need their real collaborators rather than an uninitialized instance.
            [typeof(WayPlot.domain.Services.Actions.ActionRulesService)] =
                new WayPlot.domain.Services.Actions.ActionRulesService(null!, user, access, null!, features, null!),
            [typeof(WayPlot.domain.Services.Intelligence.LeadScoringRulesService)] =
                new WayPlot.domain.Services.Intelligence.LeadScoringRulesService(null!, user, access, null!, features, null!)
        };
        foreach (var type in new[]
        {
            typeof(ParcelService), typeof(LeadService), typeof(ContactService),
            typeof(InteractionService), typeof(ParcelPhotoService), typeof(DocumentService),
            typeof(ServiceCaseService),
            typeof(ContactImportService), typeof(StaffService), typeof(DealService),
            typeof(PipelineConfigService), typeof(LandownerPayoutService), typeof(CommissionService),
            typeof(CompanyProfileService), typeof(BusinessIntelligenceService),
            typeof(WayPlot.domain.Services.Actions.ActionInboxService),
            typeof(WayPlot.domain.Services.Campaigns.CampaignService),
            typeof(WayPlot.domain.Services.Campaigns.MessageService),
            typeof(WayPlot.domain.Services.Campaigns.CampaignScoringRules)
        })
            services[type] = RuntimeHelpers.GetUninitializedObject(type);
        return new DictionaryServices(services);
    }

    private sealed class DictionaryServices(IReadOnlyDictionary<Type, object> values) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            values.TryGetValue(serviceType, out var value) ? value : null;
    }
}
