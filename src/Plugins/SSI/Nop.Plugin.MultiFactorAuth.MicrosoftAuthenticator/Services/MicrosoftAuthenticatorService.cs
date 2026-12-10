using System.Runtime.InteropServices;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Data;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Logging;
using OtpNet;
using SkiaSharp;
using ZXing;
using ZXing.QrCode;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Domains;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Settings;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;

/// <summary>
/// Represents Microsoft Authenticator service
/// </summary>
public class MicrosoftAuthenticatorService
{

    #region Fields

    protected readonly IRepository<MicrosoftAuthenticatorRecord> _repository;
    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly IWorkContext _workContext;
    protected readonly ILogger _logger;
    protected readonly ICustomerService _customerService;  
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly MicrosoftAuthenticatorSettings _microsoftAuthenticatorSettings;

    #endregion

    #region Ctr

    public MicrosoftAuthenticatorService(
        IRepository<MicrosoftAuthenticatorRecord> repository,
        IStaticCacheManager staticCacheManager,
        IWorkContext workContext,
        ILogger logger,
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        MicrosoftAuthenticatorSettings microsoftAuthenticatorSettings)
    {
        _repository = repository;
        _staticCacheManager = staticCacheManager;
        _workContext = workContext;
        _logger = logger;
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _microsoftAuthenticatorSettings = microsoftAuthenticatorSettings;
    }
    #endregion

    #region Utilities

    /// <summary>
    /// Insert the configuration
    /// </summary>
    /// <param name="configuration">Configuration</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected async Task InsertConfigurationAsync(MicrosoftAuthenticatorRecord configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        await _repository.InsertAsync(configuration);
        await _staticCacheManager.RemoveByPrefixAsync(AuthenticatorDefaults.PrefixCacheKey);
    }

    /// <summary>
    /// Update the configuration
    /// </summary>
    /// <param name="configuration">Configuration</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected async Task UpdateConfigurationAsync(MicrosoftAuthenticatorRecord configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        await _repository.UpdateAsync(configuration);
        await _staticCacheManager.RemoveByPrefixAsync(AuthenticatorDefaults.PrefixCacheKey);
    }

    /// <summary>
    /// Delete the configuration
    /// </summary>
    /// <param name="configuration">Configuration</param>
    internal async Task DeleteConfigurationAsync(MicrosoftAuthenticatorRecord configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        await _repository.DeleteAsync(configuration);
        await _staticCacheManager.RemoveByPrefixAsync(AuthenticatorDefaults.PrefixCacheKey);
    }

    /// <summary>
    /// Get a configuration by the identifier
    /// </summary>
    /// <param name="configurationId">Configuration identifier</param>
    /// <returns>Configuration</returns>
    internal async Task<MicrosoftAuthenticatorRecord> GetConfigurationByIdAsync(int configurationId)
    {
        if (configurationId == 0)
            return null;

        var key = _staticCacheManager.PrepareKeyForDefaultCache(AuthenticatorDefaults.ConfigurationCacheKey, configurationId);

        return await _staticCacheManager.GetAsync(key, async () => await _repository.GetByIdAsync(configurationId));
    }

    internal MicrosoftAuthenticatorRecord GetConfigurationByCustomerEmail(string email)
    {
        if (string.IsNullOrEmpty(email))
            return null;

        var query = _repository.Table;
        return query.FirstOrDefault(record => record.Customer == email);
    }

    #endregion

    #region Methods

    /// <summary>
    /// Place log in system log
    /// </summary>
    public async Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null)
    {
        if (logLevel == LogLevel.Error)
            await _logger.InsertLogAsync(logLevel, shortMessage, fullMessage, customer);

        else if (true) // (_microsoftAuthenticatorSettings..TestMode || logLevel == LogLevel.Information)
            await _logger.InsertLogAsync(logLevel, shortMessage, fullMessage, customer);
    }

    /// <summary>
    /// Place log in system log
    /// </summary>
    public async Task<bool> CheckMFAEnabledAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();

        var isInRole = await _customerService.IsInCustomerRoleAsync(customer, "Manager");

        var currentProvider = await _genericAttributeService.GetAttributeAsync<string>(customer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute);

        if (isInRole && string.IsNullOrEmpty(currentProvider))
            return false;

        return true;
    }  

    /// <summary>
    /// Get configurations
    /// </summary>
    /// <param name="email">Email</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the paged list of configurations
    /// </returns>
    public async Task<IPagedList<MicrosoftAuthenticatorRecord>> GetPagedConfigurationsAsync(string email = null, int pageIndex = 0, int pageSize = int.MaxValue)
    {
        var query = _repository.Table;
        if (!string.IsNullOrWhiteSpace(email))
            query = query.Where(c => c.Customer.Contains(email));
        query = query.OrderBy(configuration => configuration.Id);

        return await query.ToPagedListAsync(pageIndex, pageSize);
    }

    /// <summary>
    /// Check if the customer is registered  
    /// </summary>
    /// <param name="customerEmail"></param>
    /// <returns></returns>
    public bool IsRegisteredCustomer(string customerEmail)
    {
        return GetConfigurationByCustomerEmail(customerEmail) != null;
    }

    /// <summary>
    /// Add configuration of MicrosoftAuthenticator
    /// </summary>
    /// <param name="customerEmail">Customer email</param>
    /// <param name="key">Secret key</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task AddMicrosoftAuthenticatorAccountAsync(string customerEmail, string key, string backupCode)
    {
        // var backupCode = GenerateBackupCode();
        var account = new MicrosoftAuthenticatorRecord
        {
            Customer = customerEmail,
            SecretKey = key,
            BackupCode = backupCode,
            BackupCodeUsed = false
        };

        await InsertConfigurationAsync(account);
    }

    /// <summary>
    /// Update configuration of MicrosoftAuthenticator
    /// </summary>
    /// <param name="customerEmail">Customer email</param>
    /// <param name="key">Secret key</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task UpdateMicrosoftAuthenticatorAccountAsync(string customerEmail, string key, string backupCode)
    {
        var account = GetConfigurationByCustomerEmail(customerEmail);
        if (account != null)
        {
            account.SecretKey = key;
            account.BackupCode = backupCode;
            account.BackupCodeUsed = false;
            await UpdateConfigurationAsync(account);
        }
    }

    /// <summary>
    /// Generate a setup code for a Microsoft Authenticator user to scan
    /// </summary>
    /// <param name="secretkey">Secret key</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the 
    /// </returns>
    public async Task<string> GenerateSetupQRCodeAsync(string base32Secret)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        string issuer = Uri.EscapeDataString(_microsoftAuthenticatorSettings.BusinessPrefix);
        string accountName = Uri.EscapeDataString(customer.Email);

        string otpauthUrl = $"otpauth://totp/{issuer}:{accountName}?secret={base32Secret}&issuer={issuer}&digits=6";

        var writer = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions
            {
                Height = 250,
                Width = 250,
                Margin = 1
            }
        };

        var pixelData = writer.Write(otpauthUrl);

        using var bitmap = new SKBitmap(new SKImageInfo(pixelData.Width, pixelData.Height, SKColorType.Bgra8888));
        Marshal.Copy(pixelData.Pixels, 0, bitmap.GetPixels(), pixelData.Pixels.Length);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var ms = new MemoryStream();
        data.SaveTo(ms);

        return Convert.ToBase64String(ms.ToArray());
    }

    /// <summary>
    /// Validate token auth
    /// </summary>
    /// <param name="secretkey">Secret key</param>
    /// <param name="token">Token</param>
    /// <returns></returns>
    public bool ValidateTwoFactorToken(string secretkey, string token)
    {
        if (string.IsNullOrEmpty(secretkey) || string.IsNullOrEmpty(token))
            return false;

        // Decode base32 key
        var bytes = Base32Encoding.ToBytes(secretkey);

        var totp = new Totp(bytes); // Default step = 30s, digits = 6

        return totp.VerifyTotp(token, out _, new VerificationWindow(previous: 0, future: 1));
    }

    /// <summary>
    /// Validate token auth
    /// </summary>
    /// <param name="secretkey">Secret key</param>
    /// <param name="token">Token</param>
    /// <returns></returns>
    public string GetTwoFactorToken(string secretkey)
    {
        if (string.IsNullOrEmpty(secretkey))
            return null;

        // Decode base32 key
        var bytes = Base32Encoding.ToBytes(secretkey);

        var totp = new Totp(bytes); // Default step = 30s, digits = 6

         return totp.ComputeTotp();
    }

    public async Task UpdateBackupCodesAsync(string customerEmail, string backupCodes)
    {
        var account = GetConfigurationByCustomerEmail(customerEmail);
        if (account != null)
        {
            account.BackupCode = backupCodes;
            account.BackupCodeUsed = false;
            await UpdateConfigurationAsync(account);
        }
    }

    public string GenerateBackupCode()
    {
        const string validChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"; // Base32 characters
        var random = new Random();
        var chars = new char[16];

        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] = validChars[random.Next(validChars.Length)];
        }

        return new string(chars);
    }

    #endregion

}