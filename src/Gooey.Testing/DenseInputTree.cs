namespace Gooey.Testing;

/// <summary>A dense window of 5,000 nested, clipped Boxes, which the hit-test and dispatch benchmarks and the tests share.</summary>
/// <remarks>
/// <para>
/// The window holds one root Box, 10 panels and 100 groups, and 4,889 leaves in the groups. Panels and groups clip
/// their children with rounded corners. The leaves of each group are laid out in a grid whose first row and column start
/// before the group and whose last row and column end after it, so part of each cell at the edge of the grid is clipped away
/// and takes no input.
/// </para>
/// <para>
/// <see cref="Probes"/> lists points that hit leaves, points over the clipped-away part of a leaf, which hit the panel
/// below it, and points over nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var tree = new DenseInputTree();
/// using var headless = new HeadlessWindow(new RecordingGpuBackend(), DenseInputTree.WindowSize);
/// tree.Mount(headless.Window);
/// headless.RenderFrames();
/// var element = headless.Window.HitTest(tree.Probes[0]);
/// </code>
/// </example>
public sealed class DenseInputTree
{
    /// <summary>The number of Elements the tree holds.</summary>
    public const int Count = 5000;

    /// <summary>The number of panels.</summary>
    public const int PanelCount = 10;

    /// <summary>The number of groups in each panel.</summary>
    public const int GroupsPerPanel = 10;

    /// <summary>The number of cells in the grid of a group.</summary>
    private const int Cells = 49;

    /// <summary>The number of groups.</summary>
    private const int GroupCount = PanelCount * GroupsPerPanel;

    /// <summary>The number of columns of panels in the window. The panels fill the rows below the first one in the same way.</summary>
    private const int PanelColumns = 5;

    /// <summary>The number of columns of groups in a panel. The groups fill the rows below the first one in the same way.</summary>
    private const int GroupColumns = 5;

    /// <summary>The distance between the left edges of two neighboring groups of a panel, in physical pixels.</summary>
    private const float GroupPitchX = 76f;

    /// <summary>The distance between the top edges of two groups of a panel that are one above the other, in physical pixels.</summary>
    private const float GroupPitchY = 270f;

    /// <summary>The distance of the first group from the left edge of its panel, in physical pixels.</summary>
    private const float GroupInsetX = 3f;

    /// <summary>The distance of the first group from the top edge of its panel, in physical pixels.</summary>
    private const float GroupInsetY = 100f;

    /// <summary>The width of a panel, in physical pixels.</summary>
    private const float PanelWidth = 384f;

    /// <summary>The height of a panel, in physical pixels.</summary>
    private const float PanelHeight = 540f;

    /// <summary>The width and height of a group.</summary>
    private const float GroupSize = 70f;

    /// <summary>The width and height of a leaf.</summary>
    private const float LeafSize = 11f;

    /// <summary>The distance by which the grid of leaves starts before the group.</summary>
    private const float GridStart = 4f;

    /// <summary>The client size of the window the tree fits.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The panels, in the order they were added.</summary>
    private readonly Box[] _panels = new Box[PanelCount];

    /// <summary>The groups, in the order they were added.</summary>
    private readonly Box[] _groups = new Box[GroupCount];

    /// <summary>The leaves, in the order they were added.</summary>
    private readonly List<Box> _leaves = new(Count);

    /// <summary>Creates a tree whose Boxes do not exist yet.</summary>
    public DenseInputTree()
    {
        var probes = new Point[64];
        for (var i = 0; i < probes.Length; i++)
        {
            var group = i * 7 % GroupCount;
            var cell = i * 13 % (Cells - 1);
            var origin = GroupOrigin(group);
            var cellX = (cell % 7 * LeafSize) - GridStart;
            var cellY = (cell / 7 * LeafSize) - GridStart;

            // Every fourth probe is over the part of a leaf that the group clips away, and every eighth is over no Element.
            probes[i] = i % 8 == 7
                ? new Point(WindowSize.Width - 3f, WindowSize.Height - 3f)
                : i % 4 == 3
                    ? new Point(origin.X + GroupSize + 1f, origin.Y + cellY + (LeafSize / 2f))
                    : new Point(origin.X + cellX + (LeafSize / 2f) + (cellX < 0f ? 2f : 0f), origin.Y + cellY + (LeafSize / 2f) + (cellY < 0f ? 2f : 0f));
        }

        Probes = probes;
    }

    /// <summary>Gets the points the benchmarks and tests probe, in window coordinates.</summary>
    public IReadOnlyList<Point> Probes { get; }

    /// <summary>Gets the panels, which exist once <see cref="Mount"/> has run.</summary>
    public IReadOnlyList<Box> Panels => _panels;

    /// <summary>Gets the groups, which exist once <see cref="Mount"/> has run.</summary>
    public IReadOnlyList<Box> Groups => _groups;

    /// <summary>Gets the leaves, which exist once <see cref="Mount"/> has run.</summary>
    public IReadOnlyList<Box> Leaves => _leaves;

    /// <summary>Adds the Boxes to a window.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>.</param>
    /// <returns>The root Box, which holds the others.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="window"/> is <see langword="null"/>.</exception>
    public Box Mount(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var root = window.AddBox(new Rect(0f, 0f, WindowSize.Width, WindowSize.Height), Color.White);
        var group = 0;
        for (var panelIndex = 0; panelIndex < PanelCount; panelIndex++)
        {
            var panel = root.AddBox(new Rect(panelIndex % PanelColumns * PanelWidth, panelIndex / PanelColumns * PanelHeight, PanelWidth, PanelHeight), new Color(0.92f, 0.93f, 0.95f), 12f);
            panel.Overflow = Overflow.Clip;
            _panels[panelIndex] = panel;
            for (var groupInPanel = 0; groupInPanel < GroupsPerPanel; groupInPanel++, group++)
            {
                var offset = GroupOffset(groupInPanel);
                var box = panel.AddBox(new Rect(offset.X, offset.Y, GroupSize, GroupSize), new Color(0.8f, 0.85f, 0.95f), 6f);
                box.Overflow = Overflow.Clip;
                _groups[group] = box;

                // The last 11 groups have one leaf fewer, so that the tree holds exactly 5,000 Elements.
                var cells = group < 89 ? Cells : Cells - 1;
                for (var cell = 0; cell < cells; cell++)
                    _leaves.Add(box.AddBox(new Rect((cell % 7 * LeafSize) - GridStart, (cell / 7 * LeafSize) - GridStart, LeafSize, LeafSize), (cell + group) % 2 == 0 ? Color.Black : new Color(0.2f, 0.4f, 0.8f), 2f));
            }
        }

        return root;
    }

    /// <summary>Gets where a group is in the window.</summary>
    /// <param name="group">The number of the group, from <c>0</c>.</param>
    /// <returns>The top-left corner of the group.</returns>
    private static Point GroupOrigin(int group)
    {
        var panel = group / GroupsPerPanel;
        var inPanel = group % GroupsPerPanel;
        var offset = GroupOffset(inPanel);

        return new Point((panel % PanelColumns * PanelWidth) + offset.X, (panel / PanelColumns * PanelHeight) + offset.Y);
    }

    /// <summary>Gets where a group is in its panel.</summary>
    /// <param name="groupInPanel">The number of the group in its panel, from <c>0</c>.</param>
    /// <returns>The top-left corner of the group, relative to the panel.</returns>
    private static Point GroupOffset(int groupInPanel) => new((groupInPanel % GroupColumns * GroupPitchX) + GroupInsetX, (groupInPanel / GroupColumns * GroupPitchY) + GroupInsetY);
}
