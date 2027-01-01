using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Euphoria.Surgery;

/// <summary>
/// Contains what surgery qualities the tool has such as "cutting" or "retracting".
/// The stronger the tool, the faster the surgery. This also contains the sounds for the tool.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SurgeonComponent : Component
{
    [ViewVariables]

    [DataField]
    public float Strength = 1;

}
