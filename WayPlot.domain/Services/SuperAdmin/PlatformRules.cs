using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using WayPlot.domain.Common;
using WayPlot.domain.Master;
using WayPlot.domain.Contracts.SuperAdmin;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.SuperAdmin;

/// <summary>
/// The validation rules for a public registration. They are pure, so the same checks run for the
/// anonymous endpoint and for a test.
/// </summary>
public static partial class RegistrationRules
{
    public const int BusinessNameMaxLength = 120;
    public const int ContactNameMaxLength = 120;
    public const int EmailMaxLength = 200;
    public const int PhoneMaxLength = 30;
    public const int PaymentReferenceMaxLength = 100;
    public const int PaymentProofMaxBytes = 2 * 1024 * 1024;
    public const int PaymentProofFileNameMaxLength = 200;
    public const string PaymentProofPng = "image/png";
    public const string PaymentProofJpeg = "image/jpeg";

    /// <summary>The one message a duplicate gets, so it never reveals another registration.</summary>
    public const string DuplicateMessage =
        "This request could not be submitted. Check the details and try again, or contact support.";

    /// <summary>What the Super Admin tells the new Tenant Admin about the one-time password.</summary>
    public const string TemporaryPasswordNote =
        "Hand the temporary password over directly. The Tenant Admin can change it after sign-in: click the name in the top bar, then Change password.";

    public static RuleResult Validate(TenantRegistrationRequest? request, Plan? plan)
    {
        if (request is null)
            return RuleResult.Fail("Enter the business details.");
        if (string.IsNullOrWhiteSpace(request.BusinessName))
            return RuleResult.Fail("Enter the business name.");
        if (request.BusinessName.Trim().Length > BusinessNameMaxLength)
            return RuleResult.Fail($"The business name can be at most {BusinessNameMaxLength} characters.");
        if (string.IsNullOrWhiteSpace(request.ContactName))
            return RuleResult.Fail("Enter the contact person's name.");
        if (request.ContactName.Trim().Length > ContactNameMaxLength)
            return RuleResult.Fail($"The contact name can be at most {ContactNameMaxLength} characters.");
        if (!IsEmail(request.Email))
            return RuleResult.Fail("Enter a valid email address.");
        if (!IsPhone(request.Phone))
            return RuleResult.Fail("Enter a valid phone number.");
        var paymentRef = request.PaymentReference?.Trim() ?? string.Empty;
        if (paymentRef.Length == 0)
            return RuleResult.Fail("Enter the payment reference.");
        if (paymentRef.Length > PaymentReferenceMaxLength)
            return RuleResult.Fail($"The payment reference can be at most {PaymentReferenceMaxLength} characters.");
        var proofValidation = ValidatePaymentProof(request.PaymentProofImage);
        if (!proofValidation.Ok)
            return proofValidation;
        if (plan is null || !plan.IsActive)
            return RuleResult.Fail("Choose an available plan.");
        return RuleResult.Success();
    }

    /// <summary>Checks the optional payment receipt picture: PNG or JPEG, up to 2 MB.</summary>
    public static RuleResult ValidatePaymentProof(byte[]? image)
    {
        if (image is null) return RuleResult.Success();
        if (image.Length == 0)
            return RuleResult.Fail("The payment proof picture is empty.");
        if (image.Length > PaymentProofMaxBytes)
            return RuleResult.Fail("The payment proof picture can be at most 2 MB.");
        return DetectPaymentProofContentType(image) is null
            ? RuleResult.Fail("The payment proof picture must be a PNG or JPEG image.")
            : RuleResult.Success();
    }

    /// <summary>Returns the image type from the file bytes, or null when the bytes are not PNG/JPEG.</summary>
    public static string? DetectPaymentProofContentType(byte[]? image)
    {
        if (image is null || image.Length < 4) return null;
        if (image[0] == 0x89 && image[1] == 0x50 && image[2] == 0x4E && image[3] == 0x47)
            return PaymentProofPng;
        if (image[0] == 0xFF && image[1] == 0xD8 && image[2] == 0xFF)
            return PaymentProofJpeg;
        return null;
    }

    /// <summary>Keeps only the file name (no path), capped to the column length.</summary>
    public static string NormalizePaymentProofFileName(string? fileName, string? contentType)
    {
        var name = Path.GetFileName(fileName?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(name))
            name = contentType == PaymentProofJpeg ? "payment-proof.jpg" : "payment-proof.png";
        return name.Length > PaymentProofFileNameMaxLength
            ? name[^PaymentProofFileNameMaxLength..]
            : name;
    }

    public static bool IsEmail(string? email)
    {
        var value = email?.Trim() ?? string.Empty;
        if (value.Length is 0 or > EmailMaxLength) return false;
        if (value.Any(char.IsWhiteSpace)) return false;
        var at = value.IndexOf('@');
        if (at <= 0 || at != value.LastIndexOf('@') || at == value.Length - 1) return false;
        var domain = value[(at + 1)..];
        return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.');
    }

    /// <summary>Digits, spaces and the usual separators, with at least seven digits.</summary>
    public static bool IsPhone(string? phone)
    {
        var value = phone?.Trim() ?? string.Empty;
        if (value.Length is 0 or > PhoneMaxLength) return false;
        if (!PhoneCharacters().IsMatch(value)) return false;
        return value.Count(char.IsAsciiDigit) >= 7;
    }

    [GeneratedRegex(@"^[0-9+()\-\s]+$")]
    private static partial Regex PhoneCharacters();
}

/// <summary>The rules for creating and editing a plan.</summary>
public static class PlanRules
{
    public const int NameMaxLength = 50;

    public static RuleResult Validate(PlanSaveRequest? request)
    {
        if (request is null)
            return RuleResult.Fail("Enter the plan details.");
        if (string.IsNullOrWhiteSpace(request.Name))
            return RuleResult.Fail("Enter a plan name.");
        if (request.Name.Trim().Length > NameMaxLength)
            return RuleResult.Fail($"The plan name can be at most {NameMaxLength} characters.");
        if (!Enum.IsDefined(request.Tier))
            return RuleResult.Fail("Choose Tier A, Tier B or Tier C.");
        if (request.MonthlyPrice < 0)
            return RuleResult.Fail("The monthly price cannot be negative.");
        return RuleResult.Success();
    }
}

/// <summary>What a subscription may do: the paid months, the expiry it produces, and its states.</summary>
public static class SubscriptionRules
{
    /// <summary>The only paid periods the Admin Panel offers.</summary>
    public static readonly IReadOnlyList<int> AllowedPaidMonths = [1, 3, 6, 12];

    public static RuleResult ValidatePaidMonths(int months) =>
        AllowedPaidMonths.Contains(months)
            ? RuleResult.Success()
            : RuleResult.Fail("Choose 1, 3, 6 or 12 paid months.");

    public static RuleResult ValidatePaymentReference(string? reference)
    {
        var value = reference?.Trim() ?? string.Empty;
        if (value.Length == 0)
            return RuleResult.Fail("Enter the payment reference.");
        return value.Length > RegistrationRules.PaymentReferenceMaxLength
            ? RuleResult.Fail($"The payment reference can be at most {RegistrationRules.PaymentReferenceMaxLength} characters.")
            : RuleResult.Success();
    }

    public static DateTime Expiry(DateTime startUtc, int paidMonths) => startUtc.AddMonths(paidMonths);
}

/// <summary>
/// The rules for the tenant database name. It is a slug of the business name plus a short unique
/// suffix, and it must be a plain SQL identifier so it can never be injected into a statement.
/// </summary>
public static class TenantProvisioningRules
{
    public const int DatabaseNameMaxLength = 128;
    private const int SlugMaxLength = 48;

    public static string Slug(string businessName)
    {
        var builder = new StringBuilder();
        var lastWasSeparator = false;
        foreach (var character in (businessName ?? string.Empty).Trim())
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
                lastWasSeparator = false;
            }
            else if (!lastWasSeparator && builder.Length > 0)
            {
                builder.Append('_');
                lastWasSeparator = true;
            }
        }

        var slug = builder.ToString().Trim('_');
        if (slug.Length == 0) slug = "tenant";
        return slug.Length > SlugMaxLength ? slug[..SlugMaxLength].Trim('_') : slug;
    }

    /// <summary>A safe name: WayPlot_&lt;slug&gt;_&lt;8 hex characters&gt;.</summary>
    public static string DatabaseName(string businessName, Guid uniqueKey) =>
        $"WayPlot_{Slug(businessName)}_{uniqueKey.ToString("N")[..8]}";

    /// <summary>Letters, digits and underscores, starting with a letter or underscore.</summary>
    public static bool IsValidDatabaseName(string? databaseName)
    {
        var value = databaseName ?? string.Empty;
        if (value.Length is 0 or > DatabaseNameMaxLength) return false;
        if (!char.IsAsciiLetter(value[0]) && value[0] != '_') return false;
        return value.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
    }
}

/// <summary>The platform overview figures, computed from Master rows only.</summary>
public static class PlatformOverviewRules
{
    /// <summary>How soon a subscription counts as expiring on the overview.</summary>
    public const int ExpiringWindowDays = 30;

    public static decimal MonthlyRecurringRevenue(
        IEnumerable<Subscription> subscriptions,
        IReadOnlyDictionary<Guid, Plan> plansById,
        DateTime nowUtc) =>
        subscriptions
            .Where(subscription => subscription.Status == SubscriptionStatus.Active
                && subscription.ExpiresAtUtc >= nowUtc)
            .Select(subscription => plansById.TryGetValue(subscription.PlanId, out var plan) ? plan.MonthlyPrice : 0m)
            .Sum();

    public static int ExpiringSoon(IEnumerable<Subscription> subscriptions, DateTime nowUtc) =>
        subscriptions.Count(subscription =>
            subscription.Status == SubscriptionStatus.Active
            && subscription.ExpiresAtUtc >= nowUtc
            && subscription.ExpiresAtUtc <= nowUtc.AddDays(ExpiringWindowDays));
}

/// <summary>Which subscription rows the Subscriptions filter shows.</summary>
public enum SubscriptionStatusFilter { All, Active, ExpiringSoon, Suspended, Expired, Replaced, None }

public sealed record RegistrationFilter(
    string? Search = null,
    TenantRegistrationStatus? Status = null,
    string? PlanName = null);

public sealed record TenantFilter(
    string? Search = null,
    TenantStatus? TenantStatus = null,
    Tier? Tier = null,
    string? PlanName = null,
    bool BehindLatestSchemaOnly = false,
    int LatestSchemaVersion = 0);

public sealed record SubscriptionFilter(
    string? Search = null,
    SubscriptionStatusFilter Status = SubscriptionStatusFilter.All,
    Tier? Tier = null,
    string? PlanName = null,
    DateTime? NowUtc = null);

/// <summary>
/// The one filter logic for the Admin Panel lists. The KPI tiles, the graph bars and the filter
/// fields all call these methods, so one drilldown always shows the same rows as its figure.
/// </summary>
public static class PlatformFilters
{
    public static bool Matches(TenantRegistrationListItem item, RegistrationFilter filter)
    {
        if (filter.Status is { } status && item.Status != status) return false;
        if (!string.IsNullOrWhiteSpace(filter.PlanName)
            && !string.Equals(item.PlanName, filter.PlanName.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        return MatchesSearch(filter.Search,
            item.BusinessName, item.ContactName, item.Email, item.Phone, item.PaymentReference, item.PlanName);
    }

    public static bool Matches(TenantSubscriptionRow row, TenantFilter filter)
    {
        if (filter.TenantStatus is { } tenantStatus && EffectiveTenantStatus(row) != tenantStatus) return false;
        if (filter.Tier is { } tier && row.PlanTier != tier) return false;
        if (!string.IsNullOrWhiteSpace(filter.PlanName)
            && !string.Equals(row.PlanName, filter.PlanName.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        if (filter.BehindLatestSchemaOnly)
        {
            var latest = filter.LatestSchemaVersion > 0 ? filter.LatestSchemaVersion : row.SchemaVersion;
            if (row.SchemaVersion >= latest) return false;
        }
        return MatchesSearch(filter.Search, row.TenantName, row.PlanName, row.SuspendedReason);
    }

    public static bool Matches(TenantSubscriptionRow row, SubscriptionFilter filter)
    {
        if (filter.Tier is { } tier && row.PlanTier != tier) return false;
        if (!string.IsNullOrWhiteSpace(filter.PlanName)
            && !string.Equals(row.PlanName, filter.PlanName.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        if (!MatchesSubscriptionStatus(row, filter.Status, filter.NowUtc ?? DateTime.UtcNow)) return false;
        return MatchesSearch(filter.Search, row.TenantName, row.PlanName, row.SuspendedReason);
    }

    /// <summary>A suspended subscription also shows its active tenant as Suspended, like the overview does.</summary>
    public static TenantStatus EffectiveTenantStatus(TenantSubscriptionRow row) =>
        row.TenantStatus == TenantStatus.Active && row.SubscriptionStatus == SubscriptionStatus.Suspended
            ? TenantStatus.Suspended
            : row.TenantStatus;

    /// <summary>Uses the same status and expiry checks as the platform overview figures.</summary>
    public static bool MatchesSubscriptionStatus(TenantSubscriptionRow row, SubscriptionStatusFilter status, DateTime nowUtc) =>
        status switch
        {
            SubscriptionStatusFilter.All => true,
            SubscriptionStatusFilter.Active => row.SubscriptionStatus == SubscriptionStatus.Active
                && row.ExpiresAtUtc >= nowUtc,
            SubscriptionStatusFilter.ExpiringSoon => row.SubscriptionStatus == SubscriptionStatus.Active
                && row.ExpiresAtUtc >= nowUtc
                && row.ExpiresAtUtc <= nowUtc.AddDays(PlatformOverviewRules.ExpiringWindowDays),
            SubscriptionStatusFilter.Suspended => row.SubscriptionStatus == SubscriptionStatus.Suspended,
            SubscriptionStatusFilter.Expired => row.SubscriptionStatus == SubscriptionStatus.Expired,
            SubscriptionStatusFilter.Replaced => row.SubscriptionStatus == SubscriptionStatus.Replaced,
            SubscriptionStatusFilter.None => row.SubscriptionStatus is null,
            _ => false
        };

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        var term = search?.Trim();
        if (string.IsNullOrEmpty(term)) return true;
        return values.Any(value =>
            !string.IsNullOrWhiteSpace(value)
            && value.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Human-readable pricing breakdown and included CRM modules per subscription tier.</summary>
public sealed record PlanTierDescription(
    string Tagline,
    IReadOnlyList<string> IncludedFeatures,
    string? HigherTierNote);

/// <summary>Catalog of plan features and multi-month pricing shown during public registration.</summary>
public static class PlanFeatureCatalog
{
    private static readonly CultureInfo PhCulture = CultureInfo.GetCultureInfo("en-PH");

    public static PlanTierDescription Describe(Tier tier) => tier switch
    {
        Tier.A => new(
            "Core land & real estate CRM for single-office brokerages.",
            [
                "Interactive parcel map, lot boundaries, photos & landowner records",
                "Contacts, CSV import, duplicate checks & referral tracking",
                "Lead pipeline, site viewings, interactions & configurable stages",
                "Deals, installment schedules, payments, statements of account & documents",
                "Commissions, referral bonuses, landowner payouts & Admin Review",
                "Team & staff account management"
            ],
            "Not included in Tier A: Business Intelligence, Action Inbox & Campaigns (Tier B); Multi-branch operations (Tier C)."),
        Tier.B => new(
            "Adds lead scoring, Business Intelligence dashboards, reminders, and promo campaigns.",
            [
                "Everything in Tier A",
                "Lead scoring & Hot / Warm / Cold temperature bands",
                "Business Intelligence dashboards, charts, KPI drilldowns & CSV reports",
                "Personal agent performance dashboard",
                "Follow-up & payment reminders (Action Inbox & reminder rules)",
                "Promotional campaigns with consent checks & Tenant Admin approval"
            ],
            "Not included in Tier B: Multi-branch operations & branch commission splits (Tier C)."),
        Tier.C => new(
            "Full enterprise CRM with multi-branch management, branch managers, and branch commission splits.",
            [
                "Everything in Tier A and Tier B",
                "Multiple branches with Branch Manager roles & branch-scoped views",
                "Branch-specific agents, parcel assignments & parcel transfers",
                "Per-branch Company / Branch Manager / Agent commission splits",
                "Cross-branch roll-up dashboards and branch filters across screens"
            ],
            null),
        _ => new(
            "Standard WayPlot CRM workspace.",
            ["Contact, parcel, lead, and deal management."],
            null)
    };

    public static string FormatBillingBreakdown(decimal monthlyPrice)
    {
        var price = Math.Max(0m, monthlyPrice);
        var parts = SubscriptionRules.AllowedPaidMonths.Select(months =>
        {
            var unit = months == 1 ? "mo" : "mos";
            var total = (price * months).ToString("N2", PhCulture);
            return $"{months} {unit} ₱{total}";
        });
        return "Payment options: " + string.Join(" · ", parts);
    }
}
