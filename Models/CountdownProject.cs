using System;

namespace CountdownCalendarEditor.Models
{
    public class CountdownProject
    {
        public string Version { get; set; } = "1.0";
        public string CountdownId { get; set; } = Guid.NewGuid().ToString("N");
        public string ProjectName { get; set; } = "新倒数项目";
        public string Title { get; set; } = "春节";
        public DateTime TargetDate { get; set; } = new DateTime(2027, 2, 6);
        public string StartMode { get; set; } = "StartDate";
        public DateTime? StartDate { get; set; }
        public int BeforeDays { get; set; } = 365;
        public string Template { get; set; } = "距离{Title}还有{Days}天";
        public string FinishTemplate { get; set; } = "今天就是{Title}！";
        public ReminderKind Reminder { get; set; } = ReminderKind.None;
        public int CustomReminderMinutes { get; set; }
        public string Category { get; set; } = "节日";
        public string Description { get; set; } = "";
        public string TimeZone { get; set; } = "Asia/Shanghai";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime LastModifiedAt { get; set; } = DateTime.Now;

        public CountdownProject Clone()
        {
            return (CountdownProject)MemberwiseClone();
        }
    }
}
