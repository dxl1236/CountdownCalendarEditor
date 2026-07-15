using System;
using CountdownCalendarEditor.Models;

namespace CountdownCalendarEditor.Services
{
    public class TemplateService
    {
        public string Render(string template, CountdownProject project, int daysRemaining)
        {
            if (template == null)
            {
                return string.Empty;
            }

            return template
                .Replace("{Title}", project.Title ?? string.Empty)
                .Replace("{Days}", daysRemaining.ToString())
                .Replace("{Date}", project.TargetDate.ToString("yyyy-MM-dd"))
                .Replace("{Year}", project.TargetDate.Year.ToString())
                .Replace("{Month}", project.TargetDate.Month.ToString())
                .Replace("{Day}", project.TargetDate.Day.ToString());
        }
    }
}
