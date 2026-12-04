namespace Gooey;

/// <summary>What one window keeps so a Hot Reload update can mount its Components again. A window has one only where Hot Reload is on.</summary>
/// <param name="window">The window.</param>
/// <remarks>
/// <para>An update waits in the Frame Queue of the window, so it is applied on the UI thread at the start of a frame.</para>
/// <para>
/// A Component is mounted again into the Element it returned before, which is emptied first, so handles to the Element
/// stay valid. The setup that adds the Component's Element is offered that empty Element.
/// </para>
/// </remarks>
internal sealed class ReloadTracker(Window window) : IQueuedWrite
{
    /// <summary>The record of the outermost Component that returned each Element.</summary>
    private readonly Dictionary<ElementId, MountRecord> _records = [];

    /// <summary>The types updated since the last frame. Guarded by the gate of the Frame Queue.</summary>
    private readonly List<Type> _updated = [];

    /// <summary>Whether an update since the last frame did not name its types. Guarded by the gate of the Frame Queue.</summary>
    private bool _isUnknown;

    /// <summary>Whether an update waits in the Frame Queue. Guarded by the gate of the Frame Queue.</summary>
    private bool _isQueued;

    /// <summary>The Element being mounted again, or <see cref="ElementId.Root"/> when none is.</summary>
    private ElementId _target;

    /// <summary>The setup whose next Element fills <see cref="_target"/>.</summary>
    private ComponentSetup? _claimant;

    /// <summary>Whether the next setup becomes the <see cref="_claimant"/>.</summary>
    private bool _awaitsClaimant;

    /// <summary>Asks for the affected Components to be mounted again at the next frame. It can be called from any thread.</summary>
    /// <param name="updatedTypes">The types whose code changed, or <see langword="null"/> when they are not known.</param>
    public void Request(Type[]? updatedTypes)
    {
        var queue = window.FrameQueue;
        lock (queue.Gate)
        {
            if (updatedTypes is null)
                _isUnknown = true;
            else
                _updated.AddRange(updatedTypes);

            if (_isQueued)
                return;

            _isQueued = true;
            queue.Add(this);
        }
    }

    /// <inheritdoc/>
    void IQueuedWrite.Apply()
    {
        Type[]? updated;
        lock (window.FrameQueue.Gate)
        {
            updated = _isUnknown ? null : [.. _updated];
            _updated.Clear();
            _isUnknown = false;
            _isQueued = false;
        }

        List<MountRecord> affected;
        try
        {
            affected = FindAffected(HotReload.Strategy.SelectAffected(updated, HotReload.ComponentTypes()));
        }
        catch (Exception exception)
        {
            HotReload.Report(new(null, exception));
            return;
        }

        foreach (var record in affected)
            Remount(record);
    }

    /// <summary>Lets a setup that is about to run claim the Element being mounted again, if it is the one to do so.</summary>
    /// <param name="setup">The setup.</param>
    public void Enter(ComponentSetup setup)
    {
        if (!_awaitsClaimant)
            return;

        _awaitsClaimant = false;
        _claimant = setup;
    }

    /// <summary>Offers the Element being mounted again to the next Element a setup adds, if the setup has claimed it.</summary>
    /// <param name="setup">The setup.</param>
    /// <returns>The offer, which ends when disposed.</returns>
    public ReloadClaim Offer(ComponentSetup setup)
    {
        if (_claimant != setup)
            return default;

        window.Elements.OfferEmptied();

        return new(this, setup);
    }

    /// <summary>Passes the claim of a setup on to the child Component it is about to mount.</summary>
    /// <param name="setup">The setup.</param>
    /// <returns>The loan, which gives the claim back when disposed.</returns>
    public ReloadClaim HandOver(ComponentSetup setup)
    {
        if (_claimant != setup)
            return default;

        _awaitsClaimant = true;

        return new(this, setup);
    }

    /// <summary>Ends an offer or a loan.</summary>
    /// <param name="setup">The setup that made it, which holds the claim again.</param>
    public void Restore(ComponentSetup setup)
    {
        window.Elements.WithdrawEmptied();
        _awaitsClaimant = false;
        _claimant = setup;
    }

    /// <summary>Keeps what it takes to mount a Component again, until the Component is unmounted.</summary>
    /// <param name="setup">The setup of the Component, which has returned.</param>
    /// <param name="element">The Element it returned.</param>
    /// <param name="record">The record.</param>
    public void Track(ComponentSetup setup, ElementId element, MountRecord record)
    {
        record.Element = element;
        record.Inner = _records.GetValueOrDefault(element);
        Keep(setup, record);
        HotReload.Declare(record.Component);
    }

    /// <summary>Empties an Element instead of removing it, when it is the one being mounted again and its Component failed.</summary>
    /// <param name="element">An Element a failed Component added.</param>
    /// <param name="failures">Collects the exceptions the cleanup throws.</param>
    /// <returns><see langword="true"/> when the Element was emptied and must not be removed.</returns>
    public bool TryEmpty(ElementId element, ref List<Exception>? failures)
    {
        if (element == ElementId.Root || element != _target)
            return false;

        window.Empty(element, ref failures);

        return true;
    }

    /// <summary>Lists the records of the Components an update affects.</summary>
    /// <param name="isAffected">The test of the Strategy.</param>
    /// <returns>The records, in tree order.</returns>
    private List<MountRecord> FindAffected(Predicate<Delegate> isAffected)
    {
        List<MountRecord> affected = [];
        foreach (var element in window.Elements.InTreeOrder())
        {
            if (_records.TryGetValue(element, out var record) && (record.IsFailed || record.IsAffected(isAffected)))
                affected.Add(record);
        }

        return affected;
    }

    /// <summary>Unmounts a Component and mounts it again into the Element it returned.</summary>
    /// <param name="record">The record of the Component.</param>
    private void Remount(MountRecord record)
    {
        // Mounting a Component again unmounts those inside it, which come after it in tree order, so they are not mounted twice.
        var element = record.Element;
        if (!window.Elements.IsAlive(element) || _records.GetValueOrDefault(element) != record)
            return;

        List<Exception>? failures = null;
        var parent = window.Elements.Parent(element);
        window.Empty(element, ref failures);
        if (window.Elements.IsAlive(element))
            MountInto(element, parent, record, ref failures);

        if (failures is null)
            return;

        foreach (var failure in failures)
            HotReload.Report(new(record.Component, failure));
    }

    /// <summary>Mounts a Component into an emptied Element, which stays empty when the Component throws.</summary>
    /// <param name="element">The emptied Element.</param>
    /// <param name="parent">Its parent.</param>
    /// <param name="record">The record of the Component.</param>
    /// <param name="failures">Collects the exceptions the Component throws.</param>
    private void MountInto(ElementId element, ElementId parent, MountRecord record, ref List<Exception>? failures)
    {
        _target = element;
        _awaitsClaimant = true;
        try
        {
            var built = record.Mount(window, parent);

            // A Component that removed the first Element it added has built its Element elsewhere, so the empty one goes.
            if (built.Id != element && window.Elements.IsAlive(element))
            {
                built.MoveBefore(new Element(window, element));
                window.RemoveElement(element);
            }
        }
        catch (Exception exception)
        {
            (failures ??= []).Add(exception);
            KeepFailed(element, parent, record);
        }
        finally
        {
            _target = ElementId.Root;
            _claimant = null;
            _awaitsClaimant = false;
            window.Elements.ForgetEmptied();
        }
    }

    /// <summary>Keeps the record of a Component that failed with its empty Element, so the next update tries again.</summary>
    /// <param name="element">The Element.</param>
    /// <param name="parent">Its parent.</param>
    /// <param name="record">The record.</param>
    private void KeepFailed(ElementId element, ElementId parent, MountRecord record)
    {
        if (!window.Elements.IsAlive(element))
            return;

        record.IsFailed = true;
        record.Inner = null;

        // A setup that has run stands in for the failed one, so removing the Element forgets the record.
        var setup = new ComponentSetup(window, parent, record.Environment);
        setup.Finish();
        Keep(setup, record);
        window.Elements.AttachSetup(element, setup);
    }

    /// <summary>Keeps a record until a setup is cleaned up.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="record">The record.</param>
    private void Keep(ComponentSetup setup, MountRecord record)
    {
        _records[record.Element] = record;
        setup.CleanUpLast(() => Forget(record));
    }

    /// <summary>Drops a record, unless another has taken its place.</summary>
    /// <param name="record">The record.</param>
    private void Forget(MountRecord record)
    {
        if (_records.GetValueOrDefault(record.Element) == record)
            _records.Remove(record.Element);
    }
}
