using PortableCreator.IconEdit;
using PortableCreator.Properties;
using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text;
using System.Windows.Forms;

namespace PortableCreator
{
    public partial class Form1 : Form
    {
        private const string LanguageRussian = "RU";
        private const string LanguageEnglish = "EN";
        
        private readonly string _appPath = AppDomain.CurrentDomain.BaseDirectory;
        private readonly string _userPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        private readonly string _desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        
        private string _language = LanguageRussian;
        private string _exePathDone = string.Empty;
        private string _sourceCode = string.Empty;
        private string _fullIconsPath = string.Empty;

        public Form1()
        {
            InitializeComponent();
        }

        private void CreateBtn_Click(object? sender, EventArgs e)
        {
            _sourceCode = GetSourceCodeFromFile();
            
            if (projectName.Text.Length < 1 || exePath.Text.Length < 3)
            {
                MessageBox.Show(
                    _language == LanguageRussian 
                        ? "Имя проекта или Путь к основному *.exe файлу приложения не могут быть пустыми." 
                        : "Project name or path to main *.exe file cannot be empty.", 
                    _language == LanguageRussian ? "Внимание!" : "Warning!", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Warning);
                return;
            }

            var projectNameValue = string.IsNullOrWhiteSpace(projectName.Text) ? "Generated" : projectName.Text;
            _sourceCode = _sourceCode.Replace("Text = \"Form1\";", $"Text = \"{projectNameValue}\";");
            _sourceCode = _sourceCode.Replace("\"PortableCreator\"", $"\"{projectNameValue}\"");
            
            CheckData();
        }

        private string GetSourceCodeFromFile()
        {
            var inputPath = Path.Combine(_appPath, "Input.cs");
            return File.Exists(inputPath) 
                ? File.ReadAllText(inputPath) 
                : txtSource.Text;
        }

        private void CheckData()
        {
            var exePathText = exePath.Text.Replace("\"", "");
            
            if (exePath.Text.Contains("\\Program Files\\"))
            {
                _exePathDone = exePathText.Replace(Path.Combine(_appPath, "Data\\Program Files"), "C:\\Program Files");
                ProcessExePath(_exePathDone);
                _sourceCode = _sourceCode.Replace(
                    "System.AppDomain.CurrentDomain.BaseDirectory + @\"\\EXEPATH\"", 
                    $"@\"{_exePathDone}\"");
            }
            else if (exePath.Text.Contains("\\Program Files (x86)\\"))
            {
                _exePathDone = exePathText.Replace(Path.Combine(_appPath, "Data\\Program Files (x86)"), "C:\\Program Files (x86)");
                ProcessExePath(_exePathDone);
                _sourceCode = _sourceCode.Replace(
                    "System.AppDomain.CurrentDomain.BaseDirectory + @\"\\EXEPATH\"", 
                    $"@\"{_exePathDone}\"");
            }
            else
            {
                _exePathDone = exePathText.Replace(_appPath, "");
                ProcessExePath(_exePathDone);
                _sourceCode = _sourceCode.Replace("EXEPATH", _exePathDone);
                
                if (File.Exists(_exePathDone))
                {
                    var versionInfo = FileVersionInfo.GetVersionInfo(_exePathDone);
                    if (!string.IsNullOrEmpty(versionInfo.FileVersion))
                    {
                        _sourceCode = _sourceCode.Replace("\"2.4.0.0\"", $"\"{versionInfo.FileVersion}\"");
                    }
                }
            }

            if (clearLogs.Checked)
            {
                _sourceCode = _sourceCode.Replace("public static bool clearLogs = false;", "public static bool clearLogs = true;");
                _sourceCode = _sourceCode.Replace("public bool clearLogs = false;", "public bool clearLogs = true;");
            }

            if (blockConnection.Checked)
            {
                _sourceCode = _sourceCode.Replace("private bool _networkBlocked = false;", "private bool _networkBlocked = true;");
                _sourceCode = _sourceCode.Replace("public static bool networkBlocked = false;", "public static bool networkBlocked = true;");
                _sourceCode = _sourceCode.Replace("public bool networkBlocked = false;", "public bool networkBlocked = true;");
            }

            if (customArgs.Text.Length > 1)
            {
                var escapedArgs = customArgs.Text.Replace("\"", "\\\"");
                _sourceCode = _sourceCode.Replace(
                    ", Variables.GetInstance.ar);", 
                    $", \"{escapedArgs} \" + Variables.GetInstance.ar);");
            }

            Generate();
        }

        private void ProcessExePath(string exePath)
        {
            if (!exePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                exePath += ".exe";
            }

            if (!File.Exists(exePath) && !File.Exists(this.exePath.Text.Replace("\"", "")))
            {
                MessageBox.Show(
                    _language == LanguageRussian 
                        ? $"Этот .exe файл отсутствует по указанному пути:\r\n\"{exePath}\"" 
                        : $".exe file not found at specified path:\r\n\"{exePath}\"", 
                    _language == LanguageRussian ? "Внимание!" : "Warning!", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Warning);
                throw new InvalidOperationException("EXE file not found");
            }
        }

        private static bool IsDirectoryEmpty(string path) => !Directory.EnumerateFileSystemEntries(path).Any();

        private void Generate()
        {
            var customIconPath = Path.Combine(_appPath, "customicon.ico");
            var iconPath = Path.Combine(_appPath, "icon.ico");
            var hasCustomIcon = File.Exists(customIconPath);

            if (!hasCustomIcon)
            {
                using (var fileStream = new FileStream(iconPath, FileMode.Create))
                {
                    try
                    {
                        var sourceExePath = File.Exists(_exePathDone) ? _exePathDone : exePath.Text.Replace("\"", "");
                        var iconExtractor = new IconExtractor(sourceExePath);
                        iconExtractor.GetIcon(0).Save(fileStream);
                    }
                    catch
                    {
                        // Ignore icon extraction errors
                    }
                }
            }
            else
            {
                File.Move(customIconPath, iconPath, overwrite: true);
            }

            txtStatus.Clear();
            
            using (var resWriter = new ResXResourceWriter("StringResource.resx"))
            {
                resWriter.AddResource("executablePath\u200e", _exePathDone);
                resWriter.AddResource("executableArgs\u200e", customArgs.Text);
            }

            var projectNameValue = string.IsNullOrWhiteSpace(projectName.Text) ? "Generated" : projectName.Text;
            var outputPath = Path.Combine(_appPath, $"{projectNameValue}.exe");
            
            var referencedAssemblies = new[] 
            { 
                "System.dll", 
                "System.Drawing.dll", 
                "System.Windows.Forms.dll" 
            };

            var provider = CodeDomProvider.CreateProvider("CSharp");
            var parameters = new CompilerParameters(referencedAssemblies, string.Empty)
            {
                OutputAssembly = outputPath,
                GenerateExecutable = true,
                GenerateInMemory = true,
                WarningLevel = 3,
                TreatWarningsAsErrors = true
            };

            parameters.ReferencedAssemblies.AddRange(new[]
            {
                "System.Linq.dll",
                "System.Core.dll",
                "Microsoft.CSharp.dll",
                "System.Runtime.InteropServices.dll",
                "System.IO.Compression.dll",
                "System.IO.Compression.FileSystem.dll"
            });

            var automationDllPath = Path.Combine(_appPath, "System.Management.Automation.dll");
            File.WriteAllBytes(automationDllPath, Resources.System_Management_Automation);
            parameters.ReferencedAssemblies.Add("System.Management.Automation.dll");
            parameters.EmbeddedResources.Add("StringResource.resx");

            if (File.Exists(iconPath))
            {
                var iconFileInfo = new FileInfo(iconPath);
                if (iconFileInfo.Length == 0)
                {
                    parameters.CompilerOptions = "/optimize /target:winexe";
                    File.Delete(iconPath);
                }
                else
                {
                    parameters.CompilerOptions = $"/optimize /target:winexe /win32icon:\"{iconPath}\"";
                }
            }

            string? errorText = null;
            try
            {
                var results = provider.CompileAssemblyFromSource(parameters, _sourceCode);
                
                if (results.Errors.Count > 0)
                {
                    var errorBuilder = new StringBuilder();
                    foreach (CompilerError error in results.Errors)
                    {
                        errorBuilder.AppendLine(
                            $"Line number {error.Line}, Error Number: {error.ErrorNumber}, '{error.ErrorText}';\r\n");
                    }
                    errorText = errorBuilder.ToString();
                }
            }
            catch (Exception ex)
            {
                errorText = ex.Message;
            }

            if (errorText == null)
            {
                txtStatus.Text = $"\n\r{outputPath} Compiled !";
                
                if (File.Exists(iconPath))
                    File.Delete(iconPath);
                if (File.Exists(Path.Combine(_appPath, "log.txt")))
                    File.Delete(Path.Combine(_appPath, "log.txt"));
                if (File.Exists(automationDllPath))
                    File.Delete(automationDllPath);
                if (File.Exists("StringResource.resx"))
                    File.Delete("StringResource.resx");

                MessageBox.Show(
                    _language == LanguageRussian ? "Лаунчер успешно создан!" : "Launcher created successfully!", 
                    _language == LanguageRussian ? "Готово!" : "Done!", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Information);
            }
            else
            {
                txtStatus.Text = $"Error occurred during compilation : \r\n{errorText}";
                
                if (File.Exists(iconPath))
                    File.Delete(iconPath);

                MessageBox.Show(txtStatus.Text, 
                    _language == LanguageRussian ? "Ошибка" : "Error", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Error);
            }
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            InitializeDragDrop();
            CreateIconsDirectory();

            var directoriesToCreate = new List<string>
            {
                Path.Combine(_appPath, "App"),
                Path.Combine(_appPath, "Data\\AppData\\Local"),
                Path.Combine(_appPath, "Data\\AppData\\LocalLow"),
                Path.Combine(_appPath, "Data\\AppData\\Roaming"),
                Path.Combine(_appPath, "Data\\ProgramData"),
                Path.Combine(_appPath, "Data\\Program Files"),
                Path.Combine(_appPath, "Data\\Program Files (x86)"),
                Path.Combine(_appPath, "Data\\Program Files (x86)\\Common Files"),
                Path.Combine(_appPath, "Data\\Program Files\\Common Files"),
                Path.Combine(_appPath, "Data\\Пользователи\\Видео"),
                Path.Combine(_appPath, "Data\\Пользователи\\Документы"),
                Path.Combine(_appPath, "Data\\Пользователи\\Общие\\\\Документы"),
                Path.Combine(_appPath, "Data\\Пользователи\\Загрузки"),
                Path.Combine(_appPath, "Data\\Пользователи\\Изображения"),
                Path.Combine(_appPath, "Data\\Пользователи\\Музыка"),
                Path.Combine(_appPath, "Data\\Пользователи\\Рабочий стол"),
                Path.Combine(_appPath, "Data\\Реестр"),
                Path.Combine(_appPath, "Data\\Драйвер")
            };

            Parallel.ForEach(directoriesToCreate, directory =>
            {
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
            });

            var filesToCreate = new List<string>
            {
                Path.Combine(_appPath, "Data\\Закрыть.txt"),
                Path.Combine(_appPath, "Data\\Реестр\\Удалить.txt"),
                Path.Combine(_appPath, "Data\\Проводник.txt"),
                Path.Combine(_appPath, "Data\\Кастом.txt"),
                Path.Combine(_appPath, "Data\\Службы.txt")
            };

            Parallel.ForEach(filesToCreate, filePath =>
            {
                if (!File.Exists(filePath))
                {
                    WriteToFile(filePath, string.Empty, append: false);
                }
            });
        }

        private static void WriteToFile(string path, string data, bool append)
        {
            var encoding = Encoding.UTF8;
            if (append)
            {
                File.AppendAllText(path, data + Environment.NewLine, encoding);
            }
            else
            {
                File.WriteAllText(path, data, encoding);
            }
        }

        private void DrvsExport_Click(object? sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog
            {
                Description = _language == LanguageRussian 
                    ? "Выберите папку, которую необходимо использовать, или создайте новую:" 
                    : "Select folder to use or create a new one:"
            };

            if (fbd.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(fbd.SelectedPath))
                return;

            var allFiles = Directory.GetFiles(fbd.SelectedPath).ToList();
            var foundFiles = new List<string>();

            foreach (var file in allFiles)
            {
                var fileName = Path.GetFileName(file);
                if (fileName.EndsWith("Список установленных программ.htm") ||
                    fileName.EndsWith("Installed programs.htm") ||
                    fileName.EndsWith("Liste der installierten Programme.htm") ||
                    fileName.EndsWith("Список встановлених програм.htm") ||
                    fileName.EndsWith("Custom Windows Settings.reg"))
                {
                    if (fileName.EndsWith(".reg", StringComparison.OrdinalIgnoreCase))
                    {
                        foundFiles.Add(file);
                    }
                    else if (fileName.EndsWith(".htm", StringComparison.OrdinalIgnoreCase))
                    {
                        var content = File.ReadAllText(file);
                        if (content.StartsWith("<html><head><meta") || content.EndsWith("<br></div><br><br><br></body></html>"))
                        {
                            foundFiles.Add(file);
                        }
                    }
                }
            }

            if (foundFiles.Count != 2)
            {
                MessageBox.Show(
                    _language == LanguageRussian 
                        ? "Папка драйверов Win 10 Tweaker имеет неверный формат.\r\nПопробуйте создать новый экспорт и выбрать его." 
                        : "Win 10 Tweaker drivers folder has invalid format.\r\nTry creating a new export and selecting it.", 
                    _language == LanguageRussian ? "Ошибка" : "Error", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Error);
                return;
            }

            var subDirectories = Directory.GetDirectories(fbd.SelectedPath).ToList();
            var driversOutputPath = Path.Combine(_desktopPath, "Drivers for portable");

            if (!Directory.Exists(driversOutputPath))
            {
                Directory.CreateDirectory(driversOutputPath);
            }

            // Export drivers using pnputil (minimal cmd usage)
            var startInfo = new ProcessStartInfo
            {
                FileName = "pnputil",
                Arguments = $"/export-driver * \"{driversOutputPath}\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (var process = Process.Start(startInfo)!)
            {
                process.WaitForExit();
            }

            // Clean up original directories
            foreach (var dir in subDirectories)
            {
                var newPath = dir.Replace(fbd.SelectedPath, driversOutputPath);
                if (Directory.Exists(newPath))
                {
                    Directory.Delete(newPath, recursive: true);
                }
            }

            MessageBox.Show(
                _language == LanguageRussian 
                    ? "Папка с драйверами на рабочем столе" 
                    : "Drivers folder is on the desktop", 
                _language == LanguageRussian ? "Готово!" : "Done!", 
                MessageBoxButtons.OK, 
                MessageBoxIcon.Information);
        }

        private void englishLang_Click(object? sender, EventArgs e)
        {
            _language = LanguageEnglish;
            label4.Text = "Launcher settings:";
            label1.Text = "Project name :";
            label2.Text = "Path to *.exe :";
            clearLogs.Text = "Clear system logs folder after Portable is closed?";
            blockConnection.Text = "Block all connections for your Portable?";
            label3.Text = "Arguments :";
            drvsExport.Text = "Drivers export";
            createBtn.Text = "Create";
        }

        private void russianLang_Click(object? sender, EventArgs e)
        {
            _language = LanguageRussian;
            label4.Text = "Параметры загрузчика:";
            label1.Text = "Имя проекта :";
            label2.Text = "Путь к *.exe :";
            clearLogs.Text = "Очищать папку логов после работы?";
            blockConnection.Text = "Запретить портативке доступ в сеть?";
            label3.Text = "Аргументы :";
            drvsExport.Text = "Экспорт драйверов";
            createBtn.Text = "Создать";
        }

        private void CreateIconsDirectory()
        {
            _fullIconsPath = _appPath;
            if (!Directory.Exists(_fullIconsPath))
            {
                Directory.CreateDirectory(_fullIconsPath);
            }
        }

        private void InitializeDragDrop()
        {
            pictureBox2.AllowDrop = true;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;

            pictureBox2.DragEnter += (s, e) =>
            {
                if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                    e.Effect = DragDropEffects.Copy;
            };

            pictureBox2.DragDrop += (s, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                {
                    var extension = Path.GetExtension(files[0]);
                    if (extension.Equals(".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        LoadIconFile(files[0]);
                    }
                }
            };
        }

        private void LoadIconFile(string sourcePath)
        {
            try
            {
                var destFileName = Path.GetFileName(sourcePath);
                var destPath = Path.Combine(_fullIconsPath, "customicon.ico");

                // Copy file to program directory
                File.Copy(sourcePath, destPath, overwrite: true);

                // Load icon into PictureBox
                using var stream = new FileStream(destPath, FileMode.Open);
                using var icon = new Icon(stream);
                pictureBox2.Image = icon.ToBitmap();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error: {ex.Message}", 
                    _language == LanguageRussian ? "Ошибка" : "Error", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Error);
            }
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            var customIconPath = Path.Combine(_appPath, "customicon.ico");
            if (File.Exists(customIconPath))
            {
                File.Delete(customIconPath);
            }
        }
    }
}
