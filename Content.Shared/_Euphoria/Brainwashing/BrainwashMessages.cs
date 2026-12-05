using Robust.Shared.Serialization;

namespace Content.Shared._Euphoria.Brainwashing;

/// <summary>
///     Empty message used to communicate from the client to the server that the individual wants to remove their brainwashing commands from themself
/// </summary>
[Serializable, NetSerializable]
public sealed class SnapOutMessage : BoundUserInterfaceMessage
{
    public readonly NetEntity NetID;
    public SnapOutMessage(NetEntity NetId)
    {
        NetID = NetId;
    }
}
