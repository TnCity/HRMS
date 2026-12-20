namespace HRMS.DAL.Repositories
{
    public class ReadOnlyQueryResult
    {
        public List<string> Columns { get; set; } = new();
        public List<Dictionary<string, object?>> Rows { get; set; } = new();
        public bool Truncated { get; set; }
    }

    public interface IReadOnlyQueryRepository
    {
        Task<ReadOnlyQueryResult> ExecuteSelectAsync(
            string sql,
            int maxRows = 50,
            CancellationToken cancellationToken = default);
    }
}
