using System.Net;
using System.Text;

using Nop.Core;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Messages;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Common;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Apollo.Core.Tasks;

/// <summary>
/// Sends system log report and error threshold warning emails.
/// </summary>
public partial class DailySystemLogAnalysisTask : IScheduleTask
{

    #region Fields 

    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly IEmailAccountService _emailAccountService;
    protected readonly IEmailSender _emailSender;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly ILogger _logger;
    protected readonly IStoreContext _storeContext;
    protected readonly IWebHelper _webHelper;
    protected readonly EmailAccountSettings _emailAccountSettings;
    protected readonly IQueuedEmailService _queuedEmailService;

    #endregion

    #region Ctor

    public DailySystemLogAnalysisTask(
        ApolloCoreSettings apolloCoreSettings,
        IEmailAccountService emailAccountService,
        IEmailSender emailSender,
        IGenericAttributeService genericAttributeService,
        ILogger logger,
        IStoreContext storeContext,
        IWebHelper webHelper,
        EmailAccountSettings emailAccountSettings,
        IQueuedEmailService queuedEmailService)
    {
        _apolloCoreSettings = apolloCoreSettings;
        _emailAccountService = emailAccountService;
        _emailSender = emailSender;
        _genericAttributeService = genericAttributeService;
        _logger = logger;
        _storeContext = storeContext;
        _webHelper = webHelper;
        _emailAccountSettings = emailAccountSettings;
        _queuedEmailService = queuedEmailService;
    }

    #endregion

    #region Methods 

    public async Task ExecuteAsync()
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var currentLocalDateTime = DateTime.Now;
        var emailAccount = await GetEmailAccountAsync();
        var storeName = string.IsNullOrWhiteSpace(store?.Name) ? "nopCommerce" : store.Name;

        await CheckHourlyErrorThresholdAsync(store, currentLocalDateTime, emailAccount, storeName);

        if (!ShouldRunNow(currentLocalDateTime))
            return;

        var lastRunDate = await _genericAttributeService.GetAttributeAsync<string>(store, ApolloDefaults.SystemLogAnalysisLastRunDate, store.Id);
        if (DateTime.TryParse(lastRunDate, out var lastRun) && lastRun.Date == currentLocalDateTime.Date)
            return;

        var toUtc = DateTime.UtcNow;
        var fromUtc = toUtc.AddDays(-1);

        var logs = await _logger.GetAllLogsAsync(fromUtc: fromUtc, toUtc: toUtc, pageIndex: 0, pageSize: int.MaxValue);

        var subject = $"Daily System Log Report - {storeName} - {currentLocalDateTime:dd MMM yyyy}";
        var body = BuildReportBody(logs.ToList(), fromUtc, toUtc, storeName);

        await QueueEmailAsync(emailAccount, subject, body);
        await _genericAttributeService.SaveAttributeAsync(store, ApolloDefaults.SystemLogAnalysisLastRunDate, currentLocalDateTime.Date.ToString("yyyy-MM-dd"), store.Id);
    }

    protected virtual async Task CheckHourlyErrorThresholdAsync(object store, DateTime currentLocalDateTime, EmailAccount emailAccount, string storeName)
    {
        var threshold = _apolloCoreSettings.LogErrorThreshold <= 0 ? 5 : _apolloCoreSettings.LogErrorThreshold;
        var toUtc = DateTime.UtcNow;
        var fromUtc = toUtc.AddHours(-1);

        var errorLogs = await _logger.GetAllLogsAsync(fromUtc: fromUtc, toUtc: toUtc, logLevel: LogLevel.Error, pageIndex: 0, pageSize: int.MaxValue);
        var fatalLogs = await _logger.GetAllLogsAsync(fromUtc: fromUtc, toUtc: toUtc, logLevel: LogLevel.Fatal, pageIndex: 0, pageSize: int.MaxValue);
        var errors = errorLogs.Concat(fatalLogs).OrderByDescending(log => log.CreatedOnUtc).ToList();

        if (errors.Count <= threshold)
            return;

        var warningPeriod = currentLocalDateTime.ToString("yyyy-MM-dd-HH");
        var storeEntity = store as Nop.Core.Domain.Stores.Store;
        var lastWarningPeriod = await _genericAttributeService.GetAttributeAsync<string>(storeEntity, ApolloDefaults.SystemLogErrorWarningLastRunHour, storeEntity?.Id ?? 0);

        if (string.Equals(lastWarningPeriod, warningPeriod, StringComparison.OrdinalIgnoreCase))
            return;

        var subject = $"Check System Increasing Errors in Log - {storeName}";
        var body = BuildHourlyErrorWarningBody(errors, fromUtc, toUtc, storeName, threshold);

        await QueueEmailAsync(emailAccount, subject, body);
        await _genericAttributeService.SaveAttributeAsync(storeEntity, ApolloDefaults.SystemLogErrorWarningLastRunHour, warningPeriod, storeEntity?.Id ?? 0);
    }

    protected virtual async Task<EmailAccount> GetEmailAccountAsync()
    {
        return (await _emailAccountService.GetEmailAccountByIdAsync(_emailAccountSettings.DefaultEmailAccountId)
            ?? (await _emailAccountService.GetAllEmailAccountsAsync()).FirstOrDefault())
            ?? throw new NopException("Email account can't be loaded");
    }

    protected virtual async Task QueueEmailAsync(EmailAccount emailAccount, string subject, string body)
    {
        var email = new QueuedEmail
        {
            Subject = subject,
            Body = body,
            Priority = QueuedEmailPriority.High,
            From = emailAccount.Email,
            FromName = emailAccount.DisplayName,
            To = emailAccount.Email,
            ToName = CommonHelper.EnsureMaximumLength(emailAccount.DisplayName, 300),
            ReplyTo = string.Empty,
            ReplyToName = string.Empty,
            CC = string.Empty,
            Bcc = string.Empty,
            AttachmentFilePath = string.Empty,
            AttachmentFileName = string.Empty,
            AttachedDownloadId = 0,
            CreatedOnUtc = DateTime.UtcNow,
            EmailAccountId = emailAccount.Id,
            DontSendBeforeDateUtc = DateTime.UtcNow
        };

        await _queuedEmailService.InsertQueuedEmailAsync(email);
    }

    protected virtual bool ShouldRunNow(DateTime currentLocalDateTime)
    {
        var configuredRunTime = string.IsNullOrWhiteSpace(_apolloCoreSettings.SystemLogDefaultRunTime)
            ? "07:00"
            : _apolloCoreSettings.SystemLogDefaultRunTime;

        if (!TimeSpan.TryParse(configuredRunTime, out var runTime))
            runTime = new TimeSpan(7, 0, 0);

        var startTime = currentLocalDateTime.Date.Add(runTime);
        var endTime = startTime.AddHours(1);

        return currentLocalDateTime >= startTime && currentLocalDateTime < endTime;
    }

    protected virtual string BuildReportBody(IList<Log> logs, DateTime fromUtc, DateTime toUtc, string storeName)
    {
        var adminLogUrl = new Uri(new Uri(_webHelper.GetStoreLocation()), "Admin/Log/List").ToString();
        var sb = new StringBuilder();

        sb.AppendLine("<h2>Daily System Log Analysis</h2>");
        sb.AppendLine($"<p><strong>Store:</strong> {Html(storeName)}</p>");
        sb.AppendLine($"<p><strong>Period UTC:</strong> {fromUtc:g} to {toUtc:g}</p>");
        sb.AppendLine($"<p><strong>Total Logs:</strong> {logs.Count}</p>");
        sb.AppendLine($"<p><strong>Review full logs:</strong> <a href=\"{Html(adminLogUrl)}\">System Log</a></p>");

        AppendSummary(sb, logs);
        AppendErrors(sb, logs);
        AppendOtherLevels(sb, logs);

        sb.AppendLine("<hr />");
        sb.AppendLine("<p>This is an automated report from Nop.Plugin.Apollo.Core.</p>");
        return sb.ToString();
    }

    protected virtual string BuildHourlyErrorWarningBody(IList<Log> errors, DateTime fromUtc, DateTime toUtc, string storeName, int threshold)
    {
        var adminLogUrl = new Uri(new Uri(_webHelper.GetStoreLocation()), "Admin/Log/List").ToString();
        var sb = new StringBuilder();

        sb.AppendLine("<h2>System Log Error Warning</h2>");
        sb.AppendLine($"<p><strong>Store:</strong> {Html(storeName)}</p>");
        sb.AppendLine($"<p><strong>Period UTC:</strong> {fromUtc:g} to {toUtc:g}</p>");
        sb.AppendLine($"<p><strong>Error/Fatal count:</strong> {errors.Count}</p>");
        sb.AppendLine($"<p><strong>Configured threshold:</strong> {threshold}</p>");
        sb.AppendLine($"<p><strong>Review full logs:</strong> <a href=\"{Html(adminLogUrl)}\">System Log</a></p>");

        AppendErrors(sb, errors);

        sb.AppendLine("<hr />");
        sb.AppendLine("<p>This warning was generated because the number of Error/Fatal logs exceeded the configured hourly threshold.</p>");
        return sb.ToString();
    }

    protected virtual void AppendSummary(StringBuilder sb, IList<Log> logs)
    {
        sb.AppendLine("<h3>Summary by Log Type</h3>");
        sb.AppendLine("<table border=\"1\" cellpadding=\"5\" cellspacing=\"0\">");
        sb.AppendLine("<tr><th>Log Type</th><th>Count</th></tr>");

        foreach (LogLevel level in Enum.GetValues(typeof(LogLevel)))
            sb.AppendLine($"<tr><td>{Html(level.ToString())}</td><td>{logs.Count(log => log.LogLevel == level)}</td></tr>");

        sb.AppendLine("</table>");
    }

    protected virtual void AppendErrors(StringBuilder sb, IList<Log> logs)
    {
        var errorLogs = logs.Where(log => log.LogLevel == LogLevel.Error || log.LogLevel == LogLevel.Fatal)
            .OrderByDescending(log => log.CreatedOnUtc)
            .ToList();

        sb.AppendLine("<h3>Error and Fatal Logs</h3>");

        if (!errorLogs.Any())
        {
            sb.AppendLine("<p>No Error or Fatal logs found for this period.</p>");
            return;
        }

        sb.AppendLine("<table border=\"1\" cellpadding=\"5\" cellspacing=\"0\">");
        sb.AppendLine("<tr><th>Date UTC</th><th>Level</th><th>Message</th><th>Details</th></tr>");

        foreach (var log in errorLogs)
        {
            sb.AppendLine("<tr>");
            sb.AppendLine($"<td>{log.CreatedOnUtc:g}</td>");
            sb.AppendLine($"<td>{Html(log.LogLevel.ToString())}</td>");
            sb.AppendLine($"<td>{Html(log.ShortMessage)}</td>");
            sb.AppendLine($"<td>{Html(log.FullMessage)}</td>");
            sb.AppendLine("</tr>");
        }

        sb.AppendLine("</table>");
    }

    protected virtual void AppendOtherLevels(StringBuilder sb, IList<Log> logs)
    {
        foreach (LogLevel level in Enum.GetValues(typeof(LogLevel)))
        {
            if (level == LogLevel.Error || level == LogLevel.Fatal)
                continue;

            var levelLogs = logs.Where(log => log.LogLevel == level).OrderByDescending(log => log.CreatedOnUtc).ToList();

            sb.AppendLine($"<h3>{Html(level.ToString())} Logs Summary</h3>");
            sb.AppendLine($"<p>Total {Html(level.ToString())} logs: {levelLogs.Count}</p>");

            if (!levelLogs.Any())
                continue;

            sb.AppendLine("<ul>");
            foreach (var log in levelLogs.Take(25))
                sb.AppendLine($"<li>{log.CreatedOnUtc:g} - {Html(log.ShortMessage)}</li>");
            sb.AppendLine("</ul>");

            if (levelLogs.Count > 25)
                sb.AppendLine($"<p>Showing latest 25 of {levelLogs.Count} {Html(level.ToString())} logs.</p>");
        }
    }

    protected static string Html(string value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }

    #endregion

}