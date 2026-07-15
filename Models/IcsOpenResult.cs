using System.Collections.Generic;

namespace CountdownCalendarEditor.Models
{
    public class IcsOpenResult
    {
        public bool IsGeneratedByApp { get; set; }
        public CountdownProject RestoredProject { get; set; }
        public List<CountdownEvent> Events { get; set; } = new List<CountdownEvent>();
        public string Message { get; set; }
    }
}
