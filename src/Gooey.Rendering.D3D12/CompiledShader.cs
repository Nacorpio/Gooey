namespace Gooey.Rendering.D3D12;

/// <summary>The bytecode of one shader entry point, compiled once per process when first asked for.</summary>
/// <remarks>
/// <para>
/// A thread that asks while another thread compiles waits for that compile instead of starting its own, so a surface
/// created during <see cref="Direct3D12Backend.Prepare"/> reuses the compile already running. A failed compile is not
/// kept: the next caller tries again and sees the failure itself.
/// </para>
/// </remarks>
/// <param name="compile">Compiles the entry point and returns its bytecode.</param>
internal sealed class CompiledShader(Func<byte[]> compile)
{
    /// <summary>Lets one thread at a time compile.</summary>
    private readonly Lock _gate = new();

    /// <summary>The bytecode, or <see langword="null"/> before a compile succeeded.</summary>
    private volatile byte[]? _bytecode;

    /// <summary>Gets the bytecode, compiling it first if no earlier call did.</summary>
    /// <exception cref="InvalidOperationException">The shader did not compile.</exception>
    public byte[] Bytecode
    {
        get
        {
            if (_bytecode is { } bytecode)
                return bytecode;

            lock (_gate)
                return _bytecode ??= compile();
        }
    }
}
