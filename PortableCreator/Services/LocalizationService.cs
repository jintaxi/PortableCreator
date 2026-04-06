using System;
using System.Globalization;

namespace PortableCreator.Services;

/// <summary>
/// Service for managing application localization.
/// </summary>
public static class LocalizationService
{
    public const string LanguageRussian = "RU";
    public const string LanguageEnglish = "EN";

    private static string _currentLanguage = LanguageRussian;

    /// <summary>
    /// Gets or sets the current language.
    /// </summary>
    public static string CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (value == LanguageRussian || value == LanguageEnglish)
            {
                _currentLanguage = value;
            }
        }
    }

    /// <summary>
    /// Checks if the current language is Russian.
    /// </summary>
    public static bool IsRussian => _currentLanguage == LanguageRussian;

    /// <summary>
    /// Checks if the current language is English.
    /// </summary>
    public static bool IsEnglish => _currentLanguage == LanguageEnglish;

    /// <summary>
    /// Gets localized text for a given key.
    /// </summary>
    /// <param name="key">The localization key.</param>
    /// <returns>The localized text.</returns>
    public static string GetText(string key)
    {
        return _currentLanguage switch
        {
            LanguageEnglish => GetEnglishText(key),
            LanguageRussian => GetRussianText(key),
            _ => GetRussianText(key)
        };
    }

    /// <summary>
    /// Gets Russian text for a given key.
    /// </summary>
    private static string GetRussianText(string key)
    {
        return key switch
        {
            "ProjectNameEmpty" => "Имя проекта или Путь к основному *.exe файлу приложения не могут быть пустыми.",
            "Warning" => "Внимание!",
            "LauncherCreated" => "Лаунчер успешно создан!",
            "Done" => "Готово!",
            "Error" => "Ошибка",
            "SelectFolder" => "Выберите папку, которую необходимо использовать, или создайте новую:",
            "InvalidDriverFolder" => "Папка драйверов Win 10 Tweaker имеет неверный формат.\r\nПопробуйте создать новый экспорт и выбрать его.",
            "DriversOnDesktop" => "Папка с драйверами на рабочем столе",
            "LauncherSettings" => "Параметры загрузчика:",
            "ProjectName" => "Имя проекта :",
            "ExePath" => "Путь к *.exe :",
            "ClearLogs" => "Очищать папку логов после работы?",
            "BlockConnection" => "Запретить портативке доступ в сеть?",
            "Arguments" => "Аргументы :",
            "DriversExport" => "Экспорт драйверов",
            "Create" => "Создать",
            _ => key
        };
    }

    /// <summary>
    /// Gets English text for a given key.
    /// </summary>
    private static string GetEnglishText(string key)
    {
        return key switch
        {
            "ProjectNameEmpty" => "Project name or path to main *.exe file cannot be empty.",
            "Warning" => "Warning!",
            "LauncherCreated" => "Launcher created successfully!",
            "Done" => "Done!",
            "Error" => "Error",
            "SelectFolder" => "Select folder to use or create a new one:",
            "InvalidDriverFolder" => "Win 10 Tweaker drivers folder has invalid format.\r\nTry creating a new export and selecting it.",
            "DriversOnDesktop" => "Drivers folder is on the desktop",
            "LauncherSettings" => "Launcher settings:",
            "ProjectName" => "Project name :",
            "ExePath" => "Path to *.exe :",
            "ClearLogs" => "Clear system logs folder after Portable is closed?",
            "BlockConnection" => "Block all connections for your Portable?",
            "Arguments" => "Arguments :",
            "DriversExport" => "Drivers export",
            "Create" => "Create",
            _ => key
        };
    }

    /// <summary>
    /// Sets the language to English.
    /// </summary>
    public static void SetEnglish()
    {
        _currentLanguage = LanguageEnglish;
    }

    /// <summary>
    /// Sets the language to Russian.
    /// </summary>
    public static void SetRussian()
    {
        _currentLanguage = LanguageRussian;
    }
}
