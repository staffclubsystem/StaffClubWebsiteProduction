using FluentMigrator;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;

namespace Nop.Plugin.Apollo.ClubSystem.Data.Migrations;

/// <summary>
/// Seeds Associate Membership invoice schedule task and message templates (114 / 115) when missing.
/// </summary>
[NopMigration("2026-09-08 12:00:01", "Apollo.ClubSystem Associate Membership invoice task and templates", MigrationProcessType.Update)]
public class AddAssociateMembershipInvoiceArtifactsMigration : MigrationBase
{
    #region Constants

    private const string TaskType =
        "Nop.Plugin.Apollo.ClubSystem.Tasks.AssociateMembershipInvoiceTask, Nop.Plugin.Apollo.ClubSystem";

    private const string CompletedTemplateName = "OrderCompleted.CustomerNotification.Membership.Associate";
    private const string PlacedTemplateName = "OrderPlaced.CustomerNotification.Membership.Associate";

    #endregion

    #region Fields

    protected readonly IRepository<EmailAccount> _emailAccountRepository;
    protected readonly IRepository<MessageTemplate> _messageTemplateRepository;
    protected readonly IRepository<ScheduleTask> _scheduleTaskRepository;

    #endregion

    #region Ctor

    public AddAssociateMembershipInvoiceArtifactsMigration(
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
        EnsureMessageTemplates();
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
            Seconds = 86400,
            StopOnError = false,
            Name = "Apollo ClubSystem - Associate Membership Invoices",
            Type = TaskType
        });
    }

    protected virtual void EnsureMessageTemplates()
    {
        var tableName = NameCompatibilityManager.GetTableName(typeof(MessageTemplate));
        if (!Schema.Table(tableName).Exists())
            return;

        var emailAccount = _emailAccountRepository.Table.FirstOrDefault();
        if (emailAccount == null)
            return;

        EnsureMessageTemplate(
            tableName,
            CompletedTemplateName,
            "%Store.Name%. Associate membership invoice",
            AssociateInvoiceEmailBody("Your associate membership invoice for order %Order.OrderNumber% is ready."),
            emailAccount.Id);

        EnsureMessageTemplate(
            tableName,
            PlacedTemplateName,
            "%Store.Name%. Associate membership order placed",
            AssociateInvoiceEmailBody("Your associate membership order %Order.OrderNumber% has been placed."),
            emailAccount.Id);
    }

    protected static string AssociateInvoiceEmailBody(string intro)
    {
        return "<p>" + intro + "</p>"
            + "<p>Order details: <a href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a></p>"
            + "<p>To pay this invoice, use <a href=\"%Order.MakePaymentURL%\">Make payment</a>.</p>"
            + "<p>%Order.Product(s)%</p>";
    }

    protected virtual void EnsureMessageTemplate(
        string tableName,
        string name,
        string subject,
        string body,
        int emailAccountId)
    {
        if (_messageTemplateRepository.Table.Any(mt => mt.Name == name))
            return;

        Insert.IntoTable(tableName).Row(new
        {
            Name = name,
            BccEmailAddresses = (string)null,
            Subject = subject,
            Body = body,
            IsActive = true,
            DelayBeforeSend = (int?)null,
            DelayPeriodId = 0,
            AttachedDownloadId = 0,
            AllowDirectReply = false,
            EmailAccountId = emailAccountId,
            LimitedToStores = false
        });
    }

    #endregion
}
