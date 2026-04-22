# dotnet2017

一個用於生成 Visual Studio 2017 格式專案的命令列工具，支援創建 .NET Framework 4.8.1 專案。

## 📋 專案簡介

dotnet2017 是一個輕量級的命令列工具，可以快速創建符合 Visual Studio 2017 格式的 .NET Framework 專案和解決方案。這個工具特別適合需要維護舊版 .NET Framework 專案或需要與 Visual Studio 2017 相容的開發場景。

## ✨ 功能特性

- 🚀 快速創建多種類型的專案
- 📦 支援類別庫 (ClassLib)、主控台應用程式 (Console)、Windows Forms 和 WPF 專案
- 🎯 自動生成專案結構和必要的設定檔
- 📝 自動創建 AssemblyInfo.cs
- ⚙️ 為可執行專案自動生成 App.config
- 🔧 支援解決方案檔案創建和專案管理
- 🎨 完全符合 Visual Studio 2017 專案格式
- ⚡ 一鍵建置並執行專案

## 🔧 支援的專案類型

| 專案類型 | 命令關鍵字 | 說明 | 包含 App.config |
|---------|----------|------|----------------|
| 類別庫 | `classlib` | .NET Framework 類別庫專案 | ❌ |
| 主控台應用程式 | `console` | 命令列應用程式 | ✅ |
| Windows Forms | `winform` | Windows 桌面應用程式 (WinForms) | ✅ |
| WPF | `wpf` | Windows Presentation Foundation 應用程式 | ✅ |

## 📦 安裝與使用

### 建置專案

```bash
# 克隆專案
git clone https://github.com/fourfruit/dotnet2017.git
cd dotnet2017

# 使用 Visual Studio 建置專案
# 或使用 MSBuild
msbuild dotnet2017.sln /p:Configuration=Release
```

### 將工具加入到系統路徑

建議將編譯後的執行檔路徑加入到系統環境變數 PATH 中，以便在任何位置使用。

## 📖 使用說明

### 基本語法

```
dotnet2017 <命令> [參數]
```

### 命令列表

#### 1. 創建新專案

```bash
dotnet2017 new <類型> <名稱> [輸出路徑]
```

**參數說明：**
- `<類型>`: 專案類型 (classlib, console, winform, wpf)
- `<名稱>`: 專案名稱
- `[輸出路徑]`: 選擇性，專案輸出路徑（預設為當前目錄）

**範例：**

```bash
# 創建主控台應用程式
dotnet2017 new console MyConsoleApp

# 創建類別庫到指定路徑
dotnet2017 new classlib MyLibrary C:\Projects

# 創建 Windows Forms 應用程式
dotnet2017 new winform MyWinFormApp

# 創建 WPF 應用程式
dotnet2017 new wpf MyWpfApp
```

#### 2. 創建解決方案檔案

```bash
dotnet2017 sln [名稱] [輸出路徑]
```

**參數說明：**
- `[名稱]`: 選擇性，解決方案名稱（若省略則使用當前目錄名稱）
- `[輸出路徑]`: 選擇性，輸出路徑（預設為當前目錄）

**範例：**

```bash
# 使用目錄名稱創建解決方案
dotnet2017 sln

# 指定名稱創建解決方案
dotnet2017 sln MySolution

# 指定名稱和路徑
dotnet2017 sln MySolution C:\Projects
```

#### 3. 將專案加入到解決方案

```bash
dotnet2017 add <解決方案檔案> <專案檔案>
```

**參數說明：**
- `<解決方案檔案>`: .sln 檔案的路徑
- `<專案檔案>`: .csproj 檔案的路徑

**範例：**

```bash
# 將專案加入解決方案
dotnet2017 add MySolution.sln MyApp\MyApp.csproj

# 加入多個專案（需要分別執行）
dotnet2017 add MySolution.sln MyLibrary\MyLibrary.csproj
dotnet2017 add MySolution.sln MyConsoleApp\MyConsoleApp.csproj
```

#### 4. 建置並執行專案

```bash
dotnet2017 run <專案檔案>
```

**參數說明：**
- `<專案檔案>`: .csproj 檔案的路徑

**功能說明：**
- 自動尋找系統中的 MSBuild.exe
- 使用 Debug 配置建置專案
- 建置成功後自動執行生成的 .exe 檔案
- 支援 Visual Studio 2017/2019/2022 和 .NET Framework SDK

**範例：**

```bash
# 建置並執行專案
dotnet2017 run MyApp\MyApp.csproj

# 建置並執行主控台應用程式
dotnet2017 run MyConsoleApp\MyConsoleApp.csproj
```

**注意：**
- 此命令僅適用於可執行專案（Console、WinForm、WPF）
- 類別庫專案會建置但不會執行

#### 5. 顯示說明

```bash
dotnet2017 help
# 或
dotnet2017 -h
dotnet2017 --help
```

## 🎯 完整工作流程範例

### 範例 1: 創建單一主控台應用程式

```bash
# 創建專案目錄
mkdir MyProject
cd MyProject

# 創建解決方案
dotnet2017 sln MyProject

# 創建主控台專案
dotnet2017 new console MyProject

# 將專案加入解決方案
dotnet2017 add MyProject.sln MyProject\MyProject.csproj

# 建置並執行專案
dotnet2017 run MyProject\MyProject.csproj
```

### 範例 2: 創建包含多個專案的解決方案

```bash
# 創建解決方案目錄
mkdir MyApplication
cd MyApplication

# 創建解決方案
dotnet2017 sln MyApplication

# 創建類別庫
dotnet2017 new classlib MyApplication.Core

# 創建主控台應用程式
dotnet2017 new console MyApplication.Console

# 創建 WPF 應用程式
dotnet2017 new wpf MyApplication.WPF

# 將所有專案加入解決方案
dotnet2017 add MyApplication.sln MyApplication.Core\MyApplication.Core.csproj
dotnet2017 add MyApplication.sln MyApplication.Console\MyApplication.Console.csproj
dotnet2017 add MyApplication.sln MyApplication.WPF\MyApplication.WPF.csproj

# 建置並執行主控台應用程式
dotnet2017 run MyApplication.Console\MyApplication.Console.csproj
```

### 範例 3: 快速開發和測試

```bash
# 創建並立即執行主控台應用程式
dotnet2017 new console QuickTest
dotnet2017 run QuickTest\QuickTest.csproj
```

## 📁 生成的專案結構

創建專案後，會生成以下結構：

```
ProjectName/
├── ProjectName.csproj          # 專案檔
├── App.config                  # 應用程式設定檔 (Console/WinForm/WPF)
├── Program.cs                  # 程式進入點 (Console)
└── Properties/
    └── AssemblyInfo.cs         # 組件資訊
```

### App.config 內容

針對 Console、WinForm 和 WPF 專案，會自動生成 App.config：

```xml
<?xml version="1.0" encoding="utf-8" ?>
<configuration>
    <startup>
        <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8.1" />
    </startup>
</configuration>
```

## 🔍 技術細節

- **目標框架**: .NET Framework 4.8.1
- **Visual Studio 版本**: Visual Studio 2017 (ToolsVersion 15.0)
- **專案格式**: 傳統 .csproj 格式（非 SDK-style）
- **組建工具**: MSBuild 15.0

## ⚠️ 注意事項

1. 本工具生成的專案格式為 Visual Studio 2017 的傳統專案格式
2. 目標框架固定為 .NET Framework 4.8.1
3. 生成的專案相容於 Visual Studio 2017 及更新版本
4. App.config 僅為 Console、WinForm 和 WPF 專案生成
5. 專案 GUID 會自動生成，確保每個專案都有唯一識別碼

## 🤝 貢獻

歡迎提交 Issue 和 Pull Request！

## 📄 授權

本專案採用 MIT 授權條款。

## 📞 聯絡方式

- GitHub: [fourfruit/dotnet2017](https://github.com/fourfruit/dotnet2017)

---

**提示**: 如果您需要創建新版 .NET (如 .NET 6/7/8) 的專案，建議使用官方的 `dotnet new` 命令。本工具專注於 .NET Framework 和 Visual Studio 2017 格式專案的創建。
