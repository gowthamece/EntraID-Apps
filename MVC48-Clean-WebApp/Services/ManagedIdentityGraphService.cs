using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using MVC48.Clean.WebApp.Models;

namespace MVC48.Clean.WebApp.Services
{
    public class ManagedIdentityGraphService
    {
        private const string ImdsEndpoint = "http://169.254.169.254/metadata/identity/oauth2/token";
        private const string GraphEndpoint = "https://graph.microsoft.com/v1.0/users?$top=20&$select=id,displayName,userPrincipalName,mail,jobTitle,department,accountEnabled";
        private const string ExpectedTenantId = "b8f1747e-93a5-4b5b-8abc-91ce417dd3d6";

        public async Task<DirectoryUsersResult> GetFirstTwentyUsersAsync()
        {
            try
            {
                var accessToken = await GetManagedIdentityTokenAsync();
                var tokenTenantId = GetTokenTenantId(accessToken);

                if (!string.IsNullOrWhiteSpace(tokenTenantId)
                    && !string.Equals(tokenTenantId, ExpectedTenantId, StringComparison.OrdinalIgnoreCase))
                {
                    return new DirectoryUsersResult
                    {
                        TokenTenantId = tokenTenantId,
                        ErrorMessage = "The managed identity Graph token belongs to tenant " + tokenTenantId
                            + ", not the expected tenant " + ExpectedTenantId + "."
                    };
                }

                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                    using (var response = await client.GetAsync(GraphEndpoint))
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            return new DirectoryUsersResult
                            {
                                ErrorMessage = BuildGraphErrorMessage(response.StatusCode, responseBody)
                            };
                        }

                        var result = ParseUsers(responseBody);
                        result.TokenTenantId = tokenTenantId;
                        result.ReturnedUserCount = result.Users == null ? 0 : result.Users.Length;
                        return result;
                    }
                }
            }
            catch (Exception ex)
            {
                return new DirectoryUsersResult
                {
                    ErrorMessage = ex.Message
                };
            }
        }

        private static async Task<string> GetManagedIdentityTokenAsync()
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                var uri = ImdsEndpoint
                    + "?api-version=2018-02-01"
                    + "&resource=" + Uri.EscapeDataString("https://graph.microsoft.com/");

                using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
                {
                    request.Headers.Add("Metadata", "true");

                    using (var response = await client.SendAsync(request))
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            throw new InvalidOperationException(
                                "Managed identity token request failed (" + (int)response.StatusCode + "): " + responseBody);
                        }

                        var tokenResponse = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(responseBody);
                        object accessToken;
                        if (!tokenResponse.TryGetValue("access_token", out accessToken))
                        {
                            throw new InvalidOperationException("The managed identity token response did not contain an access_token.");
                        }

                        return Convert.ToString(accessToken);
                    }
                }
            }
        }

        private static string GetTokenTenantId(string accessToken)
        {
            try
            {
                var parts = accessToken.Split('.');
                if (parts.Length < 2)
                {
                    return null;
                }

                var payload = parts[1].Replace('-', '+').Replace('_', '/');
                payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

                var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload));
                var claims = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);

                object tenantId;
                return claims.TryGetValue("tid", out tenantId)
                    ? Convert.ToString(tenantId)
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private static DirectoryUsersResult ParseUsers(string responseBody)
        {
            var graphResponse = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(responseBody);
            object valueObject;
            if (!graphResponse.TryGetValue("value", out valueObject))
            {
                return new DirectoryUsersResult
                {
                    ErrorMessage = "Microsoft Graph returned an unexpected response without a value collection."
                };
            }

            var values = valueObject as IEnumerable;
            var users = new List<DirectoryUser>();

            if (values != null)
            {
                foreach (var itemObject in values)
                {
                    var item = itemObject as Dictionary<string, object>;
                    if (item == null)
                    {
                        continue;
                    }

                    users.Add(new DirectoryUser
                    {
                        Id = GetString(item, "id"),
                        DisplayName = GetString(item, "displayName"),
                        UserPrincipalName = GetString(item, "userPrincipalName"),
                        Mail = GetString(item, "mail"),
                        JobTitle = GetString(item, "jobTitle"),
                        Department = GetString(item, "department"),
                        AccountEnabled = GetNullableBoolean(item, "accountEnabled")
                    });
                }
            }

            return new DirectoryUsersResult { Users = users.ToArray() };
        }

        private static string BuildGraphErrorMessage(HttpStatusCode statusCode, string responseBody)
        {
            try
            {
                var json = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(responseBody);
                object errorObject;
                if (json.TryGetValue("error", out errorObject))
                {
                    var error = errorObject as Dictionary<string, object>;
                    if (error != null)
                    {
                        var code = GetString(error, "code");
                        var message = GetString(error, "message");
                        return "Microsoft Graph returned " + (int)statusCode + " " + statusCode + ": " + code
                            + (string.IsNullOrWhiteSpace(message) ? "" : " - " + StripHtml(message));
                    }
                }
            }
            catch
            {
            }

            return "Microsoft Graph returned " + (int)statusCode + " " + statusCode + ". " + StripHtml(responseBody);
        }

        private static string GetString(Dictionary<string, object> source, string key)
        {
            object value;
            return source.TryGetValue(key, out value) && value != null
                ? Convert.ToString(value)
                : string.Empty;
        }

        private static bool? GetNullableBoolean(Dictionary<string, object> source, string key)
        {
            object value;
            if (!source.TryGetValue(key, out value) || value == null)
            {
                return null;
            }

            bool result;
            return bool.TryParse(Convert.ToString(value), out result) ? (bool?)result : null;
        }

        private static string StripHtml(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : Regex.Replace(value, "<[^>]+>", string.Empty);
        }
    }
}
