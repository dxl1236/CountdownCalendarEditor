using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CountdownCalendarEditor.Models;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using IcalCalendar = Ical.Net.Calendar;

namespace CountdownCalendarEditor.Services
{
    public class IcsService
    {
        public const string AppName = "Countdown Calendar Editor";
        public const string AppVersion = "1.0";

        private readonly CountdownEngine _engine;

        public IcsService() : this(new CountdownEngine())
        {
        }

        public IcsService(CountdownEngine engine)
        {
            _engine = engine;
        }

        public void Export(string path, CountdownProject project)
        {
            var calendar = BuildCalendar(new[] { project });
            var serializer = new CalendarSerializer();
            File.WriteAllText(path, serializer.SerializeToString(calendar), new UTF8Encoding(false));
        }

        public void ExportMerged(string path, IEnumerable<CountdownProject> projects)
        {
            var calendar = BuildCalendar(projects);
            var serializer = new CalendarSerializer();
            File.WriteAllText(path, serializer.SerializeToString(calendar), new UTF8Encoding(false));
        }

        public IcsOpenResult Open(string path)
        {
            var text = File.ReadAllText(path, Encoding.UTF8);
            var calendar = IcalCalendar.Load(text);
            var result = new IcsOpenResult();

            foreach (var item in calendar.Events)
            {
                result.Events.Add(new CountdownEvent
                {
                    Date = item.DtStart.AsSystemLocal.Date,
                    DaysRemaining = 0,
                    Title = item.Summary,
                    Uid = item.Uid,
                    Category = item.Categories?.FirstOrDefault(),
                    Description = item.Description
                });
            }

            var appName = GetCalendarProperty(calendar, "X-APP-NAME");
            if (!string.Equals(appName, AppName, StringComparison.OrdinalIgnoreCase))
            {
                result.IsGeneratedByApp = false;
                result.Message = "非本软件生成，无法恢复倒数参数。";
                return result;
            }

            result.IsGeneratedByApp = true;
            result.RestoredProject = new CountdownProject
            {
                Version = GetCalendarProperty(calendar, "X-APP-VERSION") ?? AppVersion,
                CountdownId = GetCalendarProperty(calendar, "X-COUNTDOWN-ID") ?? Guid.NewGuid().ToString("N"),
                ProjectName = GetCalendarProperty(calendar, "X-COUNTDOWN-TITLE") ?? "倒数项目",
                Title = GetCalendarProperty(calendar, "X-COUNTDOWN-TITLE") ?? "倒数项目",
                TargetDate = ParseDate(GetCalendarProperty(calendar, "X-COUNTDOWN-TARGET"), DateTime.Today),
                BeforeDays = ParseInt(GetCalendarProperty(calendar, "X-COUNTDOWN-START"), 0),
                StartDate = ParseNullableDate(GetCalendarProperty(calendar, "X-COUNTDOWN-START-DATE")),
                Template = GetCalendarProperty(calendar, "X-COUNTDOWN-TEMPLATE") ?? "距离{Title}还有{Days}天",
                FinishTemplate = GetCalendarProperty(calendar, "X-COUNTDOWN-FINISH") ?? "今天就是{Title}！",
                Category = GetCalendarProperty(calendar, "X-COUNTDOWN-CATEGORY") ?? "节日",
                Reminder = ParseReminder(GetCalendarProperty(calendar, "X-COUNTDOWN-REMINDER")),
                CustomReminderMinutes = ParseInt(GetCalendarProperty(calendar, "X-COUNTDOWN-REMINDER-MINUTES"), 0),
                TimeZone = GetCalendarProperty(calendar, "X-COUNTDOWN-TIMEZONE") ?? "Asia/Shanghai",
                Description = GetCalendarProperty(calendar, "X-COUNTDOWN-DESCRIPTION") ?? string.Empty,
                CreatedAt = DateTime.Now,
                LastModifiedAt = DateTime.Now
            };
            if (!result.RestoredProject.StartDate.HasValue)
            {
                result.RestoredProject.StartDate = result.RestoredProject.TargetDate.Date.AddDays(-result.RestoredProject.BeforeDays);
            }
            result.Message = "已恢复倒数项目。";
            return result;
        }

        public IcalCalendar BuildCalendar(IEnumerable<CountdownProject> projects)
        {
            var calendar = new IcalCalendar();
            AddCalendarMetadata(calendar, "X-APP-NAME", AppName);
            AddCalendarMetadata(calendar, "X-APP-VERSION", AppVersion);

            var projectList = projects.ToList();
            if (projectList.Count == 1)
            {
                AddProjectMetadata(calendar, projectList[0]);
            }

            foreach (var project in projectList)
            {
                foreach (var countdownEvent in _engine.Generate(project))
                {
                    var calendarEvent = new CalendarEvent
                    {
                        Uid = countdownEvent.Uid,
                        Summary = countdownEvent.Title,
                        Description = countdownEvent.Description,
                        DtStart = new CalDateTime(countdownEvent.Date),
                        DtEnd = new CalDateTime(countdownEvent.Date.AddDays(1)),
                        IsAllDay = true
                    };

                    if (!string.IsNullOrWhiteSpace(countdownEvent.Category))
                    {
                        calendarEvent.Categories = new List<string> { countdownEvent.Category };
                    }

                    var alarm = BuildAlarm(project);
                    if (alarm != null)
                    {
                        calendarEvent.Alarms.Add(alarm);
                    }

                    calendar.Events.Add(calendarEvent);
                }
            }

            return calendar;
        }

        public Alarm BuildAlarm(CountdownProject project)
        {
            int? minutes = GetReminderMinutes(project);
            if (!minutes.HasValue)
            {
                return null;
            }

            return new Alarm
            {
                Action = AlarmAction.Display,
                Summary = project.Title,
                Description = project.Title,
                Trigger = new Trigger(TimeSpan.FromMinutes(-minutes.Value))
            };
        }

        public int? GetReminderMinutes(CountdownProject project)
        {
            switch (project.Reminder)
            {
                case ReminderKind.None:
                    return null;
                case ReminderKind.SameDay:
                    return 0;
                case ReminderKind.OneDayBefore:
                    return 24 * 60;
                case ReminderKind.TwoHoursBefore:
                    return 2 * 60;
                case ReminderKind.Custom:
                    return Math.Max(0, project.CustomReminderMinutes);
                default:
                    return null;
            }
        }

        private void AddProjectMetadata(IcalCalendar calendar, CountdownProject project)
        {
            AddCalendarMetadata(calendar, "X-COUNTDOWN-ID", project.CountdownId);
            AddCalendarMetadata(calendar, "X-COUNTDOWN-TITLE", project.Title);
            AddCalendarMetadata(calendar, "X-COUNTDOWN-TARGET", project.TargetDate.ToString("yyyy-MM-dd"));
            AddCalendarMetadata(calendar, "X-COUNTDOWN-START", project.BeforeDays.ToString());
            AddCalendarMetadata(calendar, "X-COUNTDOWN-START-DATE", CountdownEngine.GetStartDate(project).ToString("yyyy-MM-dd"));
            AddCalendarMetadata(calendar, "X-COUNTDOWN-TEMPLATE", project.Template);
            AddCalendarMetadata(calendar, "X-COUNTDOWN-FINISH", project.FinishTemplate);
            AddCalendarMetadata(calendar, "X-COUNTDOWN-CATEGORY", project.Category);
            AddCalendarMetadata(calendar, "X-COUNTDOWN-REMINDER", project.Reminder.ToString());
            AddCalendarMetadata(calendar, "X-COUNTDOWN-REMINDER-MINUTES", project.CustomReminderMinutes.ToString());
            AddCalendarMetadata(calendar, "X-COUNTDOWN-TIMEZONE", project.TimeZone);
            AddCalendarMetadata(calendar, "X-COUNTDOWN-DESCRIPTION", project.Description);
        }

        private static void AddCalendarMetadata(IcalCalendar calendar, string name, string value)
        {
            calendar.AddProperty(name, value ?? string.Empty);
        }

        private static string GetCalendarProperty(IcalCalendar calendar, string name)
        {
            var property = calendar.Properties.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            return property?.Value?.ToString();
        }

        private static DateTime ParseDate(string value, DateTime fallback)
        {
            DateTime parsed;
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : fallback;
        }

        private static DateTime? ParseNullableDate(string value)
        {
            DateTime parsed;
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : (DateTime?)null;
        }

        private static int ParseInt(string value, int fallback)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : fallback;
        }

        private static ReminderKind ParseReminder(string value)
        {
            ReminderKind parsed;
            return Enum.TryParse(value, out parsed) ? parsed : ReminderKind.None;
        }
    }
}
