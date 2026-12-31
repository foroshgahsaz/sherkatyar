# نصب Windows Service (شرکت‌یار)

## پیش‌نیاز روی سرور

- Windows 10/11 یا Windows Server
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (فقط برای publish روی همان ماشین؛ خروجی self-contained است)
- برای چند کاربر هم‌زمان: **SQL Server Express** (پیش‌فرض اسکریپت: `.\SQLEXPRESS`)
- اجرای **Run as Administrator**

## نصب یک‌کلیک

1. ریپو را روی سرور clone کنید.
2. راست‌کلیک **`install.cmd`** → Run as administrator

یا PowerShell:

```powershell
cd deploy\windows
.\Install-Sherkatyar.ps1
```

### گزینه‌ها

| پارامتر | توضیح |
|---------|--------|
| `-InstallDir` | پیش‌فرض `C:\Sherkatyar\App` |
| `-Port` | پیش‌فرض `5291` |
| `-SqlServerConnectionString` | رشته اتصال SQL |
| `-UseSqlite` | دیتابیس فایلی (دفتر کوچک / تست) |
| `-SkipPublish` | فقط ثبت مجدد سرویس |

## پس از نصب

- آدرس: `http://<IP-سرور>:5291`
- سرویس: `services.msc` → **Sherkatyar**
- بک‌آپ SQL از `/admin#backups` (فایل zip شامل `.bak`)

## حذف

```powershell
.\Uninstall-Sherkatyar.ps1              # فقط سرویس
.\Uninstall-Sherkatyar.ps1 -RemoveFiles  # + پاک کردن پوشه نصب
```