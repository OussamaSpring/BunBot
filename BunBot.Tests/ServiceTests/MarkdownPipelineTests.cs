using BunBot.Services.Markdown;
using Markdig.Extensions.Mathematics;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace BunBot.Tests.ServiceTests;

public class MarkdownPipelineTests
{
    [Fact]
    public void Parse_Headings_PreservesLevels1To6()
    {
        var md = string.Join("\n\n", Enumerable.Range(1, 6).Select(i => $"{new string('#', i)} Heading {i}"));
        var parsed = BunBotMarkdownPipeline.Parse(md);

        var headings = parsed.Document.Descendants<HeadingBlock>().ToList();
        Assert.Equal(6, headings.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, headings.Select(h => h.Level));
    }

    [Fact]
    public void Parse_NestedAndTaskLists_ProducesExpectedAst()
    {
        const string md = """
            - Parent
              - Child
            - [ ] Todo
            - [x] Done

            1. First
            2. Second
            """;

        var parsed = BunBotMarkdownPipeline.Parse(md);
        var lists = parsed.Document.Descendants<ListBlock>().ToList();
        Assert.True(lists.Count >= 3);
        Assert.Contains(lists, l => l.IsOrdered);

        var tasks = parsed.Document.Descendants<TaskList>().ToList();
        Assert.Equal(2, tasks.Count);
        Assert.False(tasks[0].Checked);
        Assert.True(tasks[1].Checked);
    }

    [Fact]
    public void Parse_PipeTableWithAlignmentAndInlineMath_ProducesTableAndMathInline()
    {
        const string md = """
            | Left | Center | Right |
            |:-----|:------:|------:|
            | $x^2$ | `code` | **bold** |
            """;

        var parsed = BunBotMarkdownPipeline.Parse(md);
        var table = Assert.Single(parsed.Document.Descendants<Table>());
        Assert.Equal(TableColumnAlign.Left, table.ColumnDefinitions[0].Alignment);
        Assert.Equal(TableColumnAlign.Center, table.ColumnDefinitions[1].Alignment);
        Assert.Equal(TableColumnAlign.Right, table.ColumnDefinitions[2].Alignment);

        var math = Assert.Single(table.Descendants<MathInline>());
        Assert.Equal("x^2", math.Content.ToString());
        Assert.Single(table.Descendants<CodeInline>());
    }

    [Fact]
    public void Parse_BacktickCodeContainingDollarAndLatexDelimiters_RemainsCode()
    {
        const string md = "Use `$HOME` and `\\(x+1\\)` and `\\[y=2\\]` inside code.";
        var parsed = BunBotMarkdownPipeline.Parse(md);

        Assert.Empty(parsed.Document.Descendants<MathInline>());
        Assert.Empty(parsed.Document.Descendants<MathBlock>());

        var codeSpans = parsed.Document.Descendants<CodeInline>().Select(c => c.Content).ToList();
        Assert.Equal(new[] { "$HOME", @"\(x+1\)", @"\[y=2\]" }, codeSpans);
    }

    [Fact]
    public void Parse_FencedCodeWithLatexDelimiters_IsUntouched()
    {
        const string md = """
            ```python
            s = r"\(not_math\)"
            ```
            """;

        var parsed = BunBotMarkdownPipeline.Parse(md);
        var code = Assert.Single(parsed.Document.Descendants<FencedCodeBlock>());
        Assert.Equal("python", code.Info);
        Assert.Contains(@"r""\(not_math\)""", code.Lines.ToString());
        Assert.Empty(parsed.Document.Descendants<MathInline>());
    }

    [Fact]
    public void Parse_InlineMathInsideBold_IsParsedAsMathInline()
    {
        var parsed = BunBotMarkdownPipeline.Parse("Result is **$x^2 + y^2$**.");
        var math = Assert.Single(parsed.Document.Descendants<MathInline>());
        Assert.Equal("x^2 + y^2", math.Content.ToString());
    }

    [Fact]
    public void Parse_AlternativeLatexDelimitersAndAlignedEnv_NormalizedToMathBlocksAndInline()
    {
        const string md = """
            Inline \(a + b\) here.

            \[
            \frac{1}{2}
            \]

            \begin{aligned}
            x &= 1 \\
            y &= 2
            \end{aligned}
            """;

        var parsed = BunBotMarkdownPipeline.Parse(md);
        Assert.Single(parsed.Document.Descendants<MathInline>());
        var blocks = parsed.Document.Descendants<MathBlock>().ToList();
        Assert.Equal(2, blocks.Count);
    }

    [Fact]
    public void Parse_UnclosedFencedCodeBlockMidStream_ParsesSafely()
    {
        const string md = "Intro text\n\n```csharp\nvar x = 1;";
        var parsed = BunBotMarkdownPipeline.Parse(md);

        var code = Assert.Single(parsed.Document.Descendants<FencedCodeBlock>());
        Assert.Equal("csharp", code.Info);
        Assert.Contains("var x = 1;", code.Lines.ToString());
    }

    [Fact]
    public void NormalizeLatexLines_StripsEnvironmentsAndSplitsRows()
    {
        const string tex = """
            \begin{aligned}
            a &= \displaystyle x + 1 \\
            b &= \sum\limits_{i=1}^n i
            \end{aligned}
            """;

        var lines = BunBotMarkdownPipeline.NormalizeLatexLines(tex);
        Assert.Equal(new[] { "a =  x + 1", @"b = \sum_{i=1}^n i" }, lines);
    }
}
