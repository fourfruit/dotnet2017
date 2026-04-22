using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dotnet2017
{
    internal class Program
    {
        /// <summary>
        /// dotnet 2017 生成的 sln 文件格式，包含了项目类型的 GUID，可以通过修改这些 GUID 来生成不同类型的项目，例如 ClassLib、Console、WinForm、WPF 等等。
        /// </summary>
        /// <param name="args"></param>
        static void Main(string[] args)
        {
            args = new string[] { "run" };
            if (args.Length == 0)
            {
                ShowHelp();
                return;
            }

            string command = args[0].ToLower();

            try
            {
                switch (command)
                {
                    case "new":
                        if (args.Length < 3)
                        {
                            Console.WriteLine("錯誤: 缺少參數");
                            Console.WriteLine("用法: dotnet2017 new <類型> <名稱> [輸出路徑]");
                            return;
                        }
                        CreateNewProject(args[1], args[2], args.Length > 3 ? args[3] : ".");
                        break;

                    case "sln":
                        string solutionName = null;
                        string solutionPath = ".";

                        if (args.Length >= 2)
                        {
                            solutionName = args[1];
                            if (args.Length > 2)
                            {
                                solutionPath = args[2];
                            }
                        }
                        else
                        {
                            solutionName = GetDefaultSolutionName();
                            if (solutionName == null)
                            {
                                Console.WriteLine("錯誤: 無法自動決定解決方案名稱（當前目錄為根目錄）");
                                Console.WriteLine("用法: dotnet2017 sln <名稱> [輸出路徑]");
                                return;
                            }
                            Console.WriteLine($"使用目錄名稱作為解決方案名稱: {solutionName}");
                        }

                        CreateSolutionFile(solutionName, solutionPath);
                        break;

                    case "add":
                        if (args.Length < 3)
                        {
                            Console.WriteLine("錯誤: 缺少參數");
                            Console.WriteLine("用法: dotnet2017 add <解決方案檔案> <專案檔案>");
                            return;
                        }
                        AddProjectToSolution(args[1], args[2]);
                        break;

                    case "help":
                    case "-h":
                    case "--help":
                        ShowHelp();
                        break;
                    case "run":
                        if (args.Length < 2)
                            MSBuildAndRun();
                        else
                            MSBuildAndRun(args[1]);
                        break;
                    default:
                        Console.WriteLine($"未知命令: {command}");
                        ShowHelp();
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"錯誤: {ex.Message}");
            }
        }

        private static void MSBuildAndRun(string projectPath="")
        {
            if (!File.Exists(projectPath))
            {
                // 如果指定的專案檔案不存在，嘗試在當前目錄尋找 .csproj 檔案
                string file = FindProjectFile();
                if (string.IsNullOrEmpty(file))
                {
                    Console.WriteLine($"錯誤: 找不到專案檔案: {projectPath}");
                    return;
                }
                // 使用找到的專案檔案
                projectPath = file;
            }

            string projectDirectory = Path.GetDirectoryName(Path.GetFullPath(projectPath));
            string projectFileName = Path.GetFileName(projectPath);

            // 尋找 MSBuild
            string msbuildPath = FindMSBuild();
            if (string.IsNullOrEmpty(msbuildPath))
            {
                Console.WriteLine("錯誤: 找不到 MSBuild.exe");
                Console.WriteLine("請確保已安裝 Visual Studio 或 .NET Framework SDK");
                return;
            }

            Console.WriteLine($"使用 MSBuild: {msbuildPath}");
            Console.WriteLine($"建置專案: {projectFileName}");
            Console.WriteLine();

            // 執行 MSBuild
            ProcessStartInfo buildInfo = new ProcessStartInfo
            {
                FileName = msbuildPath,
                Arguments = $"\"{projectPath}\" /p:Configuration=Debug /v:m",
                WorkingDirectory = projectDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process buildProcess = Process.Start(buildInfo))
            {
                string output = buildProcess.StandardOutput.ReadToEnd();
                string error = buildProcess.StandardError.ReadToEnd();
                buildProcess.WaitForExit();

                Console.WriteLine(output);

                if (buildProcess.ExitCode != 0)
                {
                    Console.WriteLine("建置失敗！");
                    if (!string.IsNullOrEmpty(error))
                    {
                        Console.WriteLine(error);
                    }
                    return;
                }
            }

            Console.WriteLine("建置成功！");
            Console.WriteLine();

            // 找到輸出的執行檔
            string outputPath = Path.Combine(projectDirectory, "bin", "Debug");
            string projectName = Path.GetFileNameWithoutExtension(projectPath);
            string exePath = Path.Combine(outputPath, $"{projectName}.exe");

            if (!File.Exists(exePath))
            {
                Console.WriteLine($"警告: 找不到執行檔: {exePath}");
                Console.WriteLine("這可能是一個類別庫專案，無法直接執行。");
                return;
            }

            // 執行程式
            Console.WriteLine($"執行: {exePath}");
            Console.WriteLine("================================");
            Console.WriteLine();

            ProcessStartInfo runInfo = new ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = outputPath,
                UseShellExecute = false
            };

            using (Process runProcess = Process.Start(runInfo))
            {
                runProcess.WaitForExit();
            }

            Console.WriteLine();
            Console.WriteLine("================================");
            Console.WriteLine("程式執行完畢");
        }

        private static string FindProjectFile()
        {
            string currentDirectory = Directory.GetCurrentDirectory();
            var csprojFiles = Directory.GetFiles(currentDirectory, "*.csproj",SearchOption.AllDirectories);
            if (csprojFiles.Length == 0)
            {
                Console.WriteLine("錯誤: 在當前目錄找不到任何 .csproj 檔案");
                return null;
            }
            else if (csprojFiles.Length > 1)
            {
                Console.WriteLine("警告: 在當前目錄找到多個 .csproj 檔案，將使用第一個找到的檔案");
            }
            return csprojFiles[0];
        }

        private static string FindMSBuild()
        {
            // 嘗試尋找不同版本的 MSBuild
            var possiblePaths = new List<string>
            {
                // Visual Studio 2022
                @"C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
                @"C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
                @"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",

                // Visual Studio 2019
                @"C:\Program Files (x86)\Microsoft Visual Studio\2019\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
                @"C:\Program Files (x86)\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe",
                @"C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe",

                // Visual Studio 2017
                @"C:\Program Files (x86)\Microsoft Visual Studio\2017\Enterprise\MSBuild\15.0\Bin\MSBuild.exe",
                @"C:\Program Files (x86)\Microsoft Visual Studio\2017\Professional\MSBuild\15.0\Bin\MSBuild.exe",
                @"C:\Program Files (x86)\Microsoft Visual Studio\2017\Community\MSBuild\15.0\Bin\MSBuild.exe",

                // .NET Framework
                @"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe",
                @"C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe",
                @"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
            };

            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            // 嘗試從環境變數尋找
            string pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathEnv))
            {
                foreach (string dir in pathEnv.Split(';'))
                {
                    string msbuildPath = Path.Combine(dir, "MSBuild.exe");
                    if (File.Exists(msbuildPath))
                    {
                        return msbuildPath;
                    }
                }
            }

            return null;
        }

        static string GetDefaultSolutionName()
        {
            string currentDirectory = Directory.GetCurrentDirectory();

            if (IsRootDirectory(currentDirectory))
            {
                return null;
            }

            return new DirectoryInfo(currentDirectory).Name;
        }

        static bool IsRootDirectory(string path)
        {
            string root = Path.GetPathRoot(path);

            if (string.IsNullOrEmpty(root))
            {
                return false;
            }

            string normalizedPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return string.Equals(normalizedPath, normalizedRoot, StringComparison.OrdinalIgnoreCase);
        }

        static void ShowHelp()
        {
            Console.WriteLine("=== dotnet2017 CLI - Visual Studio 2017 專案產生器 ===");
            Console.WriteLine();
            Console.WriteLine("用法:");
            Console.WriteLine("  dotnet2017 new <類型> <名稱> [輸出路徑]");
            Console.WriteLine("  dotnet2017 sln [名稱] [輸出路徑]");
            Console.WriteLine("  dotnet2017 add <解決方案檔案> <專案檔案>");
            Console.WriteLine();
            Console.WriteLine("命令:");
            Console.WriteLine("  new       建立新專案");
            Console.WriteLine("  sln       建立新解決方案檔案（不指定名稱時使用目錄名稱）");
            Console.WriteLine("  add       將專案添加到解決方案");
            Console.WriteLine("  help      顯示此說明");
            Console.WriteLine();
            Console.WriteLine("專案類型:");
            Console.WriteLine("  classlib  類別庫專案");
            Console.WriteLine("  console   主控台應用程式");
            Console.WriteLine("  winform   Windows Forms 應用程式");
            Console.WriteLine("  wpf       WPF 應用程式");
            Console.WriteLine();
            Console.WriteLine("範例:");
            Console.WriteLine("  dotnet2017 new console MyApp");
            Console.WriteLine("  dotnet2017 new classlib MyLibrary C:\\Projects");
            Console.WriteLine("  dotnet2017 sln MySolution");
            Console.WriteLine("  dotnet2017 sln              # 使用當前目錄名稱");
            Console.WriteLine("  dotnet2017 add MySolution.sln MyApp\\MyApp.csproj");
            Console.WriteLine("  dotnet2017 run MyApp\\MyApp.csproj");
        }

        static void CreateNewProject(string type, string projectName, string outputPath)
        {
            ProjectType projectType;
            switch (type.ToLower())
            {
                case "classlib":
                    projectType = ProjectType.ClassLib;
                    break;
                case "console":
                    projectType = ProjectType.Console;
                    break;
                case "winform":
                    projectType = ProjectType.WinForm;
                    break;
                case "wpf":
                    projectType = ProjectType.WPF;
                    break;
                default:
                    Console.WriteLine($"不支援的專案類型: {type}");
                    Console.WriteLine("支援的類型: classlib, console, winform, wpf");
                    return;
            }

            string projectPath = Path.Combine(outputPath, projectName);
            if (!Directory.Exists(projectPath))
            {
                Directory.CreateDirectory(projectPath);
            }

            string csprojPath = Path.Combine(projectPath, $"{projectName}.csproj");
            string csprojContent = CreateCsprojContent(projectName, projectType);
            File.WriteAllText(csprojPath, csprojContent);

            string propertiesPath = Path.Combine(projectPath, "Properties");
            if (!Directory.Exists(propertiesPath))
            {
                Directory.CreateDirectory(propertiesPath);
            }

            string assemblyInfoPath = Path.Combine(propertiesPath, "AssemblyInfo.cs");
            string assemblyInfoContent = CreateAssemblyInfo(projectName);
            File.WriteAllText(assemblyInfoPath, assemblyInfoContent);

            string programPath = Path.Combine(projectPath, "Program.cs");
            if (projectType == ProjectType.Console)
            {
                string programContent = CreateProgramCs(projectName);
                File.WriteAllText(programPath, programContent);
            }

            Console.WriteLine($"成功建立專案: {projectName}");
            Console.WriteLine($"專案路徑: {Path.GetFullPath(projectPath)}");
        }

        static void CreateSolutionFile(string solutionName, string outputPath)
        {
            if (!Directory.Exists(outputPath))
            {
                Directory.CreateDirectory(outputPath);
            }

            string slnPath = Path.Combine(outputPath, $"{solutionName}.sln");
            var program = new Program();
            string slnContent = program.CreateSln();
            slnContent = slnContent.Replace("{PROJECT}", "");

            File.WriteAllText(slnPath, slnContent);

            Console.WriteLine($"成功建立解決方案: {solutionName}.sln");
            Console.WriteLine($"檔案路徑: {Path.GetFullPath(slnPath)}");
        }

        static void AddProjectToSolution(string solutionPath, string projectPath)
        {
            if (!File.Exists(solutionPath))
            {
                Console.WriteLine($"錯誤: 找不到解決方案檔案: {solutionPath}");
                return;
            }

            if (!File.Exists(projectPath))
            {
                Console.WriteLine($"錯誤: 找不到專案檔案: {projectPath}");
                return;
            }

            string slnContent = File.ReadAllText(solutionPath);

            string projectName = Path.GetFileNameWithoutExtension(projectPath);
            string projectGuid = ExtractOrGenerateProjectGuid(projectPath);
            string relativePath = GetRelativePath(Path.GetDirectoryName(solutionPath), projectPath);

            string projectEntry = $"Project(\"{{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}}\") = \"{projectName}\", \"{relativePath}\", \"{{{projectGuid}}}\"\nEndProject";

            if (slnContent.Contains(relativePath))
            {
                Console.WriteLine($"專案已存在於解決方案中: {projectName}");
                return;
            }

            int globalIndex = slnContent.IndexOf("Global");
            if (globalIndex == -1)
            {
                Console.WriteLine("錯誤: 解決方案檔案格式不正確");
                return;
            }

            slnContent = slnContent.Insert(globalIndex, projectEntry + "\n");

            int configIndex = slnContent.IndexOf("GlobalSection(ProjectConfigurationPlatforms) = postSolution");
            if (configIndex != -1)
            {
                int endSectionIndex = slnContent.IndexOf("EndGlobalSection", configIndex);
                if (endSectionIndex != -1)
                {
                    StringBuilder configEntries = new StringBuilder();
                    configEntries.AppendLine($"\t\t{{{projectGuid}}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU");
                    configEntries.AppendLine($"\t\t{{{projectGuid}}}.Debug|Any CPU.Build.0 = Debug|Any CPU");
                    configEntries.AppendLine($"\t\t{{{projectGuid}}}.Release|Any CPU.ActiveCfg = Release|Any CPU");
                    configEntries.Append($"\t\t{{{projectGuid}}}.Release|Any CPU.Build.0 = Release|Any CPU");

                    slnContent = slnContent.Insert(endSectionIndex, configEntries.ToString() + "\n\t");
                }
            }

            File.WriteAllText(solutionPath, slnContent);

            Console.WriteLine($"成功將專案添加到解決方案: {projectName}");
            Console.WriteLine($"專案 GUID: {{{projectGuid}}}");
        }

        static string ExtractOrGenerateProjectGuid(string projectPath)
        {
            try
            {
                string projectContent = File.ReadAllText(projectPath);
                int guidStart = projectContent.IndexOf("<ProjectGuid>");
                if (guidStart != -1)
                {
                    guidStart += "<ProjectGuid>".Length;
                    int guidEnd = projectContent.IndexOf("</ProjectGuid>", guidStart);
                    if (guidEnd != -1)
                    {
                        string guid = projectContent.Substring(guidStart, guidEnd - guidStart);
                        guid = guid.Trim('{', '}');
                        return guid.ToUpper();
                    }
                }
            }
            catch
            {
            }

            return Guid.NewGuid().ToString().ToUpper();
        }

        static string GetRelativePath(string fromPath, string toPath)
        {
            if (string.IsNullOrEmpty(fromPath))
            {
                fromPath = Directory.GetCurrentDirectory();
            }

            fromPath = Path.GetFullPath(fromPath);
            toPath = Path.GetFullPath(toPath);

            Uri fromUri = new Uri(fromPath + Path.DirectorySeparatorChar);
            Uri toUri = new Uri(toPath);

            Uri relativeUri = fromUri.MakeRelativeUri(toUri);
            string relativePath = Uri.UnescapeDataString(relativeUri.ToString());

            return relativePath.Replace('/', '\\');
        }

        static string CreateCsprojContent(string projectName, ProjectType projectType)
        {
            string outputType;
            switch (projectType)
            {
                case ProjectType.ClassLib:
                    outputType = "Library";
                    break;
                case ProjectType.Console:
                    outputType = "Exe";
                    break;
                case ProjectType.WinForm:
                    outputType = "WinExe";
                    break;
                case ProjectType.WPF:
                    outputType = "WinExe";
                    break;
                default:
                    outputType = "Library";
                    break;
            }

            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine("<Project ToolsVersion=\"15.0\" xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\">");
            sb.AppendLine("  <Import Project=\"$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props\" Condition=\"Exists('$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props')\" />");
            sb.AppendLine("  <PropertyGroup>");
            sb.AppendLine("    <Configuration Condition=\" '$(Configuration)' == '' \">Debug</Configuration>");
            sb.AppendLine("    <Platform Condition=\" '$(Platform)' == '' \">AnyCPU</Platform>");
            sb.AppendLine($"    <ProjectGuid>{{{Guid.NewGuid()}}}</ProjectGuid>");
            sb.AppendLine($"    <OutputType>{outputType}</OutputType>");
            sb.AppendLine($"    <RootNamespace>{projectName}</RootNamespace>");
            sb.AppendLine($"    <AssemblyName>{projectName}</AssemblyName>");
            sb.AppendLine("    <TargetFrameworkVersion>v4.8.1</TargetFrameworkVersion>");
            sb.AppendLine("    <FileAlignment>512</FileAlignment>");
            sb.AppendLine("  </PropertyGroup>");
            sb.AppendLine("  <PropertyGroup Condition=\" '$(Configuration)|$(Platform)' == 'Debug|AnyCPU' \">");
            sb.AppendLine("    <PlatformTarget>AnyCPU</PlatformTarget>");
            sb.AppendLine("    <DebugSymbols>true</DebugSymbols>");
            sb.AppendLine("    <DebugType>full</DebugType>");
            sb.AppendLine("    <Optimize>false</Optimize>");
            sb.AppendLine("    <OutputPath>bin\\Debug\\</OutputPath>");
            sb.AppendLine("    <DefineConstants>DEBUG;TRACE</DefineConstants>");
            sb.AppendLine("    <ErrorReport>prompt</ErrorReport>");
            sb.AppendLine("    <WarningLevel>4</WarningLevel>");
            sb.AppendLine("  </PropertyGroup>");
            sb.AppendLine("  <PropertyGroup Condition=\" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' \">");
            sb.AppendLine("    <PlatformTarget>AnyCPU</PlatformTarget>");
            sb.AppendLine("    <DebugType>pdbonly</DebugType>");
            sb.AppendLine("    <Optimize>true</Optimize>");
            sb.AppendLine("    <OutputPath>bin\\Release\\</OutputPath>");
            sb.AppendLine("    <DefineConstants>TRACE</DefineConstants>");
            sb.AppendLine("    <ErrorReport>prompt</ErrorReport>");
            sb.AppendLine("    <WarningLevel>4</WarningLevel>");
            sb.AppendLine("  </PropertyGroup>");
            sb.AppendLine("  <ItemGroup>");
            sb.AppendLine("    <Reference Include=\"System\" />");
            sb.AppendLine("    <Reference Include=\"System.Core\" />");
            sb.AppendLine("    <Reference Include=\"System.Xml.Linq\" />");
            sb.AppendLine("    <Reference Include=\"System.Data.DataSetExtensions\" />");
            sb.AppendLine("    <Reference Include=\"Microsoft.CSharp\" />");
            sb.AppendLine("    <Reference Include=\"System.Data\" />");
            sb.AppendLine("    <Reference Include=\"System.Net.Http\" />");
            sb.AppendLine("    <Reference Include=\"System.Xml\" />");
            sb.AppendLine("  </ItemGroup>");
            sb.AppendLine("  <ItemGroup>");
            if (projectType == ProjectType.Console)
            {
                sb.AppendLine("    <Compile Include=\"Program.cs\" />");
            }
            sb.AppendLine("    <Compile Include=\"Properties\\AssemblyInfo.cs\" />");
            sb.AppendLine("  </ItemGroup>");
            sb.AppendLine("  <Import Project=\"$(MSBuildToolsPath)\\Microsoft.CSharp.targets\" />");
            sb.AppendLine("</Project>");

            return sb.ToString();
        }

        static string CreateProgramCs(string namespaceName)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using System;");
            sb.AppendLine();
            sb.AppendLine($"namespace {namespaceName}");
            sb.AppendLine("{");
            sb.AppendLine("    class Program");
            sb.AppendLine("    {");
            sb.AppendLine("        static void Main(string[] args)");
            sb.AppendLine("        {");
            sb.AppendLine("            Console.WriteLine(\"Hello World!\");");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        static string CreateAppConfig()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\" ?>");
            sb.AppendLine("<configuration>");
            sb.AppendLine("    <startup>");
            sb.AppendLine("        <supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8.1\" />");
            sb.AppendLine("    </startup>");
            sb.AppendLine("</configuration>");

            return sb.ToString();
        }

        static string CreateAssemblyInfo(string projectName)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using System.Reflection;");
            sb.AppendLine("using System.Runtime.CompilerServices;");
            sb.AppendLine("using System.Runtime.InteropServices;");
            sb.AppendLine();
            sb.AppendLine("// 組件的一般資訊是由下列的屬性集控制。");
            sb.AppendLine("// 變更這些屬性的值即可修改組件的相關");
            sb.AppendLine("// 資訊。");
            sb.AppendLine($"[assembly: AssemblyTitle(\"{projectName}\")]");
            sb.AppendLine("[assembly: AssemblyDescription(\"\")]");
            sb.AppendLine("[assembly: AssemblyConfiguration(\"\")]");
            sb.AppendLine("[assembly: AssemblyCompany(\"\")]");
            sb.AppendLine($"[assembly: AssemblyProduct(\"{projectName}\")]");
            sb.AppendLine("[assembly: AssemblyCopyright(\"Copyright ©  " + DateTime.Now.Year + "\")]");
            sb.AppendLine("[assembly: AssemblyTrademark(\"\")]");
            sb.AppendLine("[assembly: AssemblyCulture(\"\")]");
            sb.AppendLine();
            sb.AppendLine("// 將 ComVisible 設為 false 可使此組件中的類型");
            sb.AppendLine("// 對 COM 元件而言為不可見。若必須從 COM 存取此組件中的類型，");
            sb.AppendLine("// 的類型，請在該類型上將 ComVisible 屬性設定為 true。");
            sb.AppendLine("[assembly: ComVisible(false)]");
            sb.AppendLine();
            sb.AppendLine("// 下列 GUID 為專案公開 (Expose) 至 COM 時所要使用的 typelib ID");
            sb.AppendLine($"[assembly: Guid(\"{Guid.NewGuid().ToString().ToLower()}\")]");
            sb.AppendLine();
            sb.AppendLine("// 組件的版本資訊由下列四個值所組成:");
            sb.AppendLine("//");
            sb.AppendLine("//      主要版本");
            sb.AppendLine("//      次要版本");
            sb.AppendLine("//      組建編號");
            sb.AppendLine("//      修訂");
            sb.AppendLine("//");
            sb.AppendLine("// 您可以指定所有的值，或將組建編號或修訂編號設為預設值");
            sb.AppendLine("// 指定為預設值:");
            sb.AppendLine("// [assembly: AssemblyVersion(\"1.0.*\")]");
            sb.AppendLine("[assembly: AssemblyVersion(\"1.0.0.0\")]");
            sb.AppendLine("[assembly: AssemblyFileVersion(\"1.0.0.0\")]");

            return sb.ToString();
        }

        public string CreateSln()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Microsoft Visual Studio Solution File, Format Version 12.00");
            sb.AppendLine("# Visual Studio 15");
            sb.AppendLine("VisualStudioVersion = 15.0.36617.4");
            sb.AppendLine("MinimumVisualStudioVersion = 10.0.40219.1");
            sb.AppendLine("{PROJECT}");
            sb.AppendLine("Global");
            sb.AppendLine("	GlobalSection(SolutionConfigurationPlatforms) = preSolution");
            sb.AppendLine("		Debug|Any CPU = Debug|Any CPU");
            sb.AppendLine("		Release|Any CPU = Release|Any CPU");
            sb.AppendLine("	EndGlobalSection");
            sb.AppendLine("	GlobalSection(ProjectConfigurationPlatforms) = postSolution");
            sb.AppendLine("	EndGlobalSection");
            sb.AppendLine("	GlobalSection(SolutionProperties) = preSolution");
            sb.AppendLine("		HideSolutionNode = FALSE");
            sb.AppendLine("	EndGlobalSection");
            sb.AppendLine("	GlobalSection(ExtensibilityGlobals) = postSolution");
            sb.AppendLine($"		SolutionGuid = {{{Guid.NewGuid()}}}");
            sb.AppendLine("	EndGlobalSection");
            sb.AppendLine("EndGlobal");
            return sb.ToString();
        }


        public string CreateProject(string projectName, ProjectType projectType)
        {
            string projectGuid = Guid.NewGuid().ToString().ToUpper();
            string text;

            switch (projectType)
            {
                case ProjectType.ClassLib:
                case ProjectType.Console:
                case ProjectType.WinForm:
                case ProjectType.WPF:
                    text = "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = " +
                           $"\"{projectName}\", \"{projectName}\\{projectName}.csproj\", \"{{{projectGuid}}}\"\nEndProject";
                    break;
                default:
                    text = string.Empty;
                    break;
            }

            return text;
        }

        public enum ProjectType
        {
            ClassLib,
            Console,
            WinForm,
            WPF
        }
    }
}
