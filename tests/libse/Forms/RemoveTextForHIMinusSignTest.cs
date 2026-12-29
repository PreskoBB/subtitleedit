using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Enums;
using Nikse.SubtitleEdit.Core.Forms;

namespace LibSETests.Forms;

/// <summary>
/// Removing a speaker name or a sound took the minus sign of the number behind it for a dialog
/// dash: "MAN: -40 at the summit." became "40 at the summit.".
/// </summary>
[Collection("NonParallelTests")]
public class RemoveTextForHIMinusSignTest
{
    private static readonly string[] SpacedFile = { "- Hello!\n- Hi!", "- Yes.\n- No." };
    private static readonly string[] UnspacedFile = { "-Hello!\n-Hi!", "-Yes.\n-No." };

    private static string Run(string text, string[]? file = null, DialogType style = DialogType.DashBothLinesWithSpace)
    {
        var oldStyle = Configuration.Settings.General.DialogStyle;
        try
        {
            Configuration.Settings.General.DialogStyle = style;
            text = text.Replace("\n", Environment.NewLine);
            var subtitle = new Subtitle();
            foreach (var cue in file ?? Array.Empty<string>())
            {
                subtitle.Paragraphs.Add(new Paragraph(cue.Replace("\n", Environment.NewLine), 0, 1000));
            }

            subtitle.Paragraphs.Add(new Paragraph(text, 2000, 3000));
            var settings = new RemoveTextForHISettings(subtitle)
            {
                OnlyIfInSeparateLine = false,
                RemoveTextBetweenSquares = true,
                RemoveTextBetweenBrackets = true,
                RemoveTextBetweenParentheses = true,
                RemoveTextBetweenQuestionMarks = false,
                RemoveInterjections = false,
                RemoveIfAllUppercase = false,
                RemoveTextBeforeColon = true,
                RemoveTextBeforeColonOnlyUppercase = true,
                ColonSeparateLine = false,
            };
            var remover = new RemoveTextForHI(settings);
            var result = file == null
                ? remover.RemoveTextFromHearImpaired(text, "en") // seconv
                : remover.RemoveTextFromHearImpaired(text, subtitle, subtitle.Paragraphs.Count - 1, "en"); // UI
            return result.Replace(Environment.NewLine, "\n");
        }
        finally
        {
            Configuration.Settings.General.DialogStyle = oldStyle;
        }
    }

    [Theory]
    [InlineData("MAN: -40 at the summit.", "-40 at the summit.")]
    [InlineData("MAN: -$5 is too much.", "-$5 is too much.")]
    [InlineData("<i>MAN: -40 at the summit.</i>", "<i>-40 at the summit.</i>")]
    [InlineData("{\\an8}MAN: -40 at the summit.", "{\\an8}-40 at the summit.")]
    [InlineData("MAN:\n-40 at the summit.", "-40 at the summit.")]
    [InlineData("(sighs) -40 at the summit.", "-40 at the summit.")]
    [InlineData("[door slams] -40 at the summit.", "-40 at the summit.")]
    [InlineData("(sighs) -40\n(sighs) -50", "-40\n-50")] // two signs are not two dialog dashes
    public void KeepsMinusSign(string input, string expected)
    {
        Assert.Equal(expected, Run(input));
        Assert.Equal(expected, Run(input, SpacedFile));
    }

    [Theory]
    [InlineData("MAN: -40 at the summit.\nWOMAN: Wow.", "- -40 at the summit.\n- Wow.")]
    [InlineData("WOMAN: Wow.\nMAN: -40 at the summit.", "- Wow.\n- -40 at the summit.")]
    [InlineData("- MAN: -40 at the summit.\n- WOMAN: Wow.", "- -40 at the summit.\n- Wow.")]
    [InlineData("MAN: -40 at the summit.\n- Wow.", "- -40 at the summit.\n- Wow.")]
    [InlineData("\u2013 MAN: -40 at the summit.\n\u2013 WOMAN: Wow.", "\u2013 -40 at the summit.\n\u2013 Wow.")]
    [InlineData("[Bob] -40 at the summit.\n[Al] Wow.", "- -40 at the summit.\n- Wow.")]
    [InlineData("MAN: -40.\nWOMAN: -50.", "- -40.\n- -50.")]
    public void KeepsMinusSignBehindDialogDash(string input, string expected)
    {
        Assert.Equal(expected, Run(input));
        Assert.Equal(expected, Run(input, SpacedFile));
    }

    [Theory]
    [InlineData("-(sighs) 40 people came.", "- 40 people came.")]
    [InlineData("-40 people came.\n-(sighs) Really?", "- 40 people came.\n- Really?")]
    [InlineData("MAN: -40 people came.\nBOB: -Really?", "- 40 people came.\n- Really?")]
    [InlineData("[Mary] -40 people came.\n[Bob] -Really?", "- 40 people came.\n- Really?")]
    [InlineData("(laughs) -40 people came.\n-Really?", "- 40 people came.\n- Really?")]
    [InlineData("-40 people came.\nBOB: Wow.", "- 40 people came.\n- Wow.")]
    // a hyphen that opens the cue can be a dialog dash, so it is left to the old rules
    [InlineData("-40 people came.\n(laughs)", "- 40 people came.")]
    [InlineData("(laughs)\n-40 people came.", "- 40 people came.")]
    public void StillTreatsDialogDashAsBefore(string input, string expected)
    {
        Assert.Equal(expected, Run(input));
    }

    [Theory]
    [InlineData("[Bob] -.5 is the\nlimit we\nhave.")]
    [InlineData("[Mary] -.5 is\nwhat I\nmeasured.")]
    [InlineData("(MUSIC) -.5 is the\nlimit we\nhave.")]
    public void DoesNotSplitADecimalWithoutALeadingZero(string input)
    {
        Assert.Contains(".5 is", Run(input));
    }

    [Theory]
    [InlineData(DialogType.DashBothLinesWithoutSpace, "-Wow.\n-40 at the summit.")]
    [InlineData(DialogType.DashSecondLineWithSpace, "Wow.\n- -40 at the summit.")]
    [InlineData(DialogType.DashSecondLineWithoutSpace, "Wow.\n-40 at the summit.")]
    public void TwoSpeakersInTheOtherDialogStyles(DialogType style, string expected)
    {
        Assert.Equal(expected, Run("WOMAN: Wow.\nMAN: -40 at the summit.", null, style));
    }

    [Theory]
    [InlineData("-40 people came.\n(laughs)", "40 people came.")]
    [InlineData("MAN: -40 people came.\nWOMAN: Wow.", "-40 people came.\n-Wow.")]
    public void UnspacedDialogFileIsAsBefore(string input, string expected)
    {
        Assert.Equal(expected, Run(input, UnspacedFile, DialogType.DashBothLinesWithoutSpace));
    }
}
