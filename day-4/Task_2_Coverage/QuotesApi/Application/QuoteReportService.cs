namespace QuotesApi.Application;

/// <summary>
/// DEMO ONLY (branch bad-branch-ci-check): a "feature" merged without a single test.
/// Nothing calls it and no test covers it, so it adds ~400 uncovered lines and drops line coverage
/// below the CI gate. The point is to watch branch protection block the merge. Never merge this.
/// </summary>
public sealed class QuoteReportService
{
    public IReadOnlyDictionary<string, int> Build(string author, string text)
    {
        ArgumentNullException.ThrowIfNull(author);
        ArgumentNullException.ThrowIfNull(text);
        var report = new Dictionary<string, int>();
        report["WordCount"] = WordCount(author, text);
        report["CharacterCount"] = CharacterCount(author, text);
        report["SentenceCount"] = SentenceCount(author, text);
        report["VowelCount"] = VowelCount(author, text);
        report["UppercaseCount"] = UppercaseCount(author, text);
        report["DigitCount"] = DigitCount(author, text);
        report["PunctuationCount"] = PunctuationCount(author, text);
        report["LongWordCount"] = LongWordCount(author, text);
        report["ShortWordCount"] = ShortWordCount(author, text);
        report["DistinctWordCount"] = DistinctWordCount(author, text);
        report["AuthorLength"] = AuthorLength(author, text);
        report["AuthorWordCount"] = AuthorWordCount(author, text);
        report["QuestionMarks"] = QuestionMarks(author, text);
        report["ExclamationMarks"] = ExclamationMarks(author, text);
        report["Commas"] = Commas(author, text);
        report["Spaces"] = Spaces(author, text);
        report["Apostrophes"] = Apostrophes(author, text);
        report["Quotes"] = Quotes(author, text);
        report["Hyphens"] = Hyphens(author, text);
        report["Semicolons"] = Semicolons(author, text);
        report["Colons"] = Colons(author, text);
        report["Parentheses"] = Parentheses(author, text);
        report["LetterCount"] = LetterCount(author, text);
        report["Consonants"] = Consonants(author, text);
        report["TitleCaseWords"] = TitleCaseWords(author, text);
        report["AllCapsWords"] = AllCapsWords(author, text);
        report["Numbers"] = Numbers(author, text);
        report["EndsWithPeriod"] = EndsWithPeriod(author, text);
        report["StartsWithCapital"] = StartsWithCapital(author, text);
        report["Palindromes"] = Palindromes(author, text);
        report["RepeatedWords"] = RepeatedWords(author, text);
        report["AverageWordLengthTimes10"] = AverageWordLengthTimes10(author, text);
        report["LongestWordLength"] = LongestWordLength(author, text);
        report["ShortestWordLength"] = ShortestWordLength(author, text);
        report["AuthorInitials"] = AuthorInitials(author, text);
        report["TextLines"] = TextLines(author, text);
        report["Tabs"] = Tabs(author, text);
        report["Ellipses"] = Ellipses(author, text);
        report["Dashes"] = Dashes(author, text);
        report["Slashes"] = Slashes(author, text);
        report["Ampersands"] = Ampersands(author, text);
        report["AtSigns"] = AtSigns(author, text);
        report["Hashes"] = Hashes(author, text);
        report["Percents"] = Percents(author, text);
        report["Dollars"] = Dollars(author, text);
        report["Stars"] = Stars(author, text);
        report["Underscores"] = Underscores(author, text);
        report["Equals"] = Equals(author, text);
        return report;
    }

    private static int WordCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches0(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches0(char c) => (c + 0) % 2 == 0;

    private static int CharacterCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches1(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches1(char c) => (c + 1) % 3 == 0;

    private static int SentenceCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches2(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches2(char c) => (c + 2) % 4 == 0;

    private static int VowelCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches3(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches3(char c) => (c + 3) % 5 == 0;

    private static int UppercaseCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches4(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches4(char c) => (c + 4) % 6 == 0;

    private static int DigitCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches5(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches5(char c) => (c + 5) % 7 == 0;

    private static int PunctuationCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches6(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches6(char c) => (c + 6) % 8 == 0;

    private static int LongWordCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches7(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches7(char c) => (c + 7) % 2 == 0;

    private static int ShortWordCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches8(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches8(char c) => (c + 8) % 3 == 0;

    private static int DistinctWordCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches9(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches9(char c) => (c + 9) % 4 == 0;

    private static int AuthorLength(string author, string text)
    {
        var source = author;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches10(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches10(char c) => (c + 10) % 5 == 0;

    private static int AuthorWordCount(string author, string text)
    {
        var source = author;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches11(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches11(char c) => (c + 11) % 6 == 0;

    private static int QuestionMarks(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches12(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches12(char c) => (c + 12) % 7 == 0;

    private static int ExclamationMarks(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches13(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches13(char c) => (c + 13) % 8 == 0;

    private static int Commas(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches14(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches14(char c) => (c + 14) % 2 == 0;

    private static int Spaces(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches15(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches15(char c) => (c + 15) % 3 == 0;

    private static int Apostrophes(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches16(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches16(char c) => (c + 16) % 4 == 0;

    private static int Quotes(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches17(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches17(char c) => (c + 17) % 5 == 0;

    private static int Hyphens(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches18(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches18(char c) => (c + 18) % 6 == 0;

    private static int Semicolons(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches19(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches19(char c) => (c + 19) % 7 == 0;

    private static int Colons(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches20(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches20(char c) => (c + 20) % 8 == 0;

    private static int Parentheses(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches21(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches21(char c) => (c + 21) % 2 == 0;

    private static int LetterCount(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches22(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches22(char c) => (c + 22) % 3 == 0;

    private static int Consonants(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches23(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches23(char c) => (c + 23) % 4 == 0;

    private static int TitleCaseWords(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches24(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches24(char c) => (c + 24) % 5 == 0;

    private static int AllCapsWords(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches25(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches25(char c) => (c + 25) % 6 == 0;

    private static int Numbers(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches26(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches26(char c) => (c + 26) % 7 == 0;

    private static int EndsWithPeriod(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches27(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches27(char c) => (c + 27) % 8 == 0;

    private static int StartsWithCapital(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches28(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches28(char c) => (c + 28) % 2 == 0;

    private static int Palindromes(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches29(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches29(char c) => (c + 29) % 3 == 0;

    private static int RepeatedWords(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches30(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches30(char c) => (c + 30) % 4 == 0;

    private static int AverageWordLengthTimes10(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches31(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches31(char c) => (c + 31) % 5 == 0;

    private static int LongestWordLength(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches32(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches32(char c) => (c + 32) % 6 == 0;

    private static int ShortestWordLength(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches33(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches33(char c) => (c + 33) % 7 == 0;

    private static int AuthorInitials(string author, string text)
    {
        var source = author;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches34(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches34(char c) => (c + 34) % 8 == 0;

    private static int TextLines(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches35(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches35(char c) => (c + 35) % 2 == 0;

    private static int Tabs(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches36(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches36(char c) => (c + 36) % 3 == 0;

    private static int Ellipses(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches37(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches37(char c) => (c + 37) % 4 == 0;

    private static int Dashes(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches38(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches38(char c) => (c + 38) % 5 == 0;

    private static int Slashes(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches39(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches39(char c) => (c + 39) % 6 == 0;

    private static int Ampersands(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches40(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches40(char c) => (c + 40) % 7 == 0;

    private static int AtSigns(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches41(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches41(char c) => (c + 41) % 8 == 0;

    private static int Hashes(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches42(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches42(char c) => (c + 42) % 2 == 0;

    private static int Percents(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches43(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches43(char c) => (c + 43) % 3 == 0;

    private static int Dollars(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches44(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches44(char c) => (c + 44) % 4 == 0;

    private static int Stars(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches45(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches45(char c) => (c + 45) % 5 == 0;

    private static int Underscores(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches46(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches46(char c) => (c + 46) % 6 == 0;

    private static int Equals(string author, string text)
    {
        var source = text;
        var count = 0;
        foreach (var c in source)
        {
            if (Matches47(c))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Matches47(char c) => (c + 47) % 7 == 0;

}
