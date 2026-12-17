using Content.Client._HL.Brainwashing.CompulsionsUI;
using Content.Shared._HL.Brainwashing;
using Content.Shared._Euphoria.Brainwashing;
using Robust.Client.UserInterface;

namespace Content.Client._HL.Brainwashing;

/// <summary>
///     Bui class to handle the compulsion viewer action more smoothly than an Eui
/// </summary>
/// <param name="owner">EntityUid of the brainwashee</param>
/// <param name="uiKey">The uiKey for the brainwashee's brainwashedComponent</param>
public sealed class BrainwashViewerBui(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private readonly IEntityManager _entityManager = default!;
    private BrainwashMenu? _brainwashMenu;

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is BrainwashViewerState s)
            _brainwashMenu?.Populate(s.Compulsions);
    }

    protected override void Open()
    {
        base.Open();
        _brainwashMenu = this.CreateWindow<BrainwashMenu>();
        _brainwashMenu.SetEntity(Owner);
        var netUid = _entityManager.GetNetEntity(Owner);

        _brainwashMenu.OnSnapOut += _ =>
        {
            SendMessage(new SnapOutMessage(netUid));
        };
    }
}
