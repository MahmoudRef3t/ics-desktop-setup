# ICS Desktop Setup

برنامج صغير لتسطيب تطبيقات VB6 على أجهزة العملاء. بتختار مجلد البرنامج الجاهز ومكان التسطيب، والبرنامج يتولى الباقي.

## البرنامج هيعمل إيه

1. تختار المجلد اللي فيه البرنامج المبني (الـ EXE وملفات الـ OCX والـ DLL).
2. تختار مكان التسطيب على الجهاز.
3. ينسخ ملفات البرنامج للمكان المختار.
4. يسجّل مكونات الـ OCX والـ DLL اللي البرنامج محتاجها بـ `regsvr32`.
5. يفحص متطلبات التشغيل ويسطّب الناقص منها بصامت:
   - VB6 Runtime
   - ADO / MDAC
   - Office 2010 Shared Features و Office Tools (بملف `Office\install.xml`)
   - Crystal Reports Runtime
6. يعمل شورت كت على الديسكتوب وفي Start Menu.
7. يعرض شريط تقدم ولوج يوضح كل خطوة: نجحت ولا فشلت، والسبب لو فشلت.

## ليه Office في المتطلبات

قوائم البرامج القديمة اللي اتعملت بـ CommandBars بتاعة Office بتتقلب اتجاهها (RTL) على الأجهزة اللي مش مسطّب عليها Office، لأن الملف اللي بيرسمها (`MSO.dll`) بييجي مع Office ومفيش نسخة مستقلة منه.

الحل المجرّب: تسطيب **Office Shared Features** و **Office Tools**، وده اللي بيعمله `Office\install.xml` بصامت من غير أي شاشة، ومن غير ما يسطّب Word أو Excel.

## حالة المشروع

- الهيكل الأساسي جاهز: المشروع بيفتح في Visual Studio، وفيه شاشة واحدة عنوانها **ICS Desktop Setup** وجسمها فاضي.
- الواجهة الحقيقية لسه، بعد اختيار واحد من ثلاثة تصاميم.
- منطق التسطيب (النسخ والتسجيل وفحص المتطلبات) لسه ما اتعملش.

## محتويات المشروع

| الملف | الغرض |
| --- | --- |
| `IcsDesktopSetup.sln` | ملف الحل اللي بيفتح في Visual Studio |
| `IcsDesktopSetup.csproj` | مشروع WinForms على .NET 8 (`net8.0-windows`) |
| `Program.cs` | نقطة البداية |
| `MainForm.cs` | الشاشة الرئيسية |
| `MainForm.Designer.cs` | تصميم الشاشة الرئيسية |
| `Office/install.xml` | إعدادات تسطيب Office الصامت (Shared Features + Tools) |
| `.gitignore` | استثناءات مخرجات البناء و Visual Studio |

## البناء والتشغيل

- المتطلبات: Windows، و Visual Studio 2022 (بـ workload تطبيقات سطح المكتب .NET) أو .NET 8 SDK.
- من Visual Studio: افتح `IcsDesktopSetup.sln` واضغط F5.
- من سطر الأوامر:

```
dotnet build IcsDesktopSetup.sln
dotnet run --project IcsDesktopSetup.csproj
```

البناء framework-dependent، يعني الجهاز اللي بيشغّل البرنامج محتاج **.NET 8 Desktop Runtime**.
