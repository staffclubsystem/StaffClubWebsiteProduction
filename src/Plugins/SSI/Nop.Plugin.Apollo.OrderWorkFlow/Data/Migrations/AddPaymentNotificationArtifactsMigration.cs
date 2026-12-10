using FluentMigrator;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;

namespace Nop.Plugin.Apollo.OrderWorkflow.Data.Migrations;

/// <summary>
/// Seeds payment notification schedule task and OrderPlaced.PaymentNotification template when missing.
/// </summary>
[NopMigration("2026-10-14 12:00:00", "Apollo.OrderWorkflow Payment notification task and template", MigrationProcessType.Update)]
public class AddPaymentNotificationArtifactsMigration : MigrationBase
{
    #region Constants

    private const string TaskType =
        "Nop.Plugin.Apollo.OrderWorkflow.Tasks.PaymentNotificationTask, Nop.Plugin.Apollo.OrderWorkflow";

    private const string TemplateName = "OrderPlaced.PaymentNotification";

    #endregion

    #region Fields

    protected readonly IRepository<EmailAccount> _emailAccountRepository;
    protected readonly IRepository<MessageTemplate> _messageTemplateRepository;
    protected readonly IRepository<ScheduleTask> _scheduleTaskRepository;

    #endregion

    #region Ctor

    public AddPaymentNotificationArtifactsMigration(
        IRepository<EmailAccount> emailAccountRepository,
        IRepository<MessageTemplate> messageTemplateRepository,
        IRepository<ScheduleTask> scheduleTaskRepository)
    {
        _emailAccountRepository = emailAccountRepository;
        _messageTemplateRepository = messageTemplateRepository;
        _scheduleTaskRepository = scheduleTaskRepository;
    }

    #endregion

    #region Methods

    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        EnsureScheduleTask();
        EnsureMessageTemplate();
    }

    public override void Down()
    {
        // nothing
    }

    #endregion

    #region Utilities

    protected virtual void EnsureScheduleTask()
    {
        var tableName = NameCompatibilityManager.GetTableName(typeof(ScheduleTask));
        if (!Schema.Table(tableName).Exists())
            return;

        if (_scheduleTaskRepository.Table.Any(t => t.Type == TaskType))
            return;

        Insert.IntoTable(tableName).Row(new
        {
            Enabled = true,
            LastEnabledUtc = DateTime.UtcNow,
            Seconds = 3600,
            StopOnError = false,
            Name = "Apollo OrderWorkFlow - Payment Notification",
            Type = TaskType
        });
    }

    protected virtual void EnsureMessageTemplate()
    {
        var tableName = NameCompatibilityManager.GetTableName(typeof(MessageTemplate));
        if (!Schema.Table(tableName).Exists())
            return;

        if (_messageTemplateRepository.Table.Any(mt => mt.Name == TemplateName))
            return;

        var emailAccount = _emailAccountRepository.Table.FirstOrDefault();
        if (emailAccount == null)
            return;

        Insert.IntoTable(tableName).Row(new
        {
            Name = TemplateName,
            BccEmailAddresses = (string)null,
            Subject = "%Store.Name%. Payment reminder for order %Order.OrderNumber%",
            Body = "<p>Hello %Order.CustomerFullName%,</p>"
                + "<p>This is a reminder that payment is still outstanding for order %Order.OrderNumber%.</p>"
                + "<p>Order details: <a href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a></p>"
                + "<p>To pay, use <a href=\"%Order.MakePaymentURL%\">Make payment</a>.</p>"
                + "<p>%Order.Product(s)%</p>",
            IsActive = true,
            DelayBeforeSend = (int?)null,
            DelayPeriodId = 0,
            AttachedDownloadId = 0,
            AllowDirectReply = false,
            EmailAccountId = emailAccount.Id,
            LimitedToStores = false
        });
    }

    #endregion
}
