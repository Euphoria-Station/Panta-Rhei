using Robust.Shared.Serialization;

/// <summary>
///     Empty message used to communicate from the client to the server that the individual wants to remove their brainwashing commands from themself
/// </summary>
[Serializable, NetSerializable]
public sealed class SnapOutMessage : BoundUserInterfaceMessage
{
    public readonly EntityUid UID;
    public SnapOutMessage(EntityUid uid)
    {
        UID = uid;
    }
}
