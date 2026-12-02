using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace AccessoriesStore.Tests
{
    public class UploadFile
    {
        public string FieldName { get; set; } = "files";
        public string FileName { get; set; } = "";
        public byte[] Bytes { get; set; } = new byte[0];
    }

    // Opens a page, reads the anti-forgery token from its form, then posts the form like a real browser.
    public static class FormHelper
    {
        private static async Task<string> GetTokenAsync(HttpClient client, string formPageUrl)
        {
            var page = await client.GetAsync(formPageUrl);
            var html = await page.Content.ReadAsStringAsync();

            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            if (!match.Success)
            {
                throw new InvalidOperationException("No anti-forgery token was found on " + formPageUrl);
            }

            return WebUtility.HtmlDecode(match.Groups[1].Value);
        }

        public static async Task<HttpResponseMessage> PostWithTokenAsync(
            HttpClient client, string formPageUrl, string postUrl, Dictionary<string, string> fields)
        {
            string token = await GetTokenAsync(client, formPageUrl);

            var data = new Dictionary<string, string>(fields);
            data["__RequestVerificationToken"] = token;

            return await client.PostAsync(postUrl, new FormUrlEncodedContent(data));
        }

        public static async Task<HttpResponseMessage> PostMultipartWithTokenAsync(
            HttpClient client, string formPageUrl, string postUrl,
            Dictionary<string, string> fields, List<UploadFile> files)
        {
            string token = await GetTokenAsync(client, formPageUrl);

            var form = new MultipartFormDataContent();

            foreach (var field in fields)
            {
                form.Add(new StringContent(field.Value), field.Key);
            }

            form.Add(new StringContent(token), "__RequestVerificationToken");

            foreach (var file in files)
            {
                var fileContent = new ByteArrayContent(file.Bytes);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                form.Add(fileContent, file.FieldName, file.FileName);
            }

            return await client.PostAsync(postUrl, form);
        }
    }
}