using RagShared;
using Xunit;

namespace RagSamples.Tests;

public sealed class FullTextQueryTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData(" \t\r\n", "")]
    [InlineData("?!*:\"\\()[]{}+-", "")]
    [InlineData("Wheel calibration?", "\"wheel\" OR \"calibration\"")]
    [InlineData("wheel WHEEL calibration", "\"wheel\" OR \"calibration\"")]
    [InlineData("CALIBRATION!!!\nrecords", "\"calibration\" OR \"records\"")]
    [InlineData("calibration OR NOT smoke", "\"calibration\" OR \"or\" OR \"not\" OR \"smoke\"")]
    [InlineData("title:calibration*", "\"title\" OR \"calibration\"")]
    [InlineData("' OR true //", "\"or\" OR \"true\"")]
    [InlineData("Robby's café 30", "\"robby\" OR \"s\" OR \"café\" OR \"30\"")]
    public void FromText_ProducesLiteralTermsRatherThanLuceneSyntax(string text, string expected)
    {
        Assert.Equal(expected, FullTextQuery.FromText(text));
    }
}
