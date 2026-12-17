namespace HRMS.BLL.MCP
{
    public interface IMcpExecutionContext
    {
        bool IsAuthenticated { get; }
        bool IsAdmin { get; }
        int? EmployeeId { get; }
        string? UserRole { get; }
        string? UserEmail { get; }
    }

    public sealed class DefaultMcpExecutionContext : IMcpExecutionContext
    {
        public bool IsAuthenticated => false;
        public bool IsAdmin => false;
        public int? EmployeeId => null;
        public string? UserRole => null;
        public string? UserEmail => null;
    }
}

