namespace Elmabrah.App.Strings;

/// <summary>
/// Every user-facing Arabic string shown by the application. Views refer to these constants
/// through <c>x:Static</c> so no Arabic copy lives inside XAML.
/// </summary>
public static class Ar
{
    /// <summary>The application name; the only Latin word shown by the interface.</summary>
    public const string AppName = "ELMABRAH Scanner";

    // Onboarding — welcome.

    public const string WelcomeParagraph =
        "تطبيق متخصص في تحسين صور الأشعة، مبني على معالجات الجودة في محرك معالجة الصور المدمج. " +
        "يوفّر عدة خوارزميات للتحسين يمكن التبديل بينها من مساحة العمل. " +
        "يعمل التطبيق بالكامل دون اتصال بالإنترنت، ولا يعدّل الملف الأصلي مطلقاً.";

    public const string WelcomeCredit = "تم بناء هذا التطبيق بالكامل بواسطة محمد شريف";

    // Onboarding — first scan.

    public const string FirstScanHeadline = "ابدأ الآن بتحسين أول صورة أشعة";
    public const string DropZoneHint = "اسحب صورة الأشعة هنا أو اضغط للاختيار";
    public const string ChooseImage = "اختيار صورة";

    // Onboarding — processing overlay.

    public const string ProcessingImage = "جارٍ معالجة الصورة…";
    public const string ProcessingEnhance = "جارٍ تحسين الجودة…";
    public const string ProcessingPrepare = "جارٍ تجهيز النتيجة…";
    public const string Cancel = "إلغاء";

    // Onboarding — result.

    public const string Original = "الأصل";
    public const string Enhanced = "المحسّن";
    public const string ResultFollowUp =
        "هل أعجبتك الصورة؟ اضغط متابعة لاستخدام التطبيق والتحكم في نوع خوارزمية التحسين";

    // Shared navigation.

    public const string Continue = "متابعة";

    // Workspace top bar.

    public const string Import = "استيراد";
    public const string Algorithms = "الخوارزميات";
    public const string Process = "المعالجة";
    public const string Compare = "المقارنة";
    public const string Export = "تصدير";
    public const string Share = "مشاركة";

    public const string WorkspacePlaceholder = "مساحة العمل قيد الإعداد";

    // Dialog titles and filters.

    public const string OpenImageTitle = "اختيار صورة أشعة";
    public const string SaveEnhancedTitle = "حفظ الصورة المحسّنة";
    public const string FolderTitle = "اختيار مجلد";
    public const string ConfirmTitle = "تأكيد";

    public const string ImageDialogFilter =
        "صور الأشعة|*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp;*.webp|كل الملفات|*.*";

    public const string SaveDialogFilter =
        "صورة محسّنة|*.png;*.jpg;*.jpeg;*.tif;*.tiff|كل الملفات|*.*";

    public const string FolderDialogDescription = "اختر مجلداً";

    // Messages.

    public const string ProcessingCancelled = "تم إلغاء المعالجة.";
    public const string ProcessingFailed = "تعذّرت معالجة الصورة. تحقّق من الملف وحاول مرة أخرى.";
    public const string SettingsSaveFailed = "تعذّر حفظ الإعدادات. ستعرض شاشة البداية مرة أخرى في التشغيل القادم.";
}
