using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

using Nop.Core.Domain.Customers;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Helper
{
    public static class CookieHelper
    {
        #region Property

        private const string TrustedDeviceCookie = "MFA.Trusted";

        #endregion

        #region Method

        public static void SetTrustedDevice(HttpResponse response, HttpRequest request, IDataProtector protector, Customer customer, int days)
        {
            if (customer == null)
                return;

            // Load existing cookie
            var dict = new Dictionary<string, string>();
            if (request.Cookies.TryGetValue(TrustedDeviceCookie, out var existing))
            {
                try
                {
                    var decrypted = protector.Unprotect(existing);
                    dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(decrypted) ?? new Dictionary<string, string>();
                }
                catch
                {
                    dict = new Dictionary<string, string>();
                }
            }

            dict[customer.Id.ToString()] = "trusted";

            var json = JsonConvert.SerializeObject(dict);
            var encrypted = protector.Protect(json);

            response.Cookies.Append(TrustedDeviceCookie, encrypted, new CookieOptions
            {
                Expires = DateTime.Now.AddDays(days),
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict
            });
        }

        public static bool IsTrustedDevice(HttpRequest request, IDataProtector protector, Customer customer)
        {
            if (customer == null)
                return false;

            if (request.Cookies.TryGetValue(TrustedDeviceCookie, out var encrypted))
            {
                try
                {
                    var decrypted = protector.Unprotect(encrypted);
                    var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(decrypted);

                    return dict != null && dict.ContainsKey(customer.Id.ToString());
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        public static void RemoveTrustedDevice(HttpResponse response)
        {
            response.Cookies.Delete(TrustedDeviceCookie);
        }

        #endregion
    }
}
