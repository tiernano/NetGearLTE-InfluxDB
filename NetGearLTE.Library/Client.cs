using Flurl.Http;
using Serilog;
using System;
using System.Text.RegularExpressions;

namespace NetGearLTE.Library
{
    public class Client
    {
        private readonly IFlurlClient mFlurlClient;
        private readonly string password;
        private CookieJar jar;

        public Client(string BaseURL, string Password)
        {
            password = Password;

            mFlurlClient = new FlurlClient(BaseURL);
            mFlurlClient.WithHeader("Accept", "application/json");

            // Log the path only: the login URL's query string holds the password.
            mFlurlClient.BeforeCall(call => Log.Logger.Debug($"Calling Netgear {call.Request.Url.Path}"));
            mFlurlClient.AfterCall(call =>
                Log.Logger.Debug($"called Netgear with {call.Response?.StatusCode} in {call.Duration}"));
        }

        public Model GetModel()
        {
            try
            {
                if (jar == null)
                {
                    Login();
                }

                string json = mFlurlClient.Request("/api/model.json").WithCookies(jar).SetQueryParam("internalapi", "1")
                    .GetStringAsync().GetAwaiter().GetResult();
                return Model.Parse(json);
            }
            catch
            {
                // The session ends when the modem restarts, so log in again next time.
                jar = null;
                throw;
            }
        }

        private void Login()
        {
            string response = mFlurlClient.Request().WithCookies(out CookieJar cookies).GetStringAsync().GetAwaiter().GetResult();

            Match match = Regex.Match(response, "name=\"token\" value=\"(.*?)\"");
            if (!match.Success)
            {
                throw new Exception("Did not get token from URL");
            }

            try
            {
                mFlurlClient.Request("Forms/config").WithCookies(cookies)
                    .SetQueryParam("session.password", password).SetQueryParam("token", match.Groups[1].Value)
                    .GetAsync().GetAwaiter().GetResult();
            }
            catch (FlurlHttpException ex)
            {
                // Flurl's message includes the full URL, and so the password. Do not pass it on.
                throw new Exception($"Login to the modem failed (HTTP status: {ex.StatusCode?.ToString() ?? "no response"})");
            }

            jar = cookies;
        }
    }
}
