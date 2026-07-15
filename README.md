# Countdown Calendar Editor（倒数日历编辑器）

Countdown Calendar Editor 是一个 Windows 桌面工具，用于创建、编辑、保存、重新打开和导出倒数日历项目。应用会根据目标日期和开始倒数日期生成每天的全天倒数事件，并导出符合 RFC5545 的 ICS 日历文件，可导入 Outlook、Google Calendar、Apple Calendar、Windows 日历等软件。

## 功能特性

- 新建、编辑、删除倒数项目。
- 保存和打开 `.cdp` 项目文件。
- 按“开始日期”和“目标日期”自动计算倒数天数。
- 实时预览全部倒数事件，长日期范围使用虚拟列表显示。
- 导出单个项目 ICS。
- 批量导入 Excel，支持 `标题`、`日期` 两列。
- 批量导出为合并 ICS，或将选中项目导出为独立 ICS。
- 打开本软件生成的 ICS 并恢复倒数配置。
- 打开第三方 ICS 并只读浏览事件。
- 支持分类、备注、提醒和时区选择。

## 技术栈

- C#
- .NET Framework 4.8
- WinForms
- Ical.Net
- Newtonsoft.Json
- ExcelDataReader
- MSTest

## 目录结构

```text
Countdown Calendar Editor
├── Models
├── Services
├── UI
├── Tests
├── Program.cs
├── CountdownCalendarEditor.csproj
└── CountdownCalendarEditor.sln
```

## 构建和测试

还原依赖：

```powershell
dotnet restore CountdownCalendarEditor.sln
```

构建：

```powershell
dotnet msbuild CountdownCalendarEditor.sln /t:Build /p:Configuration=Debug /m
```

运行测试：

```powershell
dotnet test CountdownCalendarEditor.sln --no-build --configuration Debug
```

构建后的程序位置：

```text
bin\Debug\net48\CountdownCalendarEditor.exe
```

## 使用说明

1. 打开程序后，左侧显示项目列表，右侧编辑当前倒数项目。
2. 填写项目名称、事件名称、目标日期和开始日期。
3. 程序会自动计算剩余天数，并在预览区域显示完整事件列表。
4. 可设置标题模板、当天标题、分类、提醒、时区和备注。
5. 点击“保存项目”保存为 `.cdp`。
6. 点击“导出”或“生成ICS”导出 `.ics`。
7. 点击“打开项目”可重新打开 `.cdp` 编辑。
8. 点击“打开ICS”可读取已有 `.ics`；本软件生成的 ICS 会恢复配置，第三方 ICS 只支持浏览。

## 模板变量

标题模板和当天标题支持以下变量：

| 变量 | 说明 |
| --- | --- |
| `{Title}` | 事件名称 |
| `{Days}` | 剩余天数 |
| `{Date}` | 目标日期，格式为 `yyyy-MM-dd` |
| `{Year}` | 目标年份 |
| `{Month}` | 目标月份 |
| `{Day}` | 目标日期中的日 |

示例：

```text
距离{Title}还有{Days}天
今天就是{Title}！
```

## 项目文件

项目保存为 `.cdp` JSON 文件，包含项目配置、版本、创建时间、最后修改时间和稳定的倒数 ID。

示例字段：

```json
{
  "Version": "1.0",
  "CountdownId": "xxxx",
  "ProjectName": "春节",
  "Title": "春节",
  "TargetDate": "2027-02-06T00:00:00",
  "StartMode": "StartDate",
  "StartDate": "2026-02-06T00:00:00",
  "BeforeDays": 365,
  "Template": "距离{Title}还有{Days}天",
  "FinishTemplate": "今天就是{Title}！",
  "Reminder": "None",
  "Category": "节日",
  "Description": "",
  "TimeZone": "Asia/Shanghai"
}
```

## ICS 元数据

导出的 ICS 会写入应用元数据，便于以后恢复为可编辑项目：

```text
X-APP-NAME:Countdown Calendar Editor
X-APP-VERSION:1.0
X-COUNTDOWN-ID:xxxx
X-COUNTDOWN-TITLE:春节
X-COUNTDOWN-TARGET:2027-02-06
X-COUNTDOWN-START:365
X-COUNTDOWN-START-DATE:2026-02-06
X-COUNTDOWN-TEMPLATE:距离{Title}还有{Days}天
X-COUNTDOWN-FINISH:今天就是{Title}！
```

事件 UID 使用稳定规则生成，重新导出同一项目时可保持事件身份稳定。

## Excel 批量导入

Excel 第一张工作表需要包含以下列：

| 标题 | 日期 |
| --- | --- |
| 春节 | 2027/2/6 |
| 生日 | 2026/8/12 |

导入后，每一行会创建一个倒数项目，并继承当前项目的模板、提醒、分类和时区设置。
