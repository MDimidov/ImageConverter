warning: in the working copy of 'README.md', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'docs/architecture.md', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'docs/development-roadmap.md', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'docs/manual-safety-tests.md', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'docs/safe-replacement.md', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'docs/supported-formats.md', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.App/MainWindow.xaml', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.App/ViewModels/MainWindowViewModel.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.App/appsettings.json', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Core/Conversion/OutputFormatExtensions.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Core/Conversion/ReplacementPolicyEvaluator.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Core/Enums/ImageFormat.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Core/Models/AppSettings.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Core/Models/ConversionSettings.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Core/Validation/OutputFormatRules.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Infrastructure/Configuration/JsonSettingsService.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Infrastructure/DependencyInjection/ServiceCollectionExtensions.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Infrastructure/FileSystem/FileImportService.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Infrastructure/Imaging/FileSignatureFormatDetector.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Infrastructure/Imaging/NetVipsImageConversionService.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'src/ImageConverter.Infrastructure/Imaging/NetVipsImageInspector.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'tests/ImageConverter.Core.Tests/OutputFormatRulesTests.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'tests/ImageConverter.Infrastructure.Tests/FileSignatureFormatDetectorTests.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'tests/ImageConverter.IntegrationTests/NetVipsImageConversionServiceTests.cs', LF will be replaced by CRLF the next time Git touches it
 README.md                                          |  15 [32m+++[m[31m-[m
 docs/architecture.md                               |   6 [32m++[m
 docs/development-roadmap.md                        |  16 [32m+++[m[31m-[m
 docs/manual-safety-tests.md                        |   2 [32m+[m
 docs/safe-replacement.md                           |   3 [32m+[m[31m-[m
 docs/supported-formats.md                          |  19 [32m++[m[31m--[m
 src/ImageConverter.App/MainWindow.xaml             |  46 [32m+++++++++[m[31m-[m
 .../ViewModels/MainWindowViewModel.cs              |  79 [32m+++++++++++++++[m[31m-[m
 src/ImageConverter.App/appsettings.json            |  17 [32m++++[m
 .../Conversion/OutputFormatExtensions.cs           |   1 [32m+[m
 .../Conversion/ReplacementPolicyEvaluator.cs       |   5 [32m++[m
 src/ImageConverter.Core/Enums/ImageFormat.cs       |   5 [32m+[m[31m-[m
 src/ImageConverter.Core/Models/AppSettings.cs      |  42 [32m+++++++++[m
 .../Models/ConversionSettings.cs                   |   2 [32m+[m
 .../Validation/OutputFormatRules.cs                |  18 [32m+++[m[31m-[m
 .../Configuration/JsonSettingsService.cs           |  39 [32m+++++++[m[31m-[m
 .../ServiceCollectionExtensions.cs                 |   1 [32m+[m
 .../FileSystem/FileImportService.cs                |   1 [32m+[m
 .../Imaging/FileSignatureFormatDetector.cs         |  85 [32m+++++++++++++++++[m[31m-[m
 .../Imaging/NetVipsImageConversionService.cs       |  93 [32m+++++++++++++++++[m[31m--[m
 .../Imaging/NetVipsImageInspector.cs               |  40 [32m++++++++[m[31m-[m
 .../OutputFormatRulesTests.cs                      |  19 [32m++++[m
 .../FileSignatureFormatDetectorTests.cs            | 100 [32m+++++++++++++++++++++[m
 .../NetVipsImageConversionServiceTests.cs          |  84 [32m+++++++++++++++++[m
 24 files changed, 705 insertions(+), 33 deletions(-)
