using Newtonsoft.Json;
using System.Text;

public class OllamaService
{
    private readonly HttpClient _httpClient;

    public OllamaService()
    {
        _httpClient = new HttpClient();
    }

    public async Task<string> AskAsync(string prompt)
    {
        var request = new
        {
            model = "llama3",
            prompt = prompt,
            stream = false
        };

        var json = JsonConvert.SerializeObject(request);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync(
            "http://localhost:11434/api/generate",
            content);

        var result = await response.Content.ReadAsStringAsync();

        dynamic data = JsonConvert.DeserializeObject(result);

        return data.response;
    }
}