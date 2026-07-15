using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CountdownCalendarEditor.Models;

namespace CountdownCalendarEditor.UI
{
    public class IcsBrowserForm : Form
    {
        public IcsBrowserForm(IEnumerable<CountdownEvent> events, string message)
        {
            Text = "ICS 事件浏览";
            Width = 760;
            Height = 520;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9F);

            var label = new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                Text = message,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0)
            };

            var listView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };
            listView.Columns.Add("日期", 120);
            listView.Columns.Add("标题", 340);
            listView.Columns.Add("分类", 120);
            listView.Columns.Add("UID", 420);

            foreach (var item in events)
            {
                var row = new ListViewItem(item.Date.ToString("yyyy-MM-dd"));
                row.SubItems.Add(item.Title);
                row.SubItems.Add(item.Category);
                row.SubItems.Add(item.Uid);
                listView.Items.Add(row);
            }

            Controls.Add(listView);
            Controls.Add(label);
        }
    }
}
