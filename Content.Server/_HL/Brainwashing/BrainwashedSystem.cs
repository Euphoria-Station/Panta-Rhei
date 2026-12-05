using Content.Server.Actions;
using Content.Server.Popups;
using Content.Shared.Coordinates;
using Robust.Server.GameObjects;
using Robust.Shared.Player;
using Content.Shared._Euphoria.Brainwashing;

namespace Content.Shared._HL.Brainwashing;

public sealed class BrainwashedSystem : SharedBrainwashedSystem
{
    [Dependency] private readonly ActionsSystem _actionsSystem = default!;
    [Dependency] private readonly UserInterfaceSystem _userInterface = default!;
    [Dependency] private readonly SharedBrainwashedSystem _sharedBrainwashedSystem = default!;
    [Dependency] private readonly PopupSystem _popupSystem = default!;
    [Dependency] private readonly IEntityManager _iEntityManager = default!;
    public override void Initialize()
    {
        SubscribeLocalEvent<BrainwashedComponent, BrainwashedEvent>(OnBrainwashed);
        SubscribeLocalEvent<BrainwashedComponent, ToggleCompulsionsMenuAction>(ToggleCompulsionsMenu);
        SubscribeLocalEvent<BrainwashedComponent, ComponentInit>(OnComponentInit);
        SubscribeLocalEvent<BrainwashedComponent, BoundUIOpenedEvent>(OnBoundUIOpened);
        SubscribeLocalEvent<BrainwashedComponent, SnapOutMessage>(OnSnapOut);
    }

    private void ToggleCompulsionsMenu(EntityUid uid, BrainwashedComponent component, ToggleCompulsionsMenuAction args)
    {
        if (args.Handled || !TryComp<ActorComponent>(uid, out var actor))
            return;
        args.Handled = true;
        _userInterface.TryToggleUi(uid, CompulsionsUiKey.Key, actor.PlayerSession); //Euphoria: Using BUI instead of EUI for smoother handling of the compulsion UI
    }

    private void OnBrainwashed(EntityUid uid, BrainwashedComponent component, BrainwashedEvent args)
    {
        if (component.Compulsions.Count != 0)
            component.Action ??= _actionsSystem.AddAction(uid, component.ActionPrototype);
        else
        {
            _actionsSystem.RemoveAction(uid, component.Action);
            component.Action = null; // Redundant, but why not.
            RemComp<BrainwashedComponent>(uid);
        }
    }

    private void OnBoundUIOpened(EntityUid uid, BrainwashedComponent component, BoundUIOpenedEvent args)
    {
        var state = new BrainwashViewerState(component.Compulsions);
        _userInterface.SetUiState(args.Entity, CompulsionsUiKey.Key, state);
    }

    private void OnComponentInit(EntityUid uid, BrainwashedComponent component, ComponentInit args)
    {
        if (component.Compulsions.Count != 0)
            component.Action ??= _actionsSystem.AddAction(uid, component.ActionPrototype);
    }

    private void OnSnapOut(EntityUid uid, BrainwashedComponent component, SnapOutMessage args)
    {
        //Euphoria: Additional brainwash-clearing for the 'emergency escape' option added for comfort reasons
        var user = _iEntityManager.GetEntity(args.NetID);
        EnsureComp<BrainwashedComponent>(user, out var newBrainwashedComponent);
        _sharedBrainwashedSystem.SetCompulsions(user, newBrainwashedComponent, []);
        var brainwashedEvent = new BrainwashedEvent();
        RaiseLocalEvent(user, brainwashedEvent);
        _popupSystem.PopupCoordinates("You feel your mind clearing...", user.ToCoordinates());
    }
}
