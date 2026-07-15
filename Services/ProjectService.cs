using System;
using System.IO;
using CountdownCalendarEditor.Models;
using Newtonsoft.Json;

namespace CountdownCalendarEditor.Services
{
    public class ProjectService
    {
        private readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            DateFormatString = "yyyy-MM-ddTHH:mm:ss"
        };

        public void Save(string path, CountdownProject project)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("保存路径不能为空。", nameof(path));
            }

            project.LastModifiedAt = DateTime.Now;
            var json = JsonConvert.SerializeObject(project, _settings);
            File.WriteAllText(path, json);
        }

        public CountdownProject Load(string path)
        {
            var json = File.ReadAllText(path);
            var project = JsonConvert.DeserializeObject<CountdownProject>(json, _settings);
            if (project == null)
            {
                throw new InvalidOperationException("无法读取项目文件。");
            }

            if (string.IsNullOrWhiteSpace(project.CountdownId))
            {
                project.CountdownId = Guid.NewGuid().ToString("N");
            }

            if (!project.StartDate.HasValue)
            {
                project.StartDate = project.TargetDate.Date.AddDays(-project.BeforeDays);
            }

            return project;
        }
    }
}
