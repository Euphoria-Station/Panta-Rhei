using System.Linq;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Medical.Healing;
using Content.Shared.Tag;
using Content.Shared._Euphoria.Medical.ConditionalHealing;

namespace Content.Shared._FarHorizons.Medical.ConditionalHealing;

public sealed partial class ConditionalHealingSystem : EntitySystem
{
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private SharedInteractionSystem _interactionSystem = default!;
    [Dependency] private HealingSystem _healing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConditionalHealingComponent, UseInHandEvent>(OnUse, before: [typeof(HealingSystem)]);
        SubscribeLocalEvent<ConditionalHealingComponent, AfterInteractEvent>(OnAfterInteract, before: [typeof(HealingSystem)]);
        SubscribeLocalEvent<ConditionalHealingComponent, ConditionalHealingEndEvent>(EndOfUse, before: [typeof(HealingSystem)]);
    }

    //Euphoria to capture and remove the healing component from the entity
    private void EndOfUse(Entity<ConditionalHealingComponent> entity, ref ConditionalHealingEndEvent args)
    {
        RemComp<HealingComponent>(entity.Owner);
    }

    //Euphoria add the healing component to then allow the healing to happen
    private void OnUse(Entity<ConditionalHealingComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled ||
            SelectBestMatch((ent, ent.Comp), args.User) is not ConditionalHealingData healing)
            return;

        AddComp(ent.Owner, healing.MakeComponent(),overwrite: true);

        //args.Handled = _healing.TryHeal((ent.Owner,healingComponent), args.User, args.User);
    }

    //Check to ensure that the component is there, then try to heal using that damage
    private void OnAfterInteract(Entity<ConditionalHealingComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled ||
            !args.CanReach ||
            args.Target == null ||
            !_interactionSystem.InRangeUnobstructed(args.User, args.Target.Value, popup: true) ||
            SelectBestMatch((ent, ent.Comp), args.Target.Value) is not ConditionalHealingData healing)
        {
            RemComp<HealingComponent>(ent.Owner);
            return;
        }

        AddComp(ent.Owner, healing.MakeComponent(),overwrite: true);

        if (!TryComp<HealingComponent>(ent.Owner, out var healingComponent))
            return;

        args.Handled = _healing.TryHeal((ent.Owner,healingComponent), args.Target.Value,args.User);
    }
    public ConditionalHealingData? SelectBestMatch(Entity<ConditionalHealingComponent?> item, EntityUid target) =>
        !Resolve(item, ref item.Comp, false)
            ? null
            : item.Comp.HealingDefinitions
                .Where(p => _tag.HasAnyTag(target, p.AllowedTags))
                .Select(p => (ConditionalHealingData?)p.Healing)
                .FirstOrDefault((ConditionalHealingData?)null);
}
