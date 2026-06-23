using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EvBoxScrewdrivers
{
    public class ApiJems
    {
        public static string Token { get; private set; }
        public static DateTime TokenCreationTime { get; private set; }

        private readonly string _server;
        private readonly string _username;
        private readonly string _password;

        // Shared HttpClient – should be reused, not created per request
        private static readonly HttpClient _httpClient = new HttpClient();

        public ApiJems(string server, string username, string password)
        {
            _server = server.TrimEnd('/');
            _username = username;
            _password = password;
        }

        // ------------------------------------------------------------------ //
        //  Answer – simple result wrapper (unchanged contract)
        // ------------------------------------------------------------------ //
        public struct Answer
        {
            public bool Status { get; set; }
            public string Message { get; set; }
            public string ApiInfo { get; set; }
        }

        private static Answer ReturnAnswer(bool status, string message, string apiInfo = null)
            => new Answer { Status = status, Message = message, ApiInfo = apiInfo };

        // ------------------------------------------------------------------ //
        //  ExecuteApiBody  (was using cookie-based auth + optional JSON body)
        // ------------------------------------------------------------------ //
        /// <summary>
        /// Sends an HTTP request with an optional UserToken cookie and JSON body.
        /// Returns (responseContent, elapsedSeconds) or throws on network error.
        /// </summary>
        public (string content, bool isSuccess, HttpStatusCode statusCode, string elapsedTime)
            ExecuteApiBody(string token, string resource, HttpMethod method, object jsonBody = null)
        {
            var url = BuildUrl(resource);
            using var request = new HttpRequestMessage(method, url);

            // Cookie auth
            if (token != null)
                request.Headers.Add("Cookie", $"UserToken={token}");

            // Body
            if (jsonBody != null)
            {
                string json = SerializeBody(jsonBody);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            var sw = Stopwatch.StartNew();
            using var response = _httpClient.SendAsync(request).GetAwaiter().GetResult();
            sw.Stop();

            string elapsed = sw.Elapsed.TotalSeconds.ToString("F3");
            string content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

            Save.WriteActualSnToTxt(
                $"{JEMS.JemsEndpointsMethods.Id}> {DateTime.Now}> {elapsed}s> {resource}> {jsonBody}> {content}",
                "apiTime2");

            return (content, response.IsSuccessStatusCode, response.StatusCode, elapsed);
        }

        // ------------------------------------------------------------------ //
        //  ExecuteApi  (was used only for GetToken – Basic auth, no body)
        // ------------------------------------------------------------------ //
        /// <summary>
        /// Sends a request with HTTP Basic authentication (used for token acquisition).
        /// </summary>
        public (string content, bool isSuccess, HttpStatusCode statusCode, string elapsedTime)
            ExecuteApi(string resource, HttpMethod method, string username = null, string password = null, string token = null, object jsonBody = null)
        {
            var url = BuildUrl(resource);
            using var request = new HttpRequestMessage(method, url);

            if (token != null)
            {
                request.Headers.Add("Cookie", $"UserToken={token}");
            }
            else if (username != null && password != null)
            {
                var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{username}:{password}"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            }

            if (jsonBody != null)
            {
                string json = SerializeBody(jsonBody);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            var sw = Stopwatch.StartNew();
            using var response = _httpClient.SendAsync(request).GetAwaiter().GetResult();
            sw.Stop();

            string elapsed = sw.Elapsed.TotalSeconds.ToString("F3");
            string content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

            return (content, response.IsSuccessStatusCode, response.StatusCode, elapsed);
        }

        // ------------------------------------------------------------------ //
        //  GetTokenSync
        // ------------------------------------------------------------------ //
        /// <summary>
        /// Acquires a session token via AD sign-in endpoint.
        /// Throws <see cref="InvalidOperationException"/> on failure instead of
        /// showing a MessageBox – let the caller decide how to display errors.
        /// </summary>
        public Answer GetTokenSync()
        {
            var (content, isSuccess, statusCode, elapsed) =
                ExecuteApi("/api/user/adsignin", HttpMethod.Get, _username, _password);

            bool parsed = false;
            string tokenValue = content;

            if (isSuccess && content.Contains('=') && content.Contains(';'))
            {
                string[] parts = content.Split(new[] { '=' }, 2);
                if (parts.Length == 2)
                {
                    tokenValue = parts[1];
                    int lastSemi = tokenValue.LastIndexOf(';');
                    if (lastSemi >= 0)
                        tokenValue = tokenValue.Substring(0, lastSemi);
                    parsed = true;
                }
            }

            string apiInfo = $"GetToken; {elapsed}s; TokenReceived={parsed}; StatusCode={statusCode}";

            if (!parsed)
                throw new InvalidOperationException($"Nie uda³o siê pobraæ tokena. {apiInfo}");

            Token = tokenValue;
            TokenCreationTime = DateTime.Now;
            return ReturnAnswer(true, tokenValue, apiInfo);
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //
        private string BuildUrl(string resource)
        {
            // Avoid double slashes when resource already starts with /
            string rel = resource.TrimStart('/');
            return $"{_server}/{rel}";
        }

        private static string SerializeBody(object body)
        {
            return body switch
            {
                JObject jo => jo.ToString(),
                string s => s,
                _ => JsonConvert.SerializeObject(body)
            };
        }
    }
}