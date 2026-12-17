using System.Net;
using HRMS.BLL.AI;
using Microsoft.AspNetCore.Mvc;

public class AIController : Controller
{
    private readonly INvidiaAIService _nvidiaAI;

    public AIController(INvidiaAIService nvidiaAI)
    {
        _nvidiaAI = nvidiaAI;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Ask(string question, CancellationToken cancellationToken)
    {
        string answer;

        try
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                answer = "Please enter a question.";
            }
            else
            {
                var rawAnswer = await _nvidiaAI.AskAsync(question, cancellationToken);
                answer = WebUtility.HtmlEncode(rawAnswer)
                    .Replace("\r\n", "<br/>")
                    .Replace("\n", "<br/>");
            }
        }
        catch (Exception ex)
        {
            answer = $"Error: {WebUtility.HtmlEncode(ex.Message)}";
        }

        ViewBag.Question = question;
        ViewBag.Answer = answer;

        return View("Index");
    }
}