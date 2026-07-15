using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CountdownCalendarEditor.Models;
using CountdownCalendarEditor.Services;

namespace CountdownCalendarEditor.UI
{
    public class MainForm : Form
    {
        private readonly List<CountdownProject> _projects = new List<CountdownProject>();
        private readonly CountdownEngine _engine = new CountdownEngine();
        private readonly ProjectService _projectService = new ProjectService();
        private readonly IcsService _icsService = new IcsService();
        private readonly ImportService _importService = new ImportService();

        private ListBox _projectList;
        private TextBox _projectNameText;
        private TextBox _titleText;
        private DateTimePicker _targetDatePicker;
        private DateTimePicker _startDatePicker;
        private TextBox _templateText;
        private TextBox _finishTemplateText;
        private ComboBox _categoryCombo;
        private ComboBox _reminderCombo;
        private NumericUpDown _customReminderNumeric;
        private ComboBox _timeZoneCombo;
        private TextBox _descriptionText;
        private ListView _previewList;
        private List<CountdownEvent> _previewEvents = new List<CountdownEvent>();
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;
        private bool _loading;

        public MainForm()
        {
            Text = "Countdown Calendar Editor - 倒数日历编辑器 V1.0";
            Width = 1100;
            Height = 720;
            MinimumSize = new Size(980, 620);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);

            BuildUi();
            AddProject(new CountdownProject());
        }

        private CountdownProject CurrentProject => _projectList.SelectedItem as CountdownProject;

        private void BuildUi()
        {
            _statusStrip = new StatusStrip();
            _statusLabel = new ToolStripStatusLabel("准备就绪");
            _statusStrip.Items.Add(_statusLabel);
            Controls.Add(_statusStrip);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10),
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);
            root.BringToFront();
            _statusStrip.BringToFront();

            var leftPanel = new Panel { Dock = DockStyle.Fill };
            var projectLabel = new Label { Text = "项目列表", Dock = DockStyle.Top, Height = 28, TextAlign = ContentAlignment.MiddleLeft };
            _projectList = new ListBox { Dock = DockStyle.Fill, DisplayMember = nameof(CountdownProject.ProjectName), SelectionMode = SelectionMode.MultiExtended };
            _projectList.SelectedIndexChanged += (_, __) => LoadCurrentToEditor();
            leftPanel.Controls.Add(_projectList);
            leftPanel.Controls.Add(projectLabel);
            root.Controls.Add(leftPanel, 0, 0);

            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 310));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.Controls.Add(right, 1, 0);

            right.Controls.Add(BuildEditorPanel(), 0, 0);
            right.Controls.Add(BuildPreviewPanel(), 0, 1);
            right.Controls.Add(BuildButtonPanel(), 0, 2);
        }

        private Control BuildEditorPanel()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 8, Padding = new Padding(10, 0, 0, 0) };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _projectNameText = AddTextRow(panel, "项目名称：", 0, 0);
            _titleText = AddTextRow(panel, "事件名称：", 2, 0);
            _targetDatePicker = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Dock = DockStyle.Fill };
            AddLabeledControl(panel, "目标日期：", _targetDatePicker, 0, 1);
            _startDatePicker = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Dock = DockStyle.Fill };
            AddLabeledControl(panel, "开始日期：", _startDatePicker, 2, 1);
            _templateText = AddWideTextRow(panel, "标题模板：", 2);
            _finishTemplateText = AddWideTextRow(panel, "当天标题：", 3);
            _categoryCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            _categoryCombo.Items.AddRange(new object[] { "节日", "生日", "项目", "考试", "纪念日", "自定义" });
            AddLabeledControl(panel, "分类：", _categoryCombo, 0, 4);
            _reminderCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _reminderCombo.Items.AddRange(new object[] { "无提醒", "当天", "提前1天", "提前2小时", "自定义" });
            _reminderCombo.SelectedIndexChanged += (_, __) => _customReminderNumeric.Enabled = _reminderCombo.SelectedIndex == 4;
            AddLabeledControl(panel, "提醒：", _reminderCombo, 2, 4);
            _customReminderNumeric = new NumericUpDown { Minimum = 0, Maximum = 100000, Dock = DockStyle.Fill, Enabled = false };
            AddLabeledControl(panel, "自定义分钟：", _customReminderNumeric, 0, 5);
            _timeZoneCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _timeZoneCombo.Items.AddRange(new object[] { "Asia/Shanghai", "Asia/Hong_Kong", "Asia/Taipei", "Asia/Tokyo", "UTC", "America/New_York", "America/Los_Angeles", "Europe/London", "Europe/Paris" });
            AddLabeledControl(panel, "时区：", _timeZoneCombo, 2, 5);
            _descriptionText = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical };
            AddLabeledControl(panel, "备注：", _descriptionText, 0, 6);
            panel.SetColumnSpan(_descriptionText, 3);
            panel.SetRowSpan(_descriptionText, 2);

            WireEditorChanged(panel);
            return panel;
        }

        private Control BuildPreviewPanel()
        {
            var group = new GroupBox { Text = "倒数预览", Dock = DockStyle.Fill, Padding = new Padding(8) };
            _previewList = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, VirtualMode = true };
            _previewList.Columns.Add("日期", 120);
            _previewList.Columns.Add("标题", 440);
            _previewList.Columns.Add("剩余天数", 100);
            _previewList.Columns.Add("UID", 420);
            _previewList.RetrieveVirtualItem += PreviewListOnRetrieveVirtualItem;
            group.Controls.Add(_previewList);
            return group;
        }

        private void PreviewListOnRetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            if (e.ItemIndex < 0 || e.ItemIndex >= _previewEvents.Count)
            {
                e.Item = new ListViewItem(string.Empty);
                return;
            }

            var item = _previewEvents[e.ItemIndex];
            var row = new ListViewItem(item.Date.ToString("yyyy-MM-dd"));
            row.SubItems.Add(item.Title);
            row.SubItems.Add(item.DaysRemaining.ToString());
            row.SubItems.Add(item.Uid);
            e.Item = row;
        }

        private Control BuildButtonPanel()
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
            AddButton(panel, "新建项目", NewProject);
            AddButton(panel, "生成ICS", ExportCurrentIcs);
            AddButton(panel, "刷新倒数", RefreshPreview);
            AddButton(panel, "打开ICS", OpenIcs);
            AddButton(panel, "导出", ExportCurrentIcs);
            AddButton(panel, "保存项目", SaveProject);
            AddButton(panel, "打开项目", OpenProject);
            AddButton(panel, "删除项目", DeleteProject);
            AddButton(panel, "批量导入", BatchImport);
            AddButton(panel, "批量导出", BatchExport);
            return panel;
        }

        private void AddButton(FlowLayoutPanel panel, string text, Action action)
        {
            var button = new Button { Text = text, Width = 86, Height = 30 };
            button.Click += (_, __) => RunWithMessage(action);
            panel.Controls.Add(button);
        }

        private TextBox AddTextRow(TableLayoutPanel panel, string label, int column, int row)
        {
            var textBox = new TextBox { Dock = DockStyle.Fill };
            AddLabeledControl(panel, label, textBox, column, row);
            return textBox;
        }

        private TextBox AddWideTextRow(TableLayoutPanel panel, string label, int row)
        {
            var textBox = new TextBox { Dock = DockStyle.Fill };
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight }, 0, row);
            panel.Controls.Add(textBox, 1, row);
            panel.SetColumnSpan(textBox, 3);
            return textBox;
        }

        private void AddLabeledControl(TableLayoutPanel panel, string label, Control control, int column, int row)
        {
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight }, column, row);
            panel.Controls.Add(control, column + 1, row);
        }

        private void WireEditorChanged(Control root)
        {
            foreach (Control control in root.Controls)
            {
                if (control is TextBox textBox)
                {
                    textBox.TextChanged += (_, __) => EditorChanged();
                }
                else if (control is ComboBox comboBox)
                {
                    comboBox.TextChanged += (_, __) => EditorChanged();
                    comboBox.SelectedIndexChanged += (_, __) => EditorChanged();
                }
                else if (control is NumericUpDown numeric)
                {
                    numeric.ValueChanged += (_, __) => EditorChanged();
                }
                else if (control is DateTimePicker datePicker)
                {
                    datePicker.ValueChanged += (_, __) => EditorChanged();
                }
            }
        }

        private void EditorChanged()
        {
            if (_loading || CurrentProject == null)
            {
                return;
            }

            SaveEditorToCurrent();
            RefreshProjectListText();
            RefreshPreview();
        }

        private void AddProject(CountdownProject project)
        {
            _projects.Add(project);
            _projectList.Items.Add(project);
            _projectList.SelectedItem = project;
        }

        private void NewProject()
        {
            AddProject(new CountdownProject
            {
                ProjectName = "新倒数项目",
                Title = "春节",
                TargetDate = new DateTime(2027, 2, 6),
                StartDate = new DateTime(2026, 2, 6)
            });
            SetStatus("已新建项目。");
        }

        private void LoadCurrentToEditor()
        {
            var project = CurrentProject;
            if (project == null)
            {
                return;
            }

            _loading = true;
            _projectNameText.Text = project.ProjectName;
            _titleText.Text = project.Title;
            _targetDatePicker.Value = project.TargetDate;
            _startDatePicker.Value = CountdownEngine.GetStartDate(project);
            _templateText.Text = project.Template;
            _finishTemplateText.Text = project.FinishTemplate;
            _categoryCombo.Text = project.Category;
            _reminderCombo.SelectedIndex = ReminderToIndex(project.Reminder);
            _customReminderNumeric.Value = Math.Max(_customReminderNumeric.Minimum, Math.Min(_customReminderNumeric.Maximum, project.CustomReminderMinutes));
            var timeZone = string.IsNullOrWhiteSpace(project.TimeZone) ? "Asia/Shanghai" : project.TimeZone;
            if (!_timeZoneCombo.Items.Contains(timeZone))
            {
                _timeZoneCombo.Items.Add(timeZone);
            }
            _timeZoneCombo.Text = timeZone;
            _descriptionText.Text = project.Description;
            _loading = false;
            RefreshPreview();
        }

        private void SaveEditorToCurrent()
        {
            var project = CurrentProject;
            if (project == null)
            {
                return;
            }

            project.ProjectName = _projectNameText.Text.Trim();
            project.Title = _titleText.Text.Trim();
            project.TargetDate = _targetDatePicker.Value.Date;
            project.StartMode = "StartDate";
            project.StartDate = _startDatePicker.Value.Date;
            project.BeforeDays = (project.TargetDate - project.StartDate.Value).Days;
            project.Template = _templateText.Text;
            project.FinishTemplate = _finishTemplateText.Text;
            project.Category = _categoryCombo.Text.Trim();
            project.Reminder = IndexToReminder(_reminderCombo.SelectedIndex);
            project.CustomReminderMinutes = (int)_customReminderNumeric.Value;
            project.TimeZone = _timeZoneCombo.Text.Trim();
            project.Description = _descriptionText.Text;
            project.LastModifiedAt = DateTime.Now;
        }

        private void RefreshPreview()
        {
            SaveEditorToCurrent();
            _previewList.VirtualListSize = 0;
            _previewEvents = new List<CountdownEvent>();
            var project = CurrentProject;
            if (project == null)
            {
                SetStatus("没有选中的项目。");
                return;
            }

            List<CountdownEvent> events;
            try
            {
                events = _engine.Generate(project);
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message);
                return;
            }
            _previewEvents = events;
            _previewList.VirtualListSize = events.Count;
            _previewList.Invalidate();

            SetStatus($"已生成 {events.Count} 个事件，预览已完整显示，兼容 RFC5545。");
        }

        private void SaveProject()
        {
            SaveEditorToCurrent();
            var project = CurrentProject;
            if (project == null)
            {
                return;
            }

            using (var dialog = new SaveFileDialog { Filter = "倒数项目 (*.cdp)|*.cdp", FileName = $"{project.ProjectName}.cdp" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _projectService.Save(dialog.FileName, project);
                    SetStatus($"项目已保存：{dialog.FileName}");
                }
            }
        }

        private void OpenProject()
        {
            using (var dialog = new OpenFileDialog { Filter = "倒数项目 (*.cdp)|*.cdp" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    AddProject(_projectService.Load(dialog.FileName));
                    SetStatus($"项目已打开：{dialog.FileName}");
                }
            }
        }

        private void DeleteProject()
        {
            var project = CurrentProject;
            if (project == null)
            {
                return;
            }

            if (MessageBox.Show(this, $"删除项目“{project.ProjectName}”？已导出的 ICS 文件不会被删除。", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            var index = _projectList.SelectedIndex;
            _projects.Remove(project);
            _projectList.Items.Remove(project);
            if (_projectList.Items.Count > 0)
            {
                _projectList.SelectedIndex = Math.Min(index, _projectList.Items.Count - 1);
            }
            SetStatus("项目已删除。");
        }

        private void ExportCurrentIcs()
        {
            SaveEditorToCurrent();
            var project = CurrentProject;
            if (project == null)
            {
                return;
            }

            using (var dialog = new SaveFileDialog { Filter = "ICS 日历 (*.ics)|*.ics", FileName = $"{project.ProjectName}倒数.ics" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _icsService.Export(dialog.FileName, project);
                    SetStatus($"ICS 已导出：{dialog.FileName}");
                }
            }
        }

        private void OpenIcs()
        {
            using (var dialog = new OpenFileDialog { Filter = "ICS 日历 (*.ics)|*.ics" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                var result = _icsService.Open(dialog.FileName);
                if (result.IsGeneratedByApp && result.RestoredProject != null)
                {
                    AddProject(result.RestoredProject);
                    MessageBox.Show(this, result.Message, "打开 ICS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var browser = new IcsBrowserForm(result.Events, result.Message))
                {
                    browser.ShowDialog(this);
                }
            }
        }

        private void BatchImport()
        {
            SaveEditorToCurrent();
            using (var dialog = new OpenFileDialog { Filter = "Excel 文件 (*.xlsx;*.xls)|*.xlsx;*.xls" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                var defaults = CurrentProject ?? new CountdownProject();
                var result = _importService.ImportExcel(dialog.FileName, defaults);
                foreach (var project in result.Projects)
                {
                    AddProject(project);
                }

                var message = $"已导入 {result.Projects.Count} 个项目。";
                if (result.Errors.Count > 0)
                {
                    message += Environment.NewLine + string.Join(Environment.NewLine, result.Errors.Take(12));
                }

                MessageBox.Show(this, message, "批量导入", MessageBoxButtons.OK, result.Errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                SetStatus(message.Split(new[] { Environment.NewLine }, StringSplitOptions.None)[0]);
            }
        }

        private void BatchExport()
        {
            if (_projects.Count == 0)
            {
                return;
            }

            var choice = MessageBox.Show(this, "选择“是”将全部项目合并为一个 ICS。\n选择“否”将选中的项目分别导出为独立 ICS。", "批量导出", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (choice == DialogResult.Cancel)
            {
                return;
            }

            if (choice == DialogResult.Yes)
            {
                using (var dialog = new SaveFileDialog { Filter = "ICS 日历 (*.ics)|*.ics", FileName = "全部项目.ics" })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        _icsService.ExportMerged(dialog.FileName, _projects);
                        SetStatus($"已批量合并导出 {_projects.Count} 个项目：{dialog.FileName}");
                    }
                }
                return;
            }

            var selectedProjects = _projectList.SelectedItems.Cast<CountdownProject>().ToList();
            if (selectedProjects.Count == 0)
            {
                selectedProjects = _projects.ToList();
            }

            using (var dialog = new FolderBrowserDialog { Description = "选择独立 ICS 导出文件夹" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    foreach (var project in selectedProjects)
                    {
                        var fileName = SanitizeFileName(project.ProjectName) + "倒数.ics";
                        _icsService.Export(Path.Combine(dialog.SelectedPath, fileName), project);
                    }

                    SetStatus($"已独立导出 {selectedProjects.Count} 个项目到：{dialog.SelectedPath}");
                }
            }
        }

        private void RunWithMessage(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "操作失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus(ex.Message);
            }
        }

        private void RefreshProjectListText()
        {
            var index = _projectList.SelectedIndex;
            _projectList.DisplayMember = string.Empty;
            _projectList.DisplayMember = nameof(CountdownProject.ProjectName);
            _projectList.SelectedIndex = index;
        }

        private void SetStatus(string text)
        {
            _statusLabel.Text = text;
        }

        private void ShowAbout()
        {
            MessageBox.Show(this, "Countdown Calendar Editor V1.0\n倒数日历编辑器", "关于", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static int ReminderToIndex(ReminderKind reminder)
        {
            switch (reminder)
            {
                case ReminderKind.SameDay:
                    return 1;
                case ReminderKind.OneDayBefore:
                    return 2;
                case ReminderKind.TwoHoursBefore:
                    return 3;
                case ReminderKind.Custom:
                    return 4;
                default:
                    return 0;
            }
        }

        private static ReminderKind IndexToReminder(int index)
        {
            switch (index)
            {
                case 1:
                    return ReminderKind.SameDay;
                case 2:
                    return ReminderKind.OneDayBefore;
                case 3:
                    return ReminderKind.TwoHoursBefore;
                case 4:
                    return ReminderKind.Custom;
                default:
                    return ReminderKind.None;
            }
        }

        private static string SanitizeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var safe = new string((name ?? "倒数项目").Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
            return string.IsNullOrWhiteSpace(safe) ? "倒数项目" : safe;
        }
    }
}
