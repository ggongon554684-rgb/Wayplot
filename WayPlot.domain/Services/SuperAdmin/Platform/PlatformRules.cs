using System.Text;
using System.Text.RegularExpressions;
using WayPlot.domain.Common;
using WayPlot.domain.Master;
using WayPlot.domain.Contracts.SuperAdmin.Platform;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.SuperAdmin.Platform;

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
        if (plan is null || !plan.IsActive)
            return RuleResult.Fail("Choose an available plan.");
        return RuleResult.Success();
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
