using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HtmlAgilityPack;

namespace Optimization.Services
{
    public class RjObrienService
    {
        public async Task<double> GetMaintenanceMarginRequirementAsync()
        {
            try
            {
                const string userName = "REDACTED";
                const string password = "REDACTED";
                const string baseUrl = "https://portal.rjobrien.com/";
                const string requestUri = "/Account/Login";
                const string returnUrl = "/IIQ/Snapshot/Index?redir=1&acctview=3&accountnum=";
                const string referer = "https://portal.rjobrien.com/IIQ/Account/Login?ReturnUrl=%2fIIQ%2fSnapshot%2fIndex%3fredir%3d1%26acctview%3d3%26accountnum%3d&redir=1&acctview=3&accountnum=";

                using (var handler = new HttpClientHandler { CookieContainer = new CookieContainer() })
                {
                    using (var client = new HttpClient(handler) { BaseAddress = new Uri(baseUrl) })
                    {
                        // Retrieve base page to set any cookies needed before login
                        var homePageResult = client.GetAsync("/");
                        homePageResult.Result.EnsureSuccessStatusCode();

                        // Build login request
                        var content = BuildRequest(client);

                        // Post login request with redirect to Account Summary
                        var result = await client.PostAsync(requestUri, content);
                        result.EnsureSuccessStatusCode();

                        // Parse result from the Account Summary page
                        var html = await result.Content.ReadAsStringAsync();
                        return ParseMaintenanceMarginRequirementFromResponse(html);
                    }
                }

                #region Local Methods

                FormUrlEncodedContent BuildRequest(HttpClient client)
                {
                    client.DefaultRequestHeaders.Add("Origin", baseUrl);
                    client.DefaultRequestHeaders.Add("Connection", "keep-alive");
                    client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.9");
                    client.DefaultRequestHeaders.Add("Referer", referer);
                    client.DefaultRequestHeaders.Add("Upgrade-Insecure-Requests", "1");
                    client.DefaultRequestHeaders.Add("Cache-Control", "max-age=0");
                    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/87.0.4280.141 Safari/537.36");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-origin");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-Mode", "navigate");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-User", "?1");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-Dest", "document");
                    client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate, br");
                    client.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");

                    var content = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("UserName", userName),
                        new KeyValuePair<string, string>("Password", password),
                        new KeyValuePair<string, string>("SaveMyUserName", "false"),
                        new KeyValuePair<string, string>("AuthType", "Custom"),
                        new KeyValuePair<string, string>("ReturnUrlNew", returnUrl)
                    });

                    return content;
                }

                double ParseMaintenanceMarginRequirementFromResponse(string html)
                {
                    // Load html document
                    var htmlDocument = new HtmlDocument();
                    htmlDocument.LoadHtml(html);

                    // Throw an exception if we are not on the Account Summary page
                    VerifyAccountSummaryHtml(htmlDocument);

                    // Find all table cells in the document
                    var cells = htmlDocument.DocumentNode.SelectNodes("//div[@id='BalanceSnapshot']//table//tr//td");

                    // Find the cell which contains the string "Maintenance Margin Requirement:"
                    var targetTextCell = cells.FirstOrDefault(i => i.InnerText.Contains("Maintenance Margin Requirement:"));
                    if (targetTextCell == null)
                    {
                        throw new Exception(@"Table cell not found with the text: ""Maintenance Margin Requirement:""");
                    }

                    // Get index targetTextCell 
                    var targetTextCellIndex = cells.IndexOf(targetTextCell);

                    // Get value cell two over from text cell
                    var targetValueCellIndex = targetTextCellIndex + 2;
                    var targetValueCell = cells[targetValueCellIndex];

                    // Capture value from cell, removing everything except digits and the decimal place
                    var digitsAndDecimalPointOnly = new Regex(@"[^\d.]");
                    var parsedValue = digitsAndDecimalPointOnly.Replace(targetValueCell.InnerText, "");

                    var parseWasSuccessful = double.TryParse(parsedValue, out var maintenanceMarginRequirement);
                    if (parseWasSuccessful)
                    {
                        return maintenanceMarginRequirement;
                    }

                    throw new Exception($"Attempting to convert {parsedValue} into a double failed");
                }

                void VerifyAccountSummaryHtml(HtmlDocument htmlDocument)
                {
                    var titleNodes = htmlDocument.DocumentNode.SelectNodes("//title");
                    if (!titleNodes.Any())
                    {
                        throw new Exception("Incorrect page parsed");
                    }

                    var title = titleNodes[0].InnerText;

                    if (title.StartsWith("Account Summary"))
                    {
                        return;
                    }

                    throw new Exception($"Incorrect page parsed: {title}");
                }

                #endregion
            }
            catch (Exception exception)
            {
                Console.WriteLine(exception);
                throw;
            }
        }
    }
}