# شرکت‌یار / مدیرشو (`sherkatyar`)

نرم‌افزار جامع مدیریت شرکت برای شبکه داخلی — UI مطابق **Outlook Web RTL** (مرجع: `design/outlook-shell.original.html`).

## پیش‌نیاز

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows Server / Windows 10+ برای استقرار نهایی (سرویس + SQL Server Express)

## اجرای توسعه

```bash
cd src/Modiresho.Web
dotnet run
```

مرورگر: آدرسی که در کنسول نمایش داده می‌شود (معمولاً `https://localhost:7xxx`).

## ساختار

| مسیر | توضیح |
|------|--------|
| `design/outlook-shell.original.html` | مرجع ظاهر تأییدشده |
| `src/Modiresho.Web/wwwroot/css/outlook-shell.css` | استایل Outlook |
| `src/Modiresho.Web/Components/Outlook/OutlookApp.razor` | پوسته اصلی + **Fluent Icons** |
| `src/Modiresho.Web/Workspace/` | سرویس کارتابل + گردش کار مرخصی |
| `src/Modiresho.Web/Data/` | EF Core SQLite (`modiresho.db` در توسعه) |

## آیکون‌ها

[Microsoft Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) از طریق پکیج‌های:

- `Microsoft.FluentUI.AspNetCore.Components`
- `Microsoft.FluentUI.AspNetCore.Components.Icons`

## فونت فارسی

فونت سامانه همان **Abar Mid FaNum** ریپوی [pluto](https://github.com/foroshgahsaz/pluto/tree/main/public/fonts) است (`wwwroot/fonts/AbarMidFaNum-Regular.ttf`).

## پایگاه داده (توسعه)

بعد از به‌روزرسانی مدل EF، اگر جدول جدید ساخته نشد، فایل **`src/Modiresho.Web/modiresho.db`** را یک‌بار حذف کنید و دوباره `dotnet run` بزنید (`EnsureCreated` بدون migration).

## وضعیت فعلی

- **مرخصی / تنخواه**: لیست در پوشه‌های مربوط + کارتابل (در انتظار تأیید)؛ تأیید/رد چندمرحله‌ای.
- **پرسنل / اموال**: لیست از DB + پنل جزئیات؛ دکمه **درخواست جدید** فرم ثبت متناسب با پوشه فعال باز می‌کند.
- داده نمونه: واحدها، انواع مرخصی، دو صندوق تنخواه، یک اموال، سه پرسنل.
- مسیر تأیید: سرپرست → مدیر واحد → مدیرعامل.

## فازهای بعد

1. SQL Server در ویندوز (جایگزین SQLite) + احراز هویت LAN  
2. تکمیل اموال (استهلاک، QR، موجودی‌گیری، پیوست فایل) و مانده مرخصی per کاربر  
3. WinUI Shell + Windows Service + نصب‌کننده (حالت تک‌کیس / سرور / کلاینت)  
4. تقویم شمسی در تمام تاریخ‌ها و تقویم تیمی  