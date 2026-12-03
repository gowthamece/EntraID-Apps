using Azure.Core;
using Azure.Identity;
using Microsoft.Graph;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace GraphManagedIdentityNet48.Controllers
{
    public class HomeController : Controller
    {
        internal static readonly string[] GraphScopes = { "https://graph.microsoft.com/.default" };

        public async Task<ActionResult> Index()
        {
            var model = new HomeIndexViewModel();

            try
            {
                var credential = new ManagedIdentityCredential();
                AccessToken token = credential.GetToken(new TokenRequestContext(GraphScopes), CancellationToken.None);
                model.DecodedManagedIdentityPayload = DecodeJwtPayload(token.Token);

                var graphClient = new GraphServiceClient(
                    new HttpClient(new ManagedIdentityAuthHandler(credential)),
                    "https://graph.microsoft.com/v1.0");

                var usersPage = await graphClient.Users
                    .Request()
                    .Select("id,displayName,userPrincipalName,mail")
                    .Top(1)
                    .GetAsync();

                var firstUser = usersPage?.CurrentPage?.FirstOrDefault();
                if (firstUser != null)
                {
                    model.FirstGraphUser = new GraphUserSummary
                    {
                        Id = firstUser.Id,
                        DisplayName = firstUser.DisplayName,
                        UserPrincipalName = firstUser.UserPrincipalName,
                        Mail = firstUser.Mail
                    };
                }
            }
            catch (Exception ex)
            {
                model.ErrorMessage = ex.Message;
            }

            return View(model);
        }

        public ActionResult Users()
        {
            return RedirectToAction("Index");
        }

        private static string DecodeJwtPayload(string jwt)
        {
            if (string.IsNullOrWhiteSpace(jwt))
            {
                return string.Empty;
            }

            var parts = jwt.Split('.');
            if (parts.Length < 2)
            {
                return string.Empty;
            }

            var payload = parts[1]
                .Replace('-', '+')
                .Replace('_', '/');

            switch (payload.Length % 4)
            {
                case 2:
                    payload += "==";
                    break;
                case 3:
                    payload += "=";
                    break;
            }

            var bytes = Convert.FromBase64String(payload);
            return Encoding.UTF8.GetString(bytes);
        }
    }

    internal sealed class ManagedIdentityAuthHandler : DelegatingHandler
    {
        private readonly ManagedIdentityCredential _credential;

        public ManagedIdentityAuthHandler(ManagedIdentityCredential credential)
            : base(new HttpClientHandler())
        {
            _credential = credential;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = _credential.GetToken(new TokenRequestContext(HomeController.GraphScopes), cancellationToken);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            return base.SendAsync(request, cancellationToken);
        }
    }

    public class HomeIndexViewModel
    {
        public string DecodedManagedIdentityPayload { get; set; }

        public GraphUserSummary FirstGraphUser { get; set; }

        public string ErrorMessage { get; set; }
    }

    public class GraphUserSummary
    {
        public string Id { get; set; }

        public string DisplayName { get; set; }

        public string UserPrincipalName { get; set; }

        public string Mail { get; set; }
    }
}
