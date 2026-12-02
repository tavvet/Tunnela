using System.Text;
using Tunnela.Contracts;
using Tunnela.Desktop.Localization;

namespace Tunnela.Desktop;

internal sealed record DiagnosticReportStatus(string Service, string Connection, string Process, string Engine);

/// <summary>Formats structured service diagnostics without reading storage or writing files.</summary>
internal sealed class DiagnosticReportBuilder
{
    private readonly Lazy<string[]> _privateValues;

    public DiagnosticReportBuilder(IEnumerable<ServerProfile> profiles)
    {
        // Include saved profiles and unsaved drafts so edited credentials are covered too.
        // The UI and exported report use the same literal matching for private values.
        // Wait until the first message needs redaction: an empty journal must not convert drafts.
        _privateValues = new(() => profiles.SelectMany(profile =>
                new[] { profile.Password, profile.Username, profile.Hostname, profile.Name, profile.CertificatePem,
                    profile.ClientRandom, profile.ClientRandomAuthKey }
                    .Concat(profile.Addresses))
            .Where(value => !string.IsNullOrEmpty(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray());
    }

    public string Redact(string message)
    {
        // Find matches in the original text. Replacing a shorter value first can expose
        // the remainder of an overlapping secret or alter the replacement marker itself.
        var matches = new List<(int Start, int End)>();
        foreach (var value in _privateValues.Value)
        {
            int position = 0;
            while ((position = message.IndexOf(value, position, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                matches.Add((position, position + value.Length));
                position++;
            }
        }
        if (matches.Count == 0) return message;

        matches.Sort(static (first, second) => first.Start.CompareTo(second.Start));
        var result = new StringBuilder();
        string replacement = Text.Get("Redacted");
        int copied = 0;
        int start = matches[0].Start;
        int end = matches[0].End;
        foreach (var match in matches.Skip(1))
        {
            if (match.Start < end)
            {
                end = Math.Max(end, match.End);
                continue;
            }
            result.Append(message, copied, start - copied).Append(replacement);
            copied = end;
            start = match.Start;
            end = match.End;
        }
        result.Append(message, copied, start - copied).Append(replacement);
        result.Append(message, end, message.Length - end);
        return result.ToString();
    }

    public string Build(DiagnosticReportStatus status, IEnumerable<DiagnosticEntry> logs, DateTimeOffset createdAt)
    {
        var report = new StringBuilder();
        report.AppendLine(Text.Get("ReportTitle"));
        report.AppendLine(Text.Get("ReportDate", createdAt.ToString("O")));
        report.AppendLine(Text.Get("ReportService", status.Service));
        report.AppendLine(Text.Get("ReportState", status.Connection));
        report.AppendLine(Text.Get("ReportProcess", status.Process));
        report.AppendLine(Text.Get("ReportEngine", status.Engine));
        report.AppendLine(Text.Get("ReportPrivacy"));
        report.AppendLine();

        // Only structured service diagnostics are accepted; raw engine output is never requested.
        foreach (var entry in logs)
            report.AppendLine($"{entry.Timestamp:O} [{entry.Level}] {Redact(entry.Message)}");

        return report.ToString();
    }
}
