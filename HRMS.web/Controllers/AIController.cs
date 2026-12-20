using HRMS.BLL.AI;
using Microsoft.AspNetCore.Mvc;

public class AIController : Controller
{
    private readonly IHRMSDbAssistantService _assistant;

    public AIController(IHRMSDbAssistantService assistant)
    {
        _assistant = assistant;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Ask(string question, CancellationToken cancellationToken)
    {
        string answer;
        bool usedDatabase = false;
        string? generatedSql = null;

        try
        {
            var result = await _assistant.AskAsync(question, cancellationToken);
            answer = result.Answer;
            usedDatabase = result.UsedDatabase;
            generatedSql = result.GeneratedSql;
        }
        catch (Exception ex)
        {
            answer = $"Error: {ex.Message}";
        }

        ViewBag.Question = question;
        ViewBag.Answer = answer;
        ViewBag.UsedDatabase = usedDatabase;
        ViewBag.GeneratedSql = generatedSql;

        return View("Index");
    }
}
