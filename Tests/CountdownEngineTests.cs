using System;
using System.Linq;
using CountdownCalendarEditor.Models;
using CountdownCalendarEditor.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CountdownCalendarEditor.Tests
{
    [TestClass]
    public class CountdownEngineTests
    {
        [TestMethod]
        public void Generate_CreatesExpectedRangeAndCount()
        {
            var project = new CountdownProject
            {
                CountdownId = "abc",
                ProjectName = "春节",
                Title = "春节",
                TargetDate = new DateTime(2027, 2, 6),
                BeforeDays = 365
            };

            var events = new CountdownEngine().Generate(project);

            Assert.AreEqual(366, events.Count);
            Assert.AreEqual(new DateTime(2026, 2, 6), events.First().Date);
            Assert.AreEqual(365, events.First().DaysRemaining);
            Assert.AreEqual(new DateTime(2027, 2, 6), events.Last().Date);
            Assert.AreEqual(0, events.Last().DaysRemaining);
        }

        [TestMethod]
        public void Generate_UsesFinishTemplateOnTargetDay()
        {
            var project = new CountdownProject
            {
                ProjectName = "春节",
                Title = "春节",
                TargetDate = new DateTime(2027, 2, 6),
                BeforeDays = 1,
                Template = "距离{Title}还有{Days}天",
                FinishTemplate = "今天就是{Title}！"
            };

            var events = new CountdownEngine().Generate(project);

            Assert.AreEqual("距离春节还有1天", events[0].Title);
            Assert.AreEqual("今天就是春节！", events[1].Title);
        }

        [TestMethod]
        public void Generate_KeepsDeterministicUid()
        {
            var project = new CountdownProject
            {
                CountdownId = "fixed",
                ProjectName = "春节",
                Title = "春节",
                TargetDate = new DateTime(2027, 2, 6),
                BeforeDays = 1
            };

            var first = new CountdownEngine().Generate(project).First().Uid;
            var second = new CountdownEngine().Generate(project).First().Uid;

            Assert.AreEqual(first, second);
        }

        [TestMethod]
        public void Generate_UsesStartDateAndCalculatesBeforeDays()
        {
            var project = new CountdownProject
            {
                CountdownId = "startdate",
                ProjectName = "春节",
                Title = "春节",
                StartDate = new DateTime(2027, 2, 1),
                TargetDate = new DateTime(2027, 2, 6),
                BeforeDays = 999
            };

            var events = new CountdownEngine().Generate(project);

            Assert.AreEqual(6, events.Count);
            Assert.AreEqual(5, project.BeforeDays);
            Assert.AreEqual(new DateTime(2027, 2, 1), events.First().Date);
            Assert.AreEqual(5, events.First().DaysRemaining);
        }
    }
}
