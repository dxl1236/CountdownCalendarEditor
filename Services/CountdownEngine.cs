using System;
using System.Collections.Generic;
using CountdownCalendarEditor.Models;

namespace CountdownCalendarEditor.Services
{
    public class CountdownEngine
    {
        private readonly TemplateService _templateService;

        public CountdownEngine() : this(new TemplateService())
        {
        }

        public CountdownEngine(TemplateService templateService)
        {
            _templateService = templateService;
        }

        public List<CountdownEvent> Generate(CountdownProject project)
        {
            Validate(project);

            var events = new List<CountdownEvent>();
            var startDate = GetStartDate(project);
            project.BeforeDays = (project.TargetDate.Date - startDate).Days;

            for (var date = startDate; date <= project.TargetDate.Date; date = date.AddDays(1))
            {
                var daysRemaining = (project.TargetDate.Date - date).Days;
                var template = daysRemaining == 0 ? project.FinishTemplate : project.Template;
                events.Add(new CountdownEvent
                {
                    Date = date,
                    DaysRemaining = daysRemaining,
                    Title = _templateService.Render(template, project, daysRemaining),
                    Uid = BuildUid(project.CountdownId, date, daysRemaining),
                    Category = project.Category,
                    Description = project.Description
                });
            }

            return events;
        }

        public void Validate(CountdownProject project)
        {
            if (project == null)
            {
                throw new ArgumentNullException(nameof(project));
            }

            if (string.IsNullOrWhiteSpace(project.ProjectName))
            {
                throw new InvalidOperationException("项目名称不能为空。");
            }

            if (string.IsNullOrWhiteSpace(project.Title))
            {
                throw new InvalidOperationException("事件名称不能为空。");
            }

            var startDate = GetStartDate(project);
            if (startDate > project.TargetDate.Date)
            {
                throw new InvalidOperationException("开始倒数日期不能晚于目标日期。");
            }

            if (string.IsNullOrWhiteSpace(project.Template))
            {
                throw new InvalidOperationException("标题模板不能为空。");
            }

            if (string.IsNullOrWhiteSpace(project.FinishTemplate))
            {
                throw new InvalidOperationException("当天标题不能为空。");
            }
        }

        public static string BuildUid(string countdownId, DateTime date, int daysRemaining)
        {
            return $"countdown-{countdownId}-{date:yyyyMMdd}-{daysRemaining}@countdown-calendar-editor";
        }

        public static DateTime GetStartDate(CountdownProject project)
        {
            return (project.StartDate ?? project.TargetDate.Date.AddDays(-project.BeforeDays)).Date;
        }
    }
}
