using System.Text;
using WayPlot.domain.Common;
using Xunit;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;

namespace WayPlot.Tests.DealsPayments;

public sealed class DocumentFileRulesTests
{
    [Theory]
    [InlineData("%PDF-1.7", DocumentFileKind.Pdf)]
    [InlineData("\u00ff\u00d8\u00ff\u0000", DocumentFileKind.Jpeg)]
    [InlineData("\u0089PNG\r\n\u001a\n", DocumentFileKind.Png)]
    public void Detects_supported_file_signatures(string signature, DocumentFileKind expected)
    {
        var bytes = Encoding.Latin1.GetBytes(signature);

        Assert.True(DocumentFileRules.TryDetectFileKind(bytes, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Rejects_unknown_signature_even_when_file_name_looks_supported()
    {
        Assert.False(DocumentFileRules.HasMatchingSignatureAndExtension(
            Encoding.UTF8.GetBytes("not a document"), "renamed.pdf"));
    }

    [Fact]
    public void Rejects_signature_and_extension_mismatch()
    {
        Assert.False(DocumentFileRules.HasMatchingSignatureAndExtension(
            Encoding.ASCII.GetBytes("%PDF-1.7"), "document.png"));
    }

    [Fact]
    public void Allows_exact_size_limit_and_rejects_empty_or_larger_files()
    {
        Assert.True(DocumentFileRules.IsSizeAllowed(DocumentFileRules.MaxFileBytes));
        Assert.False(DocumentFileRules.IsSizeAllowed(0));
        Assert.False(DocumentFileRules.IsSizeAllowed(DocumentFileRules.MaxFileBytes + 1));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(19, true)]
    [InlineData(20, false)]
    [InlineData(21, false)]
    public void Enforces_document_count_limit(int existingCount, bool expected) =>
        Assert.Equal(expected, DocumentFileRules.IsCountAllowed(existingCount));

    [Theory]
    [InlineData(DocumentType.Contract, DocumentTargetKind.Deal, true)]
    [InlineData(DocumentType.DeedOfSale, DocumentTargetKind.Deal, true)]
    [InlineData(DocumentType.BuyerId, DocumentTargetKind.Deal, true)]
    [InlineData(DocumentType.Receipt, DocumentTargetKind.Deal, true)]
    [InlineData(DocumentType.Title, DocumentTargetKind.Deal, false)]
    [InlineData(DocumentType.TaxDeclaration, DocumentTargetKind.Deal, false)]
    [InlineData(DocumentType.Title, DocumentTargetKind.Parcel, true)]
    [InlineData(DocumentType.TaxDeclaration, DocumentTargetKind.Parcel, true)]
    [InlineData(DocumentType.Contract, DocumentTargetKind.Parcel, false)]
    [InlineData(DocumentType.Receipt, DocumentTargetKind.Parcel, false)]
    public void Allows_only_types_for_their_target(
        DocumentType type,
        DocumentTargetKind target,
        bool expected) =>
        Assert.Equal(expected, DocumentFileRules.IsTypeAllowed(type, target));

    [Fact]
    public void Cleans_path_parts_invalid_characters_and_long_names()
    {
        var cleaned = DocumentFileRules.CleanFileName(@"C:\private\folder/report?.pdf");
        var longName = DocumentFileRules.CleanFileName(new string('a', 160) + ".pdf");

        Assert.Equal("report.pdf", cleaned);
        Assert.Equal(DocumentFileRules.MaxFileNameLength, longName.Length);
        Assert.EndsWith(".pdf", longName);
        Assert.DoesNotContain('\\', cleaned);
        Assert.DoesNotContain('/', cleaned);
    }
}
