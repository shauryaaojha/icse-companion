using System.Globalization;
using System.Text;

namespace Companion.Application.Registration;

public sealed record RegisteredSubject(string Key, string Name, bool SecondLanguage, bool Elective);

public static class RegistrationSubjects
{
    public static IReadOnlyList<RegisteredSubject> Parse(string subjects, string language, string electives)
    {
        if (subjects is null || language is null || electives is null ||
            subjects.Length > 1500 || language.Length > 120 || electives.Length > 500)
            throw new ArgumentException("Invalid registration fields.");

        string[] subjectsList = Split(subjects);
        if (subjectsList.Length == 0)
            throw new ArgumentException("Enter at least one registered subject.");

        string languageName = Clean(language);
        string languageKey = Key(languageName);
        string[] electiveList = Split(electives);
        var electiveKeys = electiveList.Select(Key).ToHashSet(StringComparer.Ordinal);
        return subjectsList.Concat(electiveList).Append(languageName)
            .Where(name => name.Length > 0)
            .DistinctBy(Key)
            .Select(name => new RegisteredSubject(Key(name), name, Key(name) == languageKey, electiveKeys.Contains(Key(name))))
            .ToArray();
    }

    private static string[] Split(string value) => value.Split([',', '\r', '\n'])
        .Select(Clean).Where(name => name.Length > 0).ToArray();

    private static string Clean(string text) => string.Join(' ', text.Split((char[]?)null,
        StringSplitOptions.RemoveEmptyEntries));

    private static string Key(string text) => text.Normalize(NormalizationForm.FormKC).ToUpper(CultureInfo.InvariantCulture);
}
