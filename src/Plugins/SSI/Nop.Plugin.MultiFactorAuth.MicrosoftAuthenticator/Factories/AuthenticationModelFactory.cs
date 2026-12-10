using Nop.Core;
using OtpNet;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Settings;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Factories;

public class AuthenticationModelFactory
{
    #region Fields

    protected readonly MicrosoftAuthenticatorService _microsoftAuthenticatorService;
    protected readonly MicrosoftAuthenticatorSettings _MicrosoftAuthenticatorSettings;
    protected readonly IWorkContext _workContext;
    private readonly MicrosoftAuthenticatorSettings _microsoftAuthenticatorSettings;

    #endregion

    #region Ctor

    public AuthenticationModelFactory(IWorkContext workContext,
        MicrosoftAuthenticatorService MicrosoftAuthenticatorService,
        MicrosoftAuthenticatorSettings MicrosoftAuthenticatorSettings,
        MicrosoftAuthenticatorSettings microsoftAuthenticatorSettings)
    {
        _workContext = workContext;
        _microsoftAuthenticatorService = MicrosoftAuthenticatorService;
        _MicrosoftAuthenticatorSettings = MicrosoftAuthenticatorSettings;
        _microsoftAuthenticatorSettings = microsoftAuthenticatorSettings;
    }

    #endregion

    #region Methods

    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<AuthModel> PrepareAuthModel(AuthModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        // 1. Generate a new Base32 secret key
        var keyBytes = KeyGeneration.GenerateRandomKey(20); // 160-bit key
        var secretkey = Base32Encoding.ToString(keyBytes);  // Microsoft Authenticator uses Base32

        // 2. Generate QR code from the key
        var qrCodeBase64 = await _microsoftAuthenticatorService.GenerateSetupQRCodeAsync(secretkey);

        // 3. Get current customer info
        var customer = await _workContext.GetCurrentCustomerAsync();

        // 4. Fill model
        model.SecretKey = secretkey;
        model.Account = $"{_microsoftAuthenticatorSettings.BusinessPrefix} ({customer.Email})";
        model.ManualEntryQrCode = secretkey; // Used if user enters key manually
        model.QrCodeImageUrl = $"data:image/png;base64,{qrCodeBase64}"; // Embeddable QR image

        return model;
    }


    #endregion
}