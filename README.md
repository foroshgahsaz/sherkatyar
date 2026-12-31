# شرکت‌یار (`sherkatyar`)

نرم‌افزار جامع مدیریت شرکت برای شبکه داخلی — UI مطابق **Outlook Web RTL**.

## پیش‌نیاز

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10+ / Server (استقرار نهایی + SQL Server Express)

## اجرا

از **ریشه ریپو** (پیشنهادی):

```bash
./run-dev.sh
```

ویندوز (CMD یا Git Bash):

```bat
run-dev.bat
```

یا دستی:

```bash
cd src/Modiresho.Web
rm -f modiresho.db   # بعد از هر تغییر بزرگ schema
dotnet run --launch-profile http
```

از ریشه بدون اسکریپت:

```bash
dotnet run --project src/Modiresho.Web --launch-profile http
```

مرورگر: `http://localhost:5291` — صفحه ورود.

### کاربران نمونه (رمز: `modiresho123`)

| کاربر | نقش |
|--------|-----|
| `admin` | مدیر سیستم |
| `hr` | منابع انسانی (مرحله تأیید HR) |
| `reza` | سرپرست |
| `manager` | مدیر واحد |
| `ceo` | مدیرعامل |
| `sara` / `hussein` | پرسنل |

## قابلیت‌های فعلی

- **احراز هویت** کوکی + نقش برای گردش کار
- **مرخصی**: سقف/مانده سالانه، درخواست با پرسنل، مسیر سرپرست → HR → مدیر واحد → مدیرعامل، تقویم تیمی پس از تأیید
- **تنخواه**: چند ردیف، پیوست فاکتور، تأیید چندمرحله‌ای، کسر مانده صندوق پس از تأیید نهایی، شارژ/تسویه در `/admin`
- **پرسنل**: قرارداد نمونه، مدارک با آپلود و سطح دسترسی، تماس/اضطراری
- **اموال**: استهلاک خطی ساده، ارزش دفتری، گردش تحویل نمونه، تعمیرات، موجودی‌گیری، QR روی جزئیات، CSV گزارش
- **مدیریت** (`/admin`): **حساب‌های ورود** (`/admin#users`)، **بک‌آپ** (`/admin#backups`)، انواع مرخصی، سقف، تنخواه، CSV
- **وظایف (کانبان)**: گزارش مسئول، چک‌لیست، پیوست، تقویم شمسی پاپ‌آپ روی موعد
- **گزارش**: `/api/reports/*.csv`
- **دیتابیس**: SQLite در توسعه؛ `appsettings.Production.json` برای SQL Server (`Database:Provider`)

## فونت

Abar Mid FaNum از [pluto/public/fonts](https://github.com/foroshgahsaz/pluto/tree/main/public/fonts).

## نصب Windows Service (شبکه داخلی)

از پوشه `deploy/windows` با دسترسی Administrator:

- **`install.cmd`** — publish + ثبت سرویس **Sherkatyar** + فایروال پورت 5291
- جزئیات: [deploy/windows/README.md](deploy/windows/README.md)

پس از نصب: `http://<IP-سرور>:5291` — با `appsettings.Production.json` و SQL Server (یا `-UseSqlite`).

بک‌آپ SQL از `/admin#backups` در zip شامل `modiresho.bak` است.

## فاز بعد

WinUI Shell، MSI، AD/LDAP.

## ساختار

| مسیر | توضیح |
|------|--------|
| `src/Modiresho.Web/Components/Outlook/` | کارتابل |
| `src/Modiresho.Web/Auth/` | ورود و نقش |
| `src/Modiresho.Web/Services/` | فایل، گزارش، اموال، تنخواه، مانده مرخصی |
| `src/Modiresho.Web/App_Data/uploads/` | پیوست‌ها (gitignore) |