using System.Collections.Generic;

namespace CountdownCalendarEditor.Models
{
    public class BatchImportResult
    {
        public List<CountdownProject> Projects { get; } = new List<CountdownProject>();
        public List<string> Errors { get; } = new List<string>();
    }
}
