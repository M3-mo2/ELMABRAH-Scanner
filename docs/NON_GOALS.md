# Non-goals

These are deliberately out of scope. Future work must not drift into them without a new,
explicit decision from the owner.

- **No DICOM parsing.** DICOM is not an input format; the application reads ordinary image
  files (PNG, JPEG, TIFF, BMP, WebP) and says so in the interface.
- **No PACS, HL7, or hospital integration.** The application is a standalone desktop tool.
- **No cloud sync, accounts, licensing, or subscriptions.** There is no server component.
- **No telemetry, analytics, crash reporting, or usage tracking.** Nothing leaves the machine.
- **No network access at runtime.** The application must start and work with no internet
  connection and no install privileges.
- **No batch folders.** A flat multi-select import is the whole batch model.
- **No automatic bulk processing without a confirmation.** The user always chooses all images
  or the selected image.
- **No mutation of the source file.** The original radiograph is the medical record and is
  only read, never written, renamed, or overwritten.
- **No Windows 10/11-only APIs.** Windows 7 SP1 with .NET Framework 4.8 is the floor.
- **No installer, MSI, or service.** The portable folder is the delivery format.
