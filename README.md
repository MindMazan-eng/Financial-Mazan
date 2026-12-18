# MindMazan مازن
Financial operations system 

نرم‌افزار دسکتاپ مدیریت سورتینگ و بازرگانی محصولات کشاورزی؛ طراحی‌شده برای اجرای آفلاین روی Windows 8.1 x64 به بالا.

## وضعیت فعلی
**0.1.0-foundation — نسخه آزمایشی زیرساخت، نه نسخه عملیاتی نهایی**

در این نسخه پوسته WPF فارسی RTL، ورود مدیر، مدیریت اولیه کاربران و کلید خصوصی، اطلاعات پایه، ثبت قبض باسکول، صف تأیید مدیر، Backup و پاکسازی کنترل‌شده دیتابیس پیاده‌سازی شده است. همچنین افزوده شده: فاکتور فروش پایه متصل به خروج باسکول تأییدشده و گردش صافی فروشنده با نسخه‌بندی، ردیف/هزینه‌های قابل‌ناقص‌ماندن، محاسبات ریالی، تحلیل مقدماتی وزن/گرید، نگهداری BLOB اصل فایل و تاریخچه تغییرات.

این بخش فروش یک foundation محدود است، نه موتور عملیاتی کامل: فعلاً تک‌خروجی/تک‌محصولی است، OCR ندارد و Posting حسابداری/انبار انجام نمی‌دهد. خرید، سورتینگ، انبار، سبد، بانک، چک، حسابداری دوطرفه و Import/Export کامل نیز ساخته نشده‌اند. از این نسخه برای ثبت عملیات واقعی استفاده نکنید.

## فناوری
- WPF / C# 7.3 / .NET Framework 4.8
- SQLite محلی
- MVVM-oriented modular desktop architecture
- Windows x64
- آفلاین برای عملیات روزمره

## Build و Test
    dotnet restore Mazandasht.sln
    dotnet test tests/Mazandasht.Core.Tests/Mazandasht.Core.Tests.csproj -c Release
    dotnet build src/Mazandasht.Desktop/Mazandasht.Desktop.csproj -c Release -p:PlatformTarget=x64

GitHub Actions روی Windows Server 2022 برای تغییرات فعلی فروش/صافی، Restore، تست‌های دامنه و Build x64 را با موفقیت گذرانده است (Run `50304132364`؛ جزئیات در `docs/PROJECT_STATUS.md`). این CI اجرای migration با SQLite provider برنامه، Backup/Restore یا Windows 8.1 واقعی را پوشش نمی‌دهد؛ از این Foundation برای عملیات واقعی استفاده نکنید.

## Installer Foundation Alpha
Workflow ساخت Installer در پوشه .github/workflows قرار دارد. آخرین Artifact و شواهد Build در docs/PROJECT_STATUS.md ثبت شده‌اند. Artifactهای GitHub Actions زمان‌دارند و جایگزین Release دائمی نیستند.

## مستندات اصلی
- MASTER_PROMPT_FA.md — دستور مادر
- AGENTS.md — قوانین ایجنت‌ها
- docs/ — معماری، نیازمندی‌ها، گردش عملیات، فرهنگ داده و تست
- prompts/agents/ — نقش‌های تخصصی
- installer/ — اسکریپت نصب Foundation Alpha
- templates/ — قالب‌های خالی CSV

## داده و امنیت
هیچ داده عملیاتی واقعی در Seed قرار نگرفته است. فایل‌های Excel واقعی، رمزها، کلیدهای خصوصی و دیتابیس عملیاتی نباید وارد Git شوند.
