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

    // Workspace — empty state.

    public const string EmptyWorkspace = "لم تُضف أي صورة بعد";
    public const string EmptyWorkspaceHint = "استورد صورة أشعة للبدء، أو اسحبها إلى النافذة.";
    public const string EmptyImport = "استيراد صورة";
    public const string DicomNotSupported = "ملفات DICOM غير مدعومة.";
    public const string Size = "المقاس";

    // Workspace — thumbnail status.

    public const string StatusReady = "جاهزة";
    public const string StatusProcessing = "تُعالَج";
    public const string StatusDone = "تمت";
    public const string StatusFailed = "فشلت";

    // Workspace — algorithms.

    public const string AutoAlgorithm = "ذكي (توصية تلقائية)";
    public const string AutoAlgorithmShort = "ذكي";
    public const string AutoAlgorithmDescription = "يحلّل الصورة ويختار خوارزمية التحسين الأنسب تلقائياً.";
    public const string AlgorithmPanelTitle = "اختيار خوارزمية التحسين";
    public const string RecommendedChip = "موصى به";
    public const string RecommendationFormat = "التوصية: {0} — {1}";
    public const string RecommendationUnavailable = "تعذّر تحليل الصورة الحالية.";
    public const string RecommendationNoImage = "اختر صورة لعرض التوصية.";
    public const string AnalyzingRecommendation = "جارٍ تحليل الصورة…";
    public const string Close = "إغلاق";

    // Workspace — processing.

    public const string ProcessDialogTitle = "المعالجة";
    public const string ProcessAllFormat = "كل الصور ({0})";
    public const string ProcessSelectedOnly = "الصورة المحددة فقط";
    public const string Start = "بدء";
    public const string ProcessCounterFormat = "{0} من {1}";
    public const string ProcessComplete = "اكتملت المعالجة.";
    public const string ImageProcessingFailedFormat = "تعذّرت معالجة الصورة: {0}";
    public const string SelectionRequired = "اختر صورة واحدة على الأقل.";

    // Workspace — export and share.

    public const string ExportNoEnhanced = "لا توجد صور محسّنة للتصدير. عالج الصور أولاً.";
    public const string ExportFailedFormat = "تعذّر تصدير الصورة: {0}";
    public const string ExportResultFormat = "تم تصدير {0} من الصور إلى {1}.";
    public const string OriginalFolders = "مجلدات الملفات الأصلية";
    public const string ShowInFolder = "إظهار في المجلد";
    public const string ShareNeedsEnhanced = "تتم المشاركة بعد معالجة الصورة أولاً.";
    public const string ShareResultFormat = "تم نسخ «{0}» إلى الحافظة.";
    public const string ShareFailed = "تعذّر نسخ الملف إلى الحافظة.";

    // Workspace — import feedback.

    public const string DroppedNotImageFormat = "الملف «{0}» ليس صورة مدعومة.";
    public const string ImportFailedFormat = "تعذّر استيراد الصورة: {0}";

    // Workspace — viewer controls.

    public const string FitImage = "ملاءمة";
    public const string ActualSize = "1:1";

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
