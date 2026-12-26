using Content.Shared.Pinpointer;
using Content.Shared.Silicons.StationAi;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Euphoria.Silicons.StationAi;

[UsedImplicitly]
public sealed class StationAiBeaconJumpBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private EntityQuery<TransformComponent> _xformQuery;
    private EntityQuery<NavMapComponent> _navMapQuery;

    private StationAiBeaconJumpWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<StationAiBeaconJumpWindow>();
        _window.JumpClicked += OnJumpClicked;

        _xformQuery = EntMan.GetEntityQuery<TransformComponent>();
        _navMapQuery = EntMan.GetEntityQuery<NavMapComponent>();

        UpdateTargets();
    }

    private void UpdateTargets()
    {
        // Ensure StationAI is on a grid which has a nav map. This check's the AI entity's grid, not the eye's grid.
        if (!_xformQuery.TryGetComponent(Owner, out var xform) || !xform.GridUid.HasValue)
            return;
        if (!_navMapQuery.TryGetComponent(xform.GridUid, out var navMap))
            return;

        _window?.UpdateTargets(navMap.Beacons);
    }

    private void OnJumpClicked(NetEntity target)
    {
        SendMessage(new AiJumpToEntityMessage(target));
    }
}
