using System.Net.Http;
using System.Net.Http.Headers;
using Newtonsoft.Json;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using QuanLyGiuXe.Services;

public class ApiService
{
    private static readonly HttpClient client = new HttpClient();

    public static async Task<string> SendImageAsync(Bitmap bitmap)
    {
        if (bitmap == null)
            return string.Empty;

        string endpoint = ConfigService.GetValue("Api:Endpoint") ?? "http://127.0.0.1:5000/recognize";
        int timeoutSeconds = 10;
        var t = ConfigService.GetValue("Api:TimeoutSeconds");
        if (int.TryParse(t, out var tv)) timeoutSeconds = tv;

        using (var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds)))
        {
            try
            {
                using (var content = new MultipartFormDataContent())
                using (var ms = new MemoryStream())
                {
                    using (Bitmap resized = new Bitmap(bitmap, new Size(640, 480)))
                    {
                        resized.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                    }

                    var byteArray = ms.ToArray();

                    var imageContent = new ByteArrayContent(byteArray);
                    imageContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");

                    content.Add(imageContent, "image", "frame.jpg");

                    // simple retry once on timeout/network errors
                    for (int attempt = 0; attempt < 2; attempt++)
                    {
                        try
                        {
                            var response = await client.PostAsync(endpoint, content, cts.Token).ConfigureAwait(false);
                            if (!response.IsSuccessStatusCode)
                                return string.Empty;

                            var json = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
                            var result = JsonConvert.DeserializeObject<PlateResponse>(json);
                            return result?.plate ?? string.Empty;
                        }
                        catch (TaskCanceledException)
                        {
                            if (attempt == 0) continue; // retry once
                            return string.Empty;
                        }
                        catch (HttpRequestException)
                        {
                            if (attempt == 0) continue;
                            return string.Empty;
                        }
                    }

                    return string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
