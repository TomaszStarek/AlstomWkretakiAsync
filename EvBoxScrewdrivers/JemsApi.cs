using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;
using MESwebservice;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq; 

namespace EvBoxScrewdrivers;
public class JemsApi 
{
    private static readonly string baseUrl = "https://kwi-prd.jemsms.corp.jabil.org/api-external-api/";
    private static readonly string cookieName = "UserToken";
    private static readonly string apiLogin = "SVCKWI_JEMSMSAPIPRD";
    private static readonly string apiPassword = "a)hcul3f!@~@nK5KdZcV5TGzI";
    public static bool dataRecived;


    public static string token { get; private set; }
    public static DateTime tokenTime { get; private set; }
    

    public static async Task <bool> GetToken()
    {
        string endpoint = "api/user/signin";
        var cookieContainer = new CookieContainer(); // Nowy pusty CookieContainer
        var handler = new HttpClientHandler

        {
            CookieContainer = cookieContainer,
            UseCookies = false
        };
        using (HttpClient client = new HttpClient())
        {
            client.BaseAddress = new Uri(baseUrl);
            

            // Setup basic authentication
            var authToken = Encoding.ASCII.GetBytes($"{apiLogin}:{apiPassword}");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authToken));

            // Prepare request
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, endpoint);

            // Send request
            HttpResponseMessage response = await client.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                // Read token from response

                string rawToken = await response.Content.ReadAsStringAsync();
                tokenTime = DateTime.Now; 

                // Process token to remove "UserToken=" and ";" at the end
                token = rawToken.Replace("UserToken=", "").TrimEnd(';');

                // Save token as cookie
                // token jest wpisywany bezpośrednio ze zmiennej
                //cookieContainer.Add(new Uri(baseUrl), new Cookie(cookieName, token));
                //handler.UseCookies = true;
                //MessageBox.Show($"Token obtained at: {tokenTime}\nToken: {token}", "Success");
                //Store cookie container somewhere if needed (e.g., for future requests)


                MainWindow.jemsApiToken = token;
                MainWindow.jemsApiTokenTime = tokenTime;

                return true;
            }
            else
            {
                throw new Exception($"Error: {response.ReasonPhrase}");
            }
        }
    }
    // metoda dla zapytań asynchronicznych gdzie aplikacja działa dalej nie czekając na odpowiedź,
    public static async Task<string> GetDataAsync(string endpoint, string key1, string value1, string key2, string value2, string responseKey)
    {
        // Sprawdzenie i wymiana tokena co 8 godzin przed wysłaniem zapytania
        if ((DateTime.Now - tokenTime).TotalHours > 8)
        {
            bool tokenObtained = await GetToken();
            if (!tokenObtained)
            {
                MessageBox.Show("Nie udało się odświeżyć tokena", "Błąd");
                return null;
            }
        }

        // Budowa zapytania do API
        using (var client = new HttpClient())
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{endpoint}?{key1}={value1}&{key2}={value2}");
            request.Headers.Add("Cookie", $"UserToken={token}");

            // Wyświetlanie pełnej wartości zapytania dla testu
            string fullRequestUri = request.RequestUri.ToString();
            //MessageBox.Show($"Pełna wartość zapytania: {fullRequestUri}", "Request Info");

            var response = await client.SendAsync(request);

            // Upewnienie się, że zapytanie się powiodło
            if (response.IsSuccessStatusCode)
            {
                // Odczytanie odpowiedzi jako string
                string jsonResponse = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"JSON response: {jsonResponse}");

                // Parsowanie odpowiedzi JSON
                JToken json = JToken.Parse(jsonResponse);

                string result = null;
                if (json is JObject)
                {
                    result = json[responseKey]?.ToString();
                }
                else if (json is JArray)
                {
                    var firstObject = json.First as JObject;
                    if (firstObject != null)
                    {
                        result = firstObject[responseKey]?.ToString();
                    }
                }

                dataRecived = true;
                return result;
            }
            else
            {
                MessageBox.Show($"Error GetData: {response.ReasonPhrase}", "Error");
                return null; // Zwraca null, jeśli zapytanie się nie powiodło
            }
        }
    }


    // ta metoda działa, ale nie jest asynchroniczna i może blokowac aplikację, 
    // co się wydarzy przy błedach z połączeniem? 
    public static string GetData(string endpoint, string key1, string value1, string key2, string value2, string responseKey)
    {
        // Sprawdzenie i wymiana tokena co 8 godzin przed wysłaniem zapytania
        if ((DateTime.Now - tokenTime).TotalHours > 8)
        {
            bool tokenObtained = GetToken().Result;
            if (!tokenObtained)
            {
                MessageBox.Show("JemsApi.GetData:  Nie udało się odświeżyć tokena", "Błąd");
                return null;
            }
        }

        // Budowa zapytania do API
        using (var client = new HttpClient())
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{endpoint}?{key1}={value1}&{key2}={value2}");
            request.Headers.Add("Cookie", $"UserToken={token}");

            // Wyświetlanie pełnej wartości zapytania
            string fullRequestUri = request.RequestUri.ToString();
            //MessageBox.Show($"Pełna wartość zapytania: {fullRequestUri}", "Request Info");

            var response = client.SendAsync(request).Result;

            // Upewnienie się, że zapytanie się powiodło
            if (response.IsSuccessStatusCode)
            {
                // Odczytanie odpowiedzi jako string
                string jsonResponse = response.Content.ReadAsStringAsync().Result;
                //MessageBox.Show($"JSON response: {jsonResponse}");

                // Parsowanie odpowiedzi JSON
                JToken json = JToken.Parse(jsonResponse);

                string result = null;
                if (json is JObject)
                {
                    result = json[responseKey]?.ToString();
                }
                else if (json is JArray)
                {
                    var firstObject = json.First as JObject;
                    if (firstObject != null)
                    {
                        result = firstObject[responseKey]?.ToString();
                    }
                }

                dataRecived = true;
                return result;
            }
            else
            {
                MessageBox.Show($"JemsApi.GetData: {response.ReasonPhrase}", "Error");
                return null; // Zwraca null, jeśli zapytanie się nie powiodło
            }
        }
    }


    // metoda do sprawdzania konkretnego Atrybutu w /Wips/Attributes
        public static string GetDataWipAttributes(string serialNumber, string attributeName)
         

        {
        string endpoint = @"/api/Wips/attributes";
        string key1 = "SiteName";
        string value1 = "kwidzyn";
        string key2 = "SerialNumber";

            // Sprawdzenie i wymiana tokena co 8 godzin przed wysłaniem zapytania
            if ((DateTime.Now - tokenTime).TotalHours > 8)
            {
                bool tokenObtained = GetToken().Result;
                if (!tokenObtained)
                {
                    MessageBox.Show("JemsApi.GetData:  Nie udało się odświeżyć tokena", "Błąd");
                    return null;
                }
            }

            // Budowa zapytania do API
            using (var client = new HttpClient())
            {
                var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{endpoint}?{key1}={value1}&{key2}={serialNumber}");
                request.Headers.Add("Cookie", $"UserToken={token}");

                // Wyświetlanie pełnej wartości zapytania
                string fullRequestUri = request.RequestUri.ToString();
                //MessageBox.Show($"Pełna wartość zapytania: {fullRequestUri}", "Request Info");

                var response = client.SendAsync(request).Result;

                // Upewnienie się, że zapytanie się powiodło
                if (response.IsSuccessStatusCode)
                {
                    // Odczytanie odpowiedzi jako string
                    string jsonResponse = response.Content.ReadAsStringAsync().Result;
                    //MessageBox.Show($"JSON response: {jsonResponse}");

                    // Parsowanie odpowiedzi JSON
                    JToken json = JToken.Parse(jsonResponse);

                    string result = null;
                    if (json is JObject)
                    {
                        // Znajdowanie odpowiedniego obiektu w WipAttributes
                        var wipAttributes = json["Wips"]?[0]?["WipAttributes"];
                        if (wipAttributes is JArray)
                        {
                            foreach (var attribute in wipAttributes)
                            {
                                if (attribute["AttributeName"]?.ToString() == attributeName)
                                {
                                    result = attribute["AttributeValue"]?.ToString();
                                    break;
                                }
                            }
                        }
                    }

                    dataRecived = true;
                    return result;
                }
                else
                {
                    MessageBox.Show($"JemsApi.GetData: {response.ReasonPhrase}", "Error");
                    return null; // Zwraca null, jeśli zapytanie się nie powiodło
                }
            }

        }


    public static double GetDataRouteStepTimeDifference(string serialNumber, string routeStepName)


    {
        string endpoint = @"/api/Wips/OperationHistories";
        string key1 = "SiteName";
        string value1 = "kwidzyn";
        string key2 = "SerialNumber";

        // Sprawdzenie i wymiana tokena co 8 godzin przed wysłaniem zapytania
        if ((DateTime.Now - tokenTime).TotalHours > 8)
        {
            bool tokenObtained = GetToken().Result;
            if (!tokenObtained)
            {
                MessageBox.Show("GetDataRouteStepTimeDifferenc:  Nie udało się odświeżyć tokena", "Błąd");
                return 0;
            }
        }

        // Budowa zapytania do API
        using (var client = new HttpClient())
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{endpoint}?{key1}={value1}&{key2}={serialNumber}");
            request.Headers.Add("Cookie", $"UserToken={token}");

            // Wyświetlanie pełnej wartości zapytania
            string fullRequestUri = request.RequestUri.ToString();
            //MessageBox.Show($"Pełna wartość zapytania: {fullRequestUri}", "Request Info");

            var response = client.SendAsync(request).Result;

            // Upewnienie się, że zapytanie się powiodło
            if (response.IsSuccessStatusCode)
            {
                // Odczytanie odpowiedzi jako string
                string jsonResponse = response.Content.ReadAsStringAsync().Result;
                //MessageBox.Show($"JSON response: {jsonResponse}");

                // Parsowanie odpowiedzi JSON
                JToken json = JToken.Parse(jsonResponse);
                double differenceInMinutes = 0;
                string valueSought = null;
                if (json is JObject)
                {
                    // Znajdowanie odpowiedniego obiektu w WipAttributes
                    var wipOperationHistories = json["Wips"]?[0]?["OperationHistories"];
                    if (wipOperationHistories is JArray)
                    {
                        foreach (var step in wipOperationHistories)
                        {
                            if (step["RouteStepName"]?.ToString() == routeStepName)
                            {
                                valueSought = step["EndDateTime"]?.ToString();
                                try
                                {
                                    DateTime stepEndTime = DateTime.Parse(valueSought);
                                    differenceInMinutes = (DateTime.Now - stepEndTime).TotalMinutes;                              
                                }
                                catch (FormatException)
                                {
                                    MessageBox.Show("{0}: Bad Format w JemsApi.GetDataRouteStepTimeDifference");
                                    return 0; // Zwraca zero, jeśli zapytanie się nie powiodło
                                }
                                catch (OverflowException)
                                {
                                    MessageBox.Show("{0}: Overflow w w JemsApi.GetDataRouteStepTimeDifference");
                                    return 0; // Zwraca zero, jeśli zapytanie się nie powiodło
                                }
                                break;
                            }
                        }
                    }
                }

                dataRecived = true;

                return differenceInMinutes;
            }
            else
            {
                MessageBox.Show($"JemsApi.GetData: {response.ReasonPhrase}", "Error");
                return 0; // Zwraca zero, jeśli zapytanie się nie powiodło
            }
        }

    }
    public static int GetDataRouteStep(string serialNumber, string routeStepName)


    {
        string endpoint = @"api/Wips/OperationHistories";
        string key1 = "SiteName";
        string value1 = "kwidzyn";
        string key2 = "SerialNumber";
        const int M_NIENARODZONY = 0;
        const int M_BRAKPOLACZENIA = 3;
        const int M_BRAK_KROKU = 2;
        const int M_PASS = 1;
        const int M_FAIL = 4;

        // Sprawdzenie i wymiana tokena co 8 godzin przed wysłaniem zapytania
        if ((DateTime.Now - tokenTime).TotalHours > 8)
        {
            bool tokenObtained = GetToken().Result;
            if (!tokenObtained)
            {
                MessageBox.Show("GetDataRouteStep:  Nie udało się odświeżyć tokena", "Błąd");
                return 0;
            }
        }

        // Budowa zapytania do API
        using (var client = new HttpClient())
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{endpoint}?{key1}={value1}&{key2}={serialNumber}");
            request.Headers.Add("Cookie", $"UserToken={token}");

            // Wyświetlanie pełnej wartości zapytania
            string fullRequestUri = request.RequestUri.ToString();
            //MessageBox.Show($"Pełna wartość zapytania: {fullRequestUri}", "Request Info");


            var response = client.SendAsync(request).Result;

            // Upewnienie się, że zapytanie się powiodło
            if (response.IsSuccessStatusCode)
            {
                // Odczytanie odpowiedzi jako string
                string jsonResponse = response.Content.ReadAsStringAsync().Result;


                // Parsowanie odpowiedzi JSON
                JToken json = JToken.Parse(jsonResponse);
                string valueSought = null;
                bool found = false;
                String foundLastStatus = null;

                if (json is JObject)
                {
                    // Znajdowanie odpowiedniego obiektu w WipAttributes
                    var wipOperationHistories = json["Wips"]?[0]?["OperationHistories"];
                    if (wipOperationHistories is JArray)
                    {
                        foreach (var step in wipOperationHistories)
                        {
                            if (step["RouteStepName"]?.ToString() == routeStepName)

                            {
                                valueSought = step["OperationStatus"]?.ToString();
                                found = true;
                                try
                                {

                                    if (valueSought == "Pass")
                                    {
                                        foundLastStatus = "Pass";
                                        //return M_PASS;
                                    }
                                    else
                                    {
                                        foundLastStatus = "Fail";
                                        //return M_FAIL;
                                    }

                                }
                                catch (FormatException)
                                {
                                    MessageBox.Show("{0}: Bad Format w JemsApi.GetDataRouteStep");

                                }
                                catch (OverflowException)
                                {
                                    MessageBox.Show("{0}: Overflow w w JemsApi.GetDataRouteStep");

                                }

                            }
                        }
                        if (found == false) { return M_BRAK_KROKU; }
                        if (foundLastStatus == "Pass") { return M_PASS; }
                        else { return M_FAIL; }

                    }
                }

                dataRecived = true;

                return M_NIENARODZONY;
            }
            else
            {
                MessageBox.Show($"JemsApi.GetData: {response.ReasonPhrase}", "Error");
                if (response.ReasonPhrase == "Bad Request")
                {

                    return M_NIENARODZONY;
                }
                else
                {
                    return M_BRAKPOLACZENIA;
                }
            }
        }

    }

}
