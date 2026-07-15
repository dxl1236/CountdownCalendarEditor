using System;
using CountdownCalendarEditor.Models;
using CountdownCalendarEditor.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CountdownCalendarEditor.Tests
{
    [TestClass]
    public class TemplateServiceTests
    {
        [TestMethod]
        public void Render_ReplacesAllSupportedVariables()
        {
            var project = new CountdownProject
            {
                Title = "春节",
                TargetDate = new DateTime(2027, 2, 6)
            };

            var text = new TemplateService().Render("{Title}-{Days}-{Date}-{Year}-{Month}-{Day}", project, 25);

            Assert.AreEqual("春节-25-2027-02-06-2027-2-6", text);
        }
    }
}
