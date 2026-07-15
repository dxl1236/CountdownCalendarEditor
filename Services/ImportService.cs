using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using CountdownCalendarEditor.Models;
using ExcelDataReader;

namespace CountdownCalendarEditor.Services
{
    public class ImportService
    {
        public BatchImportResult ImportExcel(string path, CountdownProject defaults)
        {
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            var result = new BatchImportResult();
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = ExcelReaderFactory.CreateReader(stream))
            {
                var data = reader.AsDataSet(new ExcelDataSetConfiguration
                {
                    ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
                });

                if (data.Tables.Count == 0)
                {
                    result.Errors.Add("Excel 文件没有可读取的工作表。");
                    return result;
                }

                var table = data.Tables[0];
                if (!table.Columns.Contains("标题") || !table.Columns.Contains("日期"))
                {
                    result.Errors.Add("Excel 必须包含“标题”和“日期”列。");
                    return result;
                }

                var rowNumber = 1;
                foreach (DataRow row in table.Rows)
                {
                    rowNumber++;
                    var title = Convert.ToString(row["标题"])?.Trim();
                    var rawDate = row["日期"];

                    if (string.IsNullOrWhiteSpace(title))
                    {
                        result.Errors.Add($"第 {rowNumber} 行标题为空，已跳过。");
                        continue;
                    }

                    var date = ParseDate(rawDate);
                    if (!date.HasValue)
                    {
                        result.Errors.Add($"第 {rowNumber} 行日期无效，已跳过。");
                        continue;
                    }

                    var project = defaults.Clone();
                    project.CountdownId = Guid.NewGuid().ToString("N");
                    project.ProjectName = title;
                    project.Title = title;
                    project.TargetDate = date.Value.Date;
                    project.CreatedAt = DateTime.Now;
                    project.LastModifiedAt = DateTime.Now;
                    result.Projects.Add(project);
                }
            }

            return result;
        }

        private static DateTime? ParseDate(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return null;
            }

            if (value is DateTime dateTime)
            {
                return dateTime.Date;
            }

            if (value is double oaDate)
            {
                return DateTime.FromOADate(oaDate).Date;
            }

            var text = Convert.ToString(value)?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            DateTime parsed;
            var formats = new[] { "yyyy/M/d", "yyyy-MM-dd", "M/d/yyyy", "yyyy年M月d日" };
            if (DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed.Date;
            }

            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
            {
                return parsed.Date;
            }

            return null;
        }
    }
}
