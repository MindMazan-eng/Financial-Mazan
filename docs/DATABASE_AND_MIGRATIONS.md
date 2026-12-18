# پایگاه داده و Migration

## اصول
SQLite محلی؛ PRAGMA foreign_keys=ON؛ WAL در صورت سازگاری فایل‌سیستم؛ busy_timeout؛ تراکنش صریح؛ Migrationهای افزایشی و نسخه‌دار؛ Backup قبل از Migrationهای مخرب.

## جداول پایه پیشنهادی
AppUsers, Roles, Permissions, UserRoles, RolePermissions, UserKeys, AuditEvents, AppSettings, SchemaMigrations, NumberSequences, Parties, PartyContacts, ProductGroups, Products, Units, PackagingTypes, BasketTypes, Banks, BankAccounts, Warehouses, Vehicles, Drivers, Employees, Partners, ExpenseGroups, PaymentMethods, OperationTypes, AccountGroups, Accounts.

## اسناد و گردش کالا
Documents, DocumentLines, DocumentApprovals, WeighTickets, PurchaseDocuments, SalesDocuments, SortingBatches, SortingOutputs, InventoryMovements, InventoryBalances, BasketMovements, PartnerAllocations, ExpenseDocuments.

## مالی
BankTransactions, Cheques, Settlements, JournalEntries, JournalLines, AccountBalances (در صورت استفاده صرفاً Projection قابل بازسازی).

## فیلدهای مشترک سند
Id, DocumentNo, DocumentDate, Status (DRAFT/REVIEW/APPROVED/REJECTED/REVERSED), SourceType, SourceId, CreatedBy, CreatedAt, ApprovedBy, ApprovedAt, ReversalOfId, IdempotencyKey, Notes, RowVersion.

## Audit
ActorUserId، Action، EntityType، EntityId، Timestamp، BeforeJson/AfterJson با حذف Secretها، Reason و CorrelationId. Audit قابل حذف از UI نیست.

## قواعد داده
- Code یکتا و غیرقابل تغییر پس از استفاده؛ DisplayName قابل ویرایش.
- Soft delete برای Master Data استفاده‌شده؛ غیرفعال‌سازی به‌جای حذف.
- سند قطعی immutable؛ اصلاح با Reversal/Adjustment.
- هیچ مانده‌ای بدون Ledger منبع حقیقت نیست.
- Seed فقط بانک‌ها، واحدهای عمومی، گروه‌های پایه و OperationTypeهای نمونه؛ بدون فاکتور، قبض، چک، مانده یا طرف حساب واقعی.
- تمام Migrationها در دیتابیس کپی با Backup/Restore تست شوند.

## Migrationهای فعلی فروش/صافی (DDL در CI build شده؛ اجرای migration واقعی هنوز تأیید نشده)
- Version 1 baseline برای دیتابیس Foundation Alpha موجود.
- Version 2 مرجع گرید محصول، جهت و گرید قبض، فاکتور متصل به خروج، revisionهای صافی، ردیف‌ها/هزینه‌ها، تاریخچه ردیف و هزینه، snapshot محاسبات و اصل فایل BLOB را می‌افزاید.
- Version 3 تاریخچه تغییرات فیلدهای سربرگ صافی را اضافه می‌کند.
- اصل فایل فقط در `SalesSettlements.OriginalFileBytes` ذخیره می‌شود؛ SHA-256 و metadata همان رکورد را توصیف می‌کنند. سرویس پیوست مستقل یا کپی پوشه‌ای دوم ساخته نشده است.
- Reset عملیاتی جدول‌های فاکتور/صافی، ردیف/هزینه و تاریخچه‌های هر سه سطح را پاک می‌کند؛ preview شمارش هرکدام را نمایش می‌دهد. Factory Reset علاوه بر آن گریدها را حذف می‌کند.
- Harness دستی Python با SQLite 3.40.1، DDL استخراج‌شده نسخه‌های ۱ تا ۳، پرس‌وجوی ترکیبی تاریخچه (سربرگ/ردیف/هزینه/گردش)، بازگردانی REVIEW→DRAFT و ترتیب حذفِ مدل‌شده مطابق Reset با `foreign_key_check` را گذراند. این harness، `Database.ApplyFoundationMigrations` در C#، SQLite provider واقعی برنامه، Backup/Restore یا Windows را اجرا نمی‌کند.
- C# در ۴۳ فایل parse نحوی، XAML در ۱۸ فایل parse XML و ۹۸ اتصال رویداد بررسی ایستا شده‌اند. پس از آن Windows GitHub Actions در Run `50304132364` تست‌های دامنه و Build x64 را با موفقیت اجرا کرد.
- Workflow فعلی `Database.ApplyFoundationMigrations` را با SQLite provider برنامه فراخوانی نمی‌کند؛ upgrade واقعی v1→v3، Backup/Restore و Reset integration همچنان به تست اختصاصی Windows نیاز دارند.
