namespace HRMS.BLL.MCP
{
    public class McpSettings
    {
        public bool EnableHttpEndpoint { get; set; } = true;
        public string EndpointPath { get; set; } = "/mcp";
        public bool RequireAuth { get; set; } = true;
        public string ApiKey { get; set; } = string.Empty;
        public bool AllowOrgQueriesWithoutUserContext { get; set; } = false;
    }
}

