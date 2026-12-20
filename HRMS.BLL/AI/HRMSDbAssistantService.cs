using HRMS.DAL.Repositories;
using Newtonsoft.Json;

namespace HRMS.BLL.AI
{
    public class AIAssistantResponse
    {
        public string Answer { get; set; } = string.Empty;
        public bool UsedDatabase { get; set; }
        public string? GeneratedSql { get; set; }
    }

    public interface IHRMSDbAssistantService
    {
        Task<AIAssistantResponse> AskAsync(string question, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Routes HRMS questions to NVIDIA AI with read-only local SQL Server query execution and answer synthesis.
    /// </summary>
    public class HRMSDbAssistantService : IHRMSDbAssistantService
    {
        private const int MaxResultRows = 50;

        private const string SchemaDescription = """
            SQL Server database schema (HRMSDB):
            - Departments(DepartmentId, DepartmentName)
            - Employees(EmployeeId, Name, Email, Phone, DepartmentId, Role, JoinDate, Address, Designation, Salary, EmployeeCode, IsFirstLogin)
              Note: Employees.DepartmentId -> Departments.DepartmentId
            - Attendances(Id, Date, Status, EmployeeId, BreakHours, LoginTime, LogoutTime, TotalHours, WorkingHours)
              Note: Attendances.EmployeeId -> Employees.EmployeeId
            - AttendanceLogs(Id, EmployeeId, TimeStamp, PunchType, DeviceId)
            - Attendence_Raw_Data(Id, EmployeeCode, EmployeeName, Timestamp, PunchType, DeviceId)
            - LeaveRequests(Id, EmployeeId, FromDate, ToDate, LeaveType, Reason, Status, AppliedOn)
              Note: LeaveType values: 0 = CL (Casual Leave), 1 = SL (Sick Leave), 2 = PL (Paid Leave), 3 = LOP (Loss of Pay). Status values include Pending, Approved, Rejected.
            - Performances(Id, EmployeeId, TasksCompleted, LeavesTaken, ProductivityScore, Rating, Status, Date)
            - MonthlyPerformances(Id, EmployeeId, Year, Month, TasksCompleted, LeavesTaken, Score)
            - Tasks(Id, EmployeeId, Title, Description, Priority, Status, AssignedBy, Date, DueDate, CompletedDate, IsCompleted, EmployeeRemarks)
            - SalaryStructures(Id, EmployeeId, BasicSalary, HRA, DA, OtherAllowances, PF, Tax)
            - Payrolls(Id, EmployeeId, Month, Year, TotalDays, PresentDays, AbsentDays, GrossSalary, TotalDeductions, NetSalary)
            - Jobs(JobId, Title, Department, Description, ExperienceRequired, SalaryRange, Location, LastDate, Status)
            - Candidates(CandidateId, FullName, Email, Phone, ResumePath, AppliedDate, Experience, Skills)
            - Applications(ApplicationId, JobId, CandidateId, Status, AppliedDate, FinalResult)
              Note: Applications.JobId -> Jobs.JobId, Applications.CandidateId -> Candidates.CandidateId
            - Interviews(InterviewId, ApplicationId, InterviewDate, InterviewType)
            - InterviewResults(InterviewResultId, InterviewId, Feedback, Result)
            - Offers(OfferId, ApplicationId, OfferDate, JoiningDate, Salary, OfferStatus)
            - Holidays(HolidayId, HolidayName, HolidayDate, Description)
            - Meetings(MeetingRoomId, Title, Description, CreatedByEmployeeId, MeetingDate, StartTime, EndTime, MeetingId, JoinUrl, Status, CreatedDate)
            - ContactMessages(Id, Name, Email, Message, CreateDate)
            """;

        private readonly INvidiaAIService _nvidiaAI;
        private readonly IReadOnlyQueryRepository _queryRepo;

        public HRMSDbAssistantService(
            INvidiaAIService nvidiaAI,
            IReadOnlyQueryRepository queryRepo)
        {
            _nvidiaAI = nvidiaAI;
            _queryRepo = queryRepo;
        }

        public async Task<AIAssistantResponse> AskAsync(
            string question,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return new AIAssistantResponse
                {
                    Answer = "Please enter a question."
                };
            }

            var plan = await PlanQueryAsync(question, errorContext: null, previousSql: null, cancellationToken);
            if (!string.Equals(plan.Mode, "sql", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(plan.Sql))
            {
                var chatAnswer = await _nvidiaAI.AskAsync(
                    "You are a helpful general-purpose AI assistant. Answer any question on any topic (science, history, geography, coding, general knowledge, writing, etc.) naturally, thoroughly, and concisely without limiting your scope to HR or HRMS.",
                    question,
                    enableThinking: false,
                    temperature: 0.6,
                    cancellationToken: cancellationToken);

                return new AIAssistantResponse
                {
                    Answer = chatAnswer,
                    UsedDatabase = false
                };
            }

            var sqlToRun = plan.Sql.Trim();
            ReadOnlyQueryResult queryResult;
            try
            {
                queryResult = await _queryRepo.ExecuteSelectAsync(sqlToRun, MaxResultRows, cancellationToken);
            }
            catch (Exception ex)
            {
                // Retry once by feeding the SQL validation/execution error back to the model.
                var retryPlan = await PlanQueryAsync(question, ex.Message, sqlToRun, cancellationToken);
                if (!string.Equals(retryPlan.Mode, "sql", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace(retryPlan.Sql))
                {
                    throw;
                }

                sqlToRun = retryPlan.Sql.Trim();
                queryResult = await _queryRepo.ExecuteSelectAsync(sqlToRun, MaxResultRows, cancellationToken);
            }

            var synthesizedAnswer = await SynthesizeAnswerAsync(question, sqlToRun, queryResult, cancellationToken);

            return new AIAssistantResponse
            {
                Answer = synthesizedAnswer,
                UsedDatabase = true,
                GeneratedSql = sqlToRun
            };
        }

        private async Task<QueryPlan> PlanQueryAsync(
            string question,
            string? errorContext,
            string? previousSql,
            CancellationToken cancellationToken)
        {
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var systemPrompt = $$"""
                You are a SQL Server query planner for an HRMS application. Today's date is {{today}}.
                {{SchemaDescription}}

                Decide whether the user's question specifically asks for records/statistics from the local HRMS database.
                Respond with ONLY a single valid JSON object (no markdown fences, no commentary):
                - If local database records/counts/lists are needed: {"mode":"sql","sql":"SELECT TOP 50 ..."}
                - For any general, global, conceptual, coding, geography, or non-database question: {"mode":"chat"}

                Rules for SQL:
                1. Output a single valid T-SQL SELECT (or WITH ... SELECT) statement only.
                2. Never use INSERT, UPDATE, DELETE, DROP, ALTER, CREATE, EXEC, comments (-- or /*), or semicolons.
                3. Never reference Admins, Users, PasswordResetTokens, sys, INFORMATION_SCHEMA, Password, TokenHash, MeetingPassword, or StartUrl.
                4. Use JOINs when helpful (e.g., Employees JOIN Departments) and limit non-aggregate lists with TOP {{MaxResultRows}}.
                5. For LeaveRequests.LeaveType, map 0=CL, 1=SL, 2=PL, 3=LOP in your logic if asked by name.
                """;

            var userPrompt = string.IsNullOrWhiteSpace(errorContext)
                ? question
                : $"Original question: {question}\nPrevious SQL failed: {previousSql}\nError: {errorContext}\nGenerate a corrected valid T-SQL SELECT query in JSON.";

            var rawResponse = await _nvidiaAI.AskAsync(
                systemPrompt,
                userPrompt,
                enableThinking: false,
                temperature: 0.1,
                cancellationToken: cancellationToken);

            return ParsePlan(rawResponse);
        }

        private async Task<string> SynthesizeAnswerAsync(
            string question,
            string sql,
            ReadOnlyQueryResult result,
            CancellationToken cancellationToken)
        {
            var payload = JsonConvert.SerializeObject(new
            {
                rowCount = result.Rows.Count,
                truncatedToMaxRows = result.Truncated,
                columns = result.Columns,
                rows = result.Rows
            });

            const string systemPrompt = """
                You are the HRMS AI Assistant.
                Answer the user's question clearly and concisely using ONLY the provided SQL query results.
                - Do not invent or guess records that are not in the query results.
                - If rowCount is 0, clearly state that no matching records were found.
                - If truncatedToMaxRows is true, mention that only the first 50 rows are shown.
                - Format lists or summaries cleanly in plain text (no raw HTML tags).
                - For LeaveType numbers if present: 0=Casual Leave (CL), 1=Sick Leave (SL), 2=Paid Leave (PL), 3=Loss of Pay (LOP).
                """;

            var userPrompt = $"""
                User Question: {question}
                Executed Read-Only SQL: {sql}
                Database Results JSON:
                {payload}
                """;

            return await _nvidiaAI.AskAsync(
                systemPrompt,
                userPrompt,
                enableThinking: false,
                temperature: 0.2,
                cancellationToken: cancellationToken);
        }

        private static QueryPlan ParsePlan(string rawResponse)
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return new QueryPlan { Mode = "chat" };
            }

            var cleaned = rawResponse.Trim();
            if (cleaned.StartsWith("```", StringComparison.Ordinal))
            {
                var firstNewline = cleaned.IndexOf('\n');
                if (firstNewline >= 0)
                {
                    cleaned = cleaned.Substring(firstNewline + 1);
                }

                var lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
                if (lastFence >= 0)
                {
                    cleaned = cleaned.Substring(0, lastFence);
                }

                cleaned = cleaned.Trim();
            }

            var startBrace = cleaned.IndexOf('{');
            var endBrace = cleaned.LastIndexOf('}');
            if (startBrace >= 0 && endBrace > startBrace)
            {
                var jsonSlice = cleaned.Substring(startBrace, endBrace - startBrace + 1);
                try
                {
                    var parsed = JsonConvert.DeserializeObject<QueryPlan>(jsonSlice);
                    if (parsed != null && !string.IsNullOrWhiteSpace(parsed.Mode))
                    {
                        return parsed;
                    }
                }
                catch (JsonException)
                {
                    // Fall back to chat mode if the planner did not return valid JSON.
                }
            }

            return new QueryPlan { Mode = "chat" };
        }

        private sealed class QueryPlan
        {
            [JsonProperty("mode")]
            public string Mode { get; set; } = "chat";

            [JsonProperty("sql")]
            public string? Sql { get; set; }
        }
    }
}
