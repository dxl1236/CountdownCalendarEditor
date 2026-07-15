using System;
using System.IO;
using CountdownCalendarEditor.Models;
using CountdownCalendarEditor.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CountdownCalendarEditor.Tests
{
    [TestClass]
    public class ProjectServiceTests
    {
        [TestMethod]
        public void SaveAndLoad_RoundTripsProject()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".cdp");
            var project = new CountdownProject
            {
                CountdownId = "roundtrip",
                ProjectName = "春节",
                Title = "春节",
                TargetDate = new DateTime(2027, 2, 6),
                BeforeDays = 365,
                Category = "节日"
            };

            try
            {
                var service = new ProjectService();
                service.Save(path, project);
                var loaded = service.Load(path);

                Assert.AreEqual("roundtrip", loaded.CountdownId);
                Assert.AreEqual("春节", loaded.ProjectName);
                Assert.AreEqual(new DateTime(2027, 2, 6), loaded.TargetDate);
                Assert.AreEqual(365, loaded.BeforeDays);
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
