using Gooey.Markdown;

/// <summary>Tests that the Markdown parser reads each kind of block.</summary>
public sealed class MarkdownParserTests
{
    /// <summary>Checks that consecutive lines make one paragraph, whose continuation lines lose their indentation.</summary>
    [Test]
    public async Task Consecutive_lines_make_one_paragraph_without_the_indentation_of_continuation_lines()
    {
        var parser = MarkdownParser.Parse("aaa\n   bbb\nccc\n");

        var paragraph = parser.Blocks.Single();

        await Assert.That(paragraph.Kind).IsEqualTo(MarkdownBlockKind.Paragraph);
        await Assert.That(paragraph.Text).IsEqualTo("aaa\nbbb\nccc");
    }

    /// <summary>Checks that a blank line ends a paragraph.</summary>
    [Test]
    public async Task A_blank_line_ends_a_paragraph()
    {
        var parser = MarkdownParser.Parse("one\n\ntwo");

        await Assert.That(string.Join("|", parser.Blocks.Select(static block => block.Text))).IsEqualTo("one|two");
    }

    /// <summary>Checks that an ATX heading has a level, and loses its closing sequence.</summary>
    [Test]
    public async Task An_atx_heading_has_a_level_and_loses_its_closing_sequence()
    {
        var parser = MarkdownParser.Parse("### Title ###  \n####### seven hashes\n");

        var heading = parser.Blocks[0];

        await Assert.That(heading.Kind).IsEqualTo(MarkdownBlockKind.Heading);
        await Assert.That(heading.Level).IsEqualTo(3);
        await Assert.That(heading.Text).IsEqualTo("Title");
        await Assert.That(parser.Blocks[1].Kind).IsEqualTo(MarkdownBlockKind.Paragraph);
    }

    /// <summary>Checks that an underline turns the paragraph above it into a heading of the same block.</summary>
    [Test]
    public async Task A_setext_underline_turns_the_paragraph_above_it_into_a_heading()
    {
        var parser = new MarkdownParser();
        parser.Append("Foo\nbar\n");
        var paragraph = parser.Blocks.Single();

        parser.Append("---\n");
        parser.Complete();

        await Assert.That(parser.Blocks.Single()).IsSameReferenceAs(paragraph);
        await Assert.That(paragraph.Kind).IsEqualTo(MarkdownBlockKind.Heading);
        await Assert.That(paragraph.Level).IsEqualTo(2);
        await Assert.That(paragraph.Text).IsEqualTo("Foo\nbar");
    }

    /// <summary>Checks that three or more markers make a thematic break, and that a list marker line of the same shape does too.</summary>
    [Test]
    public async Task Three_markers_make_a_thematic_break()
    {
        var parser = MarkdownParser.Parse("***\n- - -\n_ _ _\n");

        await Assert.That(parser.Blocks.Select(static block => block.Kind).Distinct().Single()).IsEqualTo(MarkdownBlockKind.ThematicBreak);
        await Assert.That(parser.Blocks.Count).IsEqualTo(3);
    }

    /// <summary>Checks that a block quote holds its blocks, and that a line without the marker continues its paragraph.</summary>
    [Test]
    public async Task A_block_quote_holds_blocks_and_a_lazy_line_continues_its_paragraph()
    {
        var parser = MarkdownParser.Parse("> # Foo\n> bar\nbaz\n");

        var quote = parser.Blocks.Single();

        await Assert.That(quote.Kind).IsEqualTo(MarkdownBlockKind.BlockQuote);
        await Assert.That(quote.Children.Count).IsEqualTo(2);
        await Assert.That(quote.Children[1].Text).IsEqualTo("bar\nbaz");
    }

    /// <summary>Checks that a list is tight when no blank line separates its items.</summary>
    [Test]
    public async Task A_list_without_blank_lines_is_tight()
    {
        var parser = MarkdownParser.Parse("- a\n- b\n- c\n");

        var list = parser.Blocks.Single();

        await Assert.That(list.Kind).IsEqualTo(MarkdownBlockKind.List);
        await Assert.That(list.IsOrdered).IsFalse();
        await Assert.That(list.IsTight).IsTrue();
        await Assert.That(list.Children.Count).IsEqualTo(3);
    }

    /// <summary>Checks that a blank line between two items makes the list loose.</summary>
    [Test]
    public async Task A_blank_line_between_items_makes_a_list_loose()
    {
        var parser = MarkdownParser.Parse("- a\n\n- b\n");

        await Assert.That(parser.Blocks.Single().IsTight).IsFalse();
    }

    /// <summary>Checks that an ordered list remembers its first number, and that a different delimiter starts a new list.</summary>
    [Test]
    public async Task An_ordered_list_remembers_its_first_number_and_a_new_delimiter_starts_a_new_list()
    {
        var parser = MarkdownParser.Parse("3. a\n4. b\n5) c\n");

        await Assert.That(parser.Blocks.Count).IsEqualTo(2);
        await Assert.That(parser.Blocks[0].IsOrdered).IsTrue();
        await Assert.That(parser.Blocks[0].Start).IsEqualTo(3);
        await Assert.That(parser.Blocks[1].Start).IsEqualTo(5);
    }

    /// <summary>Checks that a list that starts at a number other than 1 cannot interrupt a paragraph.</summary>
    [Test]
    public async Task An_ordered_list_that_does_not_start_at_one_does_not_interrupt_a_paragraph()
    {
        var parser = MarkdownParser.Parse("text\n2. not a list\n");

        await Assert.That(parser.Blocks.Single().Kind).IsEqualTo(MarkdownBlockKind.Paragraph);
    }

    /// <summary>Checks that a fenced code block keeps its text as written and has an info string.</summary>
    [Test]
    public async Task A_fenced_code_block_keeps_its_text_and_has_an_info_string()
    {
        var parser = MarkdownParser.Parse("```csharp title\nvar x = 1;\n\n  # not a heading\n```\nafter\n");

        var code = parser.Blocks[0];

        await Assert.That(code.Kind).IsEqualTo(MarkdownBlockKind.CodeBlock);
        await Assert.That(code.IsFenced).IsTrue();
        await Assert.That(code.Info).IsEqualTo("csharp title");
        await Assert.That(code.Text).IsEqualTo("var x = 1;\n\n  # not a heading\n");
        await Assert.That(parser.Blocks[1].Text).IsEqualTo("after");
    }

    /// <summary>Checks that an unclosed fence runs to the end of the document.</summary>
    [Test]
    public async Task An_unclosed_fence_runs_to_the_end_of_the_document()
    {
        var parser = MarkdownParser.Parse("~~~\ncode\nmore");

        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("code\nmore\n");
    }

    /// <summary>Checks that an indented code block loses four columns of indentation and its trailing blank lines.</summary>
    [Test]
    public async Task An_indented_code_block_loses_four_columns_and_its_trailing_blank_lines()
    {
        var parser = MarkdownParser.Parse("    a\n      b\n\n\nafter\n");

        var code = parser.Blocks[0];

        await Assert.That(code.Kind).IsEqualTo(MarkdownBlockKind.CodeBlock);
        await Assert.That(code.IsFenced).IsFalse();
        await Assert.That(code.Text).IsEqualTo("a\n  b\n");
    }

    /// <summary>Checks that a tab counts as indentation up to the next multiple of four columns.</summary>
    [Test]
    public async Task A_tab_is_indentation_up_to_the_next_multiple_of_four_columns()
    {
        var parser = MarkdownParser.Parse("\tfoo\tbaz\n");

        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("foo\tbaz\n");
    }

    /// <summary>Checks that an HTML block is kept as written until the blank line that ends it.</summary>
    [Test]
    public async Task An_html_block_is_kept_as_written_until_a_blank_line()
    {
        var parser = MarkdownParser.Parse("<div>\n  *not emphasis*\n</div>\n\nparagraph\n");

        await Assert.That(parser.Blocks[0].Kind).IsEqualTo(MarkdownBlockKind.HtmlBlock);
        await Assert.That(parser.Blocks[0].Text).IsEqualTo("<div>\n  *not emphasis*\n</div>");
        await Assert.That(parser.Blocks[1].Kind).IsEqualTo(MarkdownBlockKind.Paragraph);
    }

    /// <summary>Checks that an HTML comment runs to its end marker, even across blank lines.</summary>
    [Test]
    public async Task An_html_comment_runs_to_its_end_marker_across_blank_lines()
    {
        var parser = MarkdownParser.Parse("<!-- a\n\nb -->\nafter\n");

        await Assert.That(parser.Blocks[0].Text).IsEqualTo("<!-- a\n\nb -->");
        await Assert.That(parser.Blocks[1].Text).IsEqualTo("after");
    }

    /// <summary>Checks that a complete tag on its own line starts an HTML block, but cannot interrupt a paragraph.</summary>
    [Test]
    public async Task A_complete_tag_on_its_own_line_starts_an_html_block_but_does_not_interrupt_a_paragraph()
    {
        var alone = MarkdownParser.Parse("<a href=\"x\">\n");
        var inParagraph = MarkdownParser.Parse("text\n<a href=\"x\">\n");

        await Assert.That(alone.Blocks.Single().Kind).IsEqualTo(MarkdownBlockKind.HtmlBlock);
        await Assert.That(inParagraph.Blocks.Single().Kind).IsEqualTo(MarkdownBlockKind.Paragraph);
    }

    /// <summary>Checks that definitions are collected, matched by normalized label, and removed from the paragraph.</summary>
    [Test]
    public async Task Link_reference_definitions_are_collected_and_removed_from_the_blocks()
    {
        var parser = MarkdownParser.Parse("[Foo  Bar]: <my url> \"the title\"\n[baz]: /url2\ntext\n");

        var found = parser.TryGetDefinition("foo bar", out var definition);

        await Assert.That(found).IsTrue();
        await Assert.That(definition).IsEqualTo(new MarkdownLinkDefinition("my url", "the title"));
        await Assert.That(parser.TryGetDefinition("BAZ", out var second)).IsTrue();
        await Assert.That(second).IsEqualTo(new MarkdownLinkDefinition("/url2", null));
        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("text");
    }

    /// <summary>Checks that a paragraph that holds only definitions disappears, and that the first definition of a label wins.</summary>
    [Test]
    public async Task A_paragraph_of_only_definitions_disappears_and_the_first_definition_of_a_label_wins()
    {
        var parser = MarkdownParser.Parse("[a]: /one\n[A]: /two\n");

        await Assert.That(parser.Blocks).IsEmpty();
        await Assert.That(parser.Definitions["a"].Destination).IsEqualTo("/one");
    }

    /// <summary>Checks that a definition may have its destination and title on following lines.</summary>
    [Test]
    public async Task A_definition_may_continue_on_following_lines()
    {
        var parser = MarkdownParser.Parse("[foo]:\n   /url\n   'the\n   title'\n");

        await Assert.That(parser.Definitions["foo"]).IsEqualTo(new MarkdownLinkDefinition("/url", "the\ntitle"));
    }

    /// <summary>Checks that text after the title leaves the line as a paragraph when the definition is valid without a title.</summary>
    [Test]
    public async Task A_title_with_text_after_it_is_dropped_when_the_definition_is_valid_without_it()
    {
        var parser = MarkdownParser.Parse("[foo]: /url\n\"title\" ok\n");

        await Assert.That(parser.Definitions["foo"]).IsEqualTo(new MarkdownLinkDefinition("/url", null));
        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("\"title\" ok");
    }

    /// <summary>Checks that an underline below a definition does not make a heading out of nothing.</summary>
    [Test]
    public async Task An_underline_below_only_a_definition_is_a_paragraph()
    {
        var parser = MarkdownParser.Parse("[foo]: /url\n===\n");

        await Assert.That(parser.Blocks.Single().Kind).IsEqualTo(MarkdownBlockKind.Paragraph);
        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("===");
        await Assert.That(parser.Definitions.ContainsKey("foo")).IsTrue();
    }

    /// <summary>Checks that carriage returns, carriage return and line feed pairs, and line feeds all end lines.</summary>
    [Test]
    public async Task All_three_line_endings_end_a_line()
    {
        var parser = MarkdownParser.Parse("# a\r\nb\rc\n\n- d");

        await Assert.That(string.Join("|", parser.Blocks.Select(static block => block.Kind))).IsEqualTo("Heading|Paragraph|List");
        await Assert.That(parser.Blocks[1].Text).IsEqualTo("b\nc");
    }

    /// <summary>Checks that a nul character is replaced, as CommonMark requires.</summary>
    [Test]
    public async Task A_nul_character_becomes_the_replacement_character()
    {
        var parser = MarkdownParser.Parse("a\0b");

        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("a�b");
    }

    /// <summary>Checks that an empty document has no blocks.</summary>
    [Test]
    public async Task An_empty_document_has_no_blocks()
    {
        var parser = MarkdownParser.Parse(string.Empty);

        await Assert.That(parser.Blocks).IsEmpty();
        await Assert.That(parser.IsComplete).IsTrue();
    }
}
