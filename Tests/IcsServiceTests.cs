using System;
using System.IO;
using System.Linq;
using CountdownCalendarEditor.Models;
using CountdownCalendarEditor.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CountdownCalendarEditor.Tests
{
    [TestClass]
    public class IcsServiceTests
    {
        [TestMethod]
        public void GetReminderMinutes_MapsOptions()
        {
            var service = new IcsService();
            var project = new CountdownProject();

            project.Reminder = ReminderKind.None;
            Assert.IsFalse(service.GetReminderMinutes(project).HasValue);

            project.Reminder = ReminderKind.SameDay;
            Assert.AreEqual(0, service.GetReminderMinutes(project));

            project.Reminder = ReminderKind.OneDayBefore;
            Assert.AreEqual(1440, service.GetReminderMinutes(project));

            project.Reminder = ReminderKind.TwoHoursBefore;
            Assert.AreEqual(120, service.GetReminderMinutes(project));

            project.Reminder = ReminderKind.Custom;
            project.CustomReminderMinutes = 45;
            Assert.AreEqual(45, service.GetReminderMinutes(project));
        }

        [TestMethod]
        public void ExportAndOpen_RestoresAppProject()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ics");
            var project = new CountdownProject
            {
                CountdownId = "icsroundtrip",
                ProjectName = "春节",
                Title = "春节",
                StartDate = new DateTime(2027, 2, 4),
                TargetDate = new DateTime(2027, 2, 6),
                BeforeDays = 2,
                Template = "距离{Title}还有{Days}天",
                FinishTemplate = "今天就是{Title}！",
                Category = "节日",
                Reminder = ReminderKind.OneDayBefore
            };

            try
            {
                var service = new IcsService();
                service.Export(path, project);
                var result = service.Open(path);

                Assert.IsTrue(result.IsGeneratedByApp);
                Assert.IsNotNull(result.RestoredProject);
                Assert.AreEqual("icsroundtrip", result.RestoredProject.CountdownId);
                Assert.AreEqual(new DateTime(2027, 2, 6), result.RestoredProject.TargetDate);
                Assert.AreEqual(new DateTime(2027, 2, 4), result.RestoredProject.StartDate);
                Assert.AreEqual(2, result.RestoredProject.BeforeDays);
                Assert.AreEqual(3, result.Events.Count);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        [TestMethod]
        public void Open_ThirdPartyIcs_IsReadOnly()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ics");
            File.WriteAllText(path, "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nBEGIN:VEVENT\r\nUID:third-party\r\nDTSTART;VALUE=DATE:20270206\r\nSUMMARY:外部事件\r\nEND:VEVENT\r\nEND:VCALENDAR\r\n");

            try
            {
                var result = new IcsService().Open(path);

                Assert.IsFalse(result.IsGeneratedByApp);
                Assert.AreEqual("非本软件生成，无法恢复倒数参数。", result.Message);
                Assert.AreEqual("外部事件", result.Events.Single().Title);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
